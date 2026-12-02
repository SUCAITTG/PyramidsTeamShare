using System;
using System.Collections.Generic;
using System.Globalization;
using FishNet;
using Pyramid.Data;
using Pyramid.Player;
using Pyramid.Training;
using UnityEngine;

namespace PyramidsTeamShare
{
    /// <summary>
    /// 服务端对账器。每隔 <see cref="Plugin.Interval"/> 秒扫描一次全队，做两件事：
    ///
    ///   1. 把五种「个人升级」按类型抬到全队最高等级；
    ///   2. 把「训练等级」（速度 / 力量）也抬到全队最高等级。
    ///
    /// 幂等：只有确实需要提高时才会写入。
    /// </summary>
    internal sealed class TeamSync : MonoBehaviour
    {
        // ------------------------------------------------------------ 个人升级 ---

        private static readonly UpgradeType[] Types =
        {
            UpgradeType.HandFan,
            UpgradeType.ClayBucket,
            UpgradeType.LongArms,
            UpgradeType.GymGear,
            UpgradeType.ExtraHands
        };

        private static string NameOf(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.HandFan: return "莎草扇";
                case UpgradeType.ClayBucket: return "黏土桶";
                case UpgradeType.LongArms: return "长臂";
                case UpgradeType.GymGear: return "健身器材";
                case UpgradeType.ExtraHands: return "多手";
                default: return type.ToString();
            }
        }

        // ------------------------------------------------------------ 训练等级 ---

        private static readonly TrainingStat[] Stats =
        {
            TrainingStat.Speed,
            TrainingStat.Strength
        };

        private static string NameOf(TrainingStat stat)
        {
            return stat == TrainingStat.Speed ? "速度" : "力量";
        }

        // ----------------------------------------------------------------------

        private readonly List<PlayerUpgrades> _crew = new List<PlayerUpgrades>(16);
        private readonly List<PlayerStats> _trainees = new List<PlayerStats>(16);

        private float _timer;
        private int _reportTicks;
        private bool _greeted;
        private bool _granted;
        private bool _grantedClient;
        private bool _grantedTraining;
        private bool _grantedTrainingClient;
        private int _lastCrew = -1;

        private void Update()
        {
            if (!Plugin.Enabled.Value)
            {
                return;
            }

            _timer += Time.unscaledDeltaTime;
            if (_timer < Mathf.Max(0.2f, Plugin.Interval.Value))
            {
                return;
            }

            _timer = 0f;

            try
            {
                Tick();
                ReportLocal();
            }
            catch (Exception e)
            {
                // 绝不能把游戏一起拖崩：记一次错误后停用自己。
                Plugin.Log.LogError("对账失败，已停用：" + e);
                enabled = false;
            }
        }

        /// <summary>
        /// 定期打印「本机实际拥有什么」。在客机上，这行日志就是
        /// 「服务端写入的数值确实通过网络传过来了」的证据。
        /// </summary>
        private void ReportLocal()
        {
            if (!Plugin.Verbose.Value)
            {
                return;
            }

            if (++_reportTicks < 20)
            {
                return;
            }

            _reportTicks = 0;

            var all = PlayerCarry.All;
            if (all == null)
            {
                return;
            }

            for (var i = 0; i < all.Count; i++)
            {
                var carry = all[i];
                if (carry == null || !carry.IsOwner || carry.Upgrades == null)
                {
                    continue;
                }

                var upgrades = carry.Upgrades;
                var parts = new List<string>(Types.Length + Stats.Length);
                for (var t = 0; t < Types.Length; t++)
                {
                    parts.Add($"{NameOf(Types[t])}={upgrades.Level(Types[t])}");
                }

                var stats = carry.GetComponent<PlayerStats>();
                if (stats != null)
                {
                    for (var s = 0; s < Stats.Length; s++)
                    {
                        parts.Add($"{NameOf(Stats[s])}等级={stats.Data.Level(Stats[s])}");
                    }
                }

                Plugin.Log.LogInfo(
                    (InstanceFinder.IsServerStarted ? "[主机视角] " : "[客机视角] ") + string.Join(" ", parts));
                return;
            }
        }

        private void Tick()
        {
            if (!InstanceFinder.IsServerStarted)
            {
                return;
            }

            CollectCrew();
            if (_crew.Count == 0)
            {
                return;
            }

            if (!_greeted)
            {
                _greeted = true;
                Plugin.Log.LogInfo($"已进入世界，开始同步（在线 {_crew.Count} 人）");
            }
            else if (_crew.Count != _lastCrew)
            {
                Plugin.Log.LogInfo($"在线人数变化：{_lastCrew} → {_crew.Count}");
            }

            _lastCrew = _crew.Count;

            GrantTestLevels();
            GrantToClientOnce();
            ShareLevels();

            GrantTrainingLevels();
            GrantTrainingToClientOnce();
            ShareTraining();
        }

        // ============================================================ 个人升级 ===

        /// <summary>快照：所有在服务端已初始化、可写等级的玩家组件。</summary>
        private void CollectCrew()
        {
            _crew.Clear();

            var all = PlayerCarry.All;
            if (all == null)
            {
                return;
            }

            for (var i = 0; i < all.Count; i++)
            {
                var carry = all[i];
                if (carry == null)
                {
                    continue;
                }

                var upgrades = carry.Upgrades;
                if (upgrades == null || !upgrades.IsServerInitialized)
                {
                    continue;
                }

                _crew.Add(upgrades);
            }
        }

        /// <summary>把低于全队最高等级的人抬上去。</summary>
        private void ShareLevels()
        {
            for (var t = 0; t < Types.Length; t++)
            {
                var type = Types[t];

                var best = 0;
                for (var i = 0; i < _crew.Count; i++)
                {
                    var level = _crew[i].Level(type);
                    if (level > best)
                    {
                        best = level;
                    }
                }

                if (best <= 0)
                {
                    continue;
                }

                for (var i = 0; i < _crew.Count; i++)
                {
                    var upgrades = _crew[i];
                    var current = upgrades.Level(type);
                    if (current >= best)
                    {
                        continue;
                    }

                    upgrades.ServerSetLevel(type, best);

                    if (Plugin.Verbose.Value)
                    {
                        Plugin.Log.LogInfo($"团队共享 · {NameOf(type)}：{current} → {best}");
                    }
                }
            }
        }

        // ============================================================ 训练等级 ===

        /// <summary>
        /// 快照：所有在线玩家的 PlayerStats。它是挂在玩家对象上的 NetworkBehaviour，
        /// 所以直接从 PlayerCarry 取即可。
        /// </summary>
        private void CollectTrainees()
        {
            _trainees.Clear();

            var all = PlayerCarry.All;
            if (all == null)
            {
                return;
            }

            for (var i = 0; i < all.Count; i++)
            {
                var carry = all[i];
                if (carry == null)
                {
                    continue;
                }

                var stats = carry.GetComponent<PlayerStats>();
                if (stats == null || !stats.IsServerInitialized)
                {
                    continue;
                }

                _trainees.Add(stats);
            }
        }

        /// <summary>
        /// 把全队的速度 / 力量等级对齐到最高值。
        /// 游戏里等级是由总 XP 推导出来的，而 ServerAddLevels 会把 XP 一并设到
        /// 该等级的起点，所以用「补差值」的方式最稳妥。
        /// </summary>
        private void ShareTraining()
        {
            if (!Plugin.ShareTraining.Value)
            {
                return;
            }

            CollectTrainees();
            if (_trainees.Count == 0)
            {
                return;
            }

            for (var s = 0; s < Stats.Length; s++)
            {
                var stat = Stats[s];

                var best = 0;
                for (var i = 0; i < _trainees.Count; i++)
                {
                    var level = _trainees[i].Data.Level(stat);
                    if (level > best)
                    {
                        best = level;
                    }
                }

                if (best <= 0)
                {
                    continue;
                }

                for (var i = 0; i < _trainees.Count; i++)
                {
                    var stats = _trainees[i];
                    var current = stats.Data.Level(stat);
                    if (current >= best)
                    {
                        continue;
                    }

                    stats.ServerAddLevels(stat, best - current);

                    if (Plugin.Verbose.Value)
                    {
                        Plugin.Log.LogInfo($"团队共享 · {NameOf(stat)}等级：{current} → {best}");
                    }
                }
            }
        }

        // ========================================================= 调试用发放 ===

        /// <summary>仅调试用：把 GrantOnStart 里写的等级白送给主机自己的玩家。</summary>
        private void GrantTestLevels()
        {
            if (_granted || !Plugin.TestHooks.Value)
            {
                return;
            }

            var spec = Plugin.GrantOnStart.Value;
            if (string.IsNullOrWhiteSpace(spec))
            {
                _granted = true;
                return;
            }

            var target = FindLocalUpgrades();
            if (target == null)
            {
                return;
            }

            _granted = true;
            ApplySpec(target, spec, "主机");
        }

        /// <summary>
        /// 仅调试用：等第二名玩家进来后，把这些等级只写给「客机」那位玩家。
        /// 这样不用点商店界面就能复现「客机买了升级」的场景 —— 而
        /// ServerTryBuy 在购买成功时对买家做的，正是同一件事。
        /// </summary>
        private void GrantToClientOnce()
        {
            if (_grantedClient || !Plugin.TestHooks.Value)
            {
                return;
            }

            var spec = Plugin.GrantToClient.Value;
            if (string.IsNullOrWhiteSpace(spec))
            {
                _grantedClient = true;
                return;
            }

            var target = FindRemoteUpgrades();
            if (target == null)
            {
                return;
            }

            _grantedClient = true;
            ApplySpec(target, spec, "客机");
        }

        /// <summary>仅调试用：给主机自己的玩家白送训练等级。</summary>
        private void GrantTrainingLevels()
        {
            if (_grantedTraining || !Plugin.TestHooks.Value)
            {
                return;
            }

            var spec = Plugin.GrantTrainingOnStart.Value;
            if (string.IsNullOrWhiteSpace(spec))
            {
                _grantedTraining = true;
                return;
            }

            var target = FindLocalStats();
            if (target == null)
            {
                return;
            }

            _grantedTraining = true;
            ApplyTrainingSpec(target, spec, "主机");
        }

        /// <summary>仅调试用：给第一位客机白送训练等级，用来验证反方向同步。</summary>
        private void GrantTrainingToClientOnce()
        {
            if (_grantedTrainingClient || !Plugin.TestHooks.Value)
            {
                return;
            }

            var spec = Plugin.GrantTrainingToClient.Value;
            if (string.IsNullOrWhiteSpace(spec))
            {
                _grantedTrainingClient = true;
                return;
            }

            var target = FindRemoteStats();
            if (target == null)
            {
                return;
            }

            _grantedTrainingClient = true;
            ApplyTrainingSpec(target, spec, "客机");
        }

        // -------------------------------------------------------- 查找与解析 ---

        private static PlayerUpgrades FindLocalUpgrades()
        {
            var all = PlayerCarry.All;
            if (all == null)
            {
                return null;
            }

            for (var i = 0; i < all.Count; i++)
            {
                var carry = all[i];
                if (carry != null && carry.Upgrades != null && carry.IsOwner)
                {
                    return carry.Upgrades;
                }
            }

            return all.Count > 0 && all[0] != null ? all[0].Upgrades : null;
        }

        private static PlayerUpgrades FindRemoteUpgrades()
        {
            var all = PlayerCarry.All;
            if (all == null)
            {
                return null;
            }

            for (var i = 0; i < all.Count; i++)
            {
                var carry = all[i];
                if (carry == null || carry.IsOwner)
                {
                    continue;
                }

                var upgrades = carry.Upgrades;
                if (upgrades != null && upgrades.IsServerInitialized)
                {
                    return upgrades;
                }
            }

            return null;
        }

        private static PlayerStats FindLocalStats()
        {
            var all = PlayerCarry.All;
            if (all == null)
            {
                return null;
            }

            for (var i = 0; i < all.Count; i++)
            {
                var carry = all[i];
                if (carry == null || !carry.IsOwner)
                {
                    continue;
                }

                var stats = carry.GetComponent<PlayerStats>();
                if (stats != null && stats.IsServerInitialized)
                {
                    return stats;
                }
            }

            return null;
        }

        private static PlayerStats FindRemoteStats()
        {
            var all = PlayerCarry.All;
            if (all == null)
            {
                return null;
            }

            for (var i = 0; i < all.Count; i++)
            {
                var carry = all[i];
                if (carry == null || carry.IsOwner)
                {
                    continue;
                }

                var stats = carry.GetComponent<PlayerStats>();
                if (stats != null && stats.IsServerInitialized)
                {
                    return stats;
                }
            }

            return null;
        }

        private static void ApplySpec(PlayerUpgrades target, string spec, string who)
        {
            foreach (var part in spec.Split(','))
            {
                var kv = part.Split('=');
                if (kv.Length != 2)
                {
                    continue;
                }

                if (!Enum.TryParse(kv[0].Trim(), true, out UpgradeType type))
                {
                    Plugin.Log.LogWarning("未知升级类型 " + kv[0]);
                    continue;
                }

                if (!int.TryParse(kv[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var level))
                {
                    continue;
                }

                target.ServerSetLevel(type, level);
                Plugin.Log.LogWarning($"[测试] 已给{who}白送 {NameOf(type)} 等级 {level}");
            }
        }

        private static void ApplyTrainingSpec(PlayerStats target, string spec, string who)
        {
            foreach (var part in spec.Split(','))
            {
                var kv = part.Split('=');
                if (kv.Length != 2)
                {
                    continue;
                }

                if (!Enum.TryParse(kv[0].Trim(), true, out TrainingStat stat))
                {
                    Plugin.Log.LogWarning("未知训练属性 " + kv[0]);
                    continue;
                }

                if (!int.TryParse(kv[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var level))
                {
                    continue;
                }

                target.ServerDevSetLevel(stat, level);
                Plugin.Log.LogWarning($"[测试] 已给{who}白送 {NameOf(stat)}等级 {level}");
            }
        }
    }
}
