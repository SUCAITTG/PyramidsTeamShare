using System;
using System.Collections.Generic;
using System.Globalization;
using FishNet;
using Pyramid.Data;
using Pyramid.Player;
using UnityEngine;

namespace PyramidsTeamShare
{
    /// <summary>
    /// Server-side reconciler. Every <see cref="Plugin.Interval"/> seconds it looks at the
    /// whole crew and raises everyone to the best level anyone owns, per upgrade type.
    /// Idempotent: it only writes when a value actually has to go up.
    /// </summary>
    internal sealed class TeamSync : MonoBehaviour
    {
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

        private readonly List<PlayerUpgrades> _crew = new List<PlayerUpgrades>(16);
        private float _timer;
        private int _reportTicks;
        private bool _greeted;
        private bool _granted;
        private bool _grantedClient;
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
                // Never take the game down with us: log once and stop trying.
                Plugin.Log.LogError("对账失败，已停用：" + e);
                enabled = false;
            }
        }

        /// <summary>
        /// Periodic "what does this machine actually own" line. On a client this is the proof
        /// that the server's levels really arrived over the network.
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
                var parts = new List<string>(Types.Length);
                for (var t = 0; t < Types.Length; t++)
                {
                    parts.Add($"{NameOf(Types[t])}={upgrades.Level(Types[t])}");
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
        }

        /// <summary>Snapshot of everyone whose upgrade component is live on the server.</summary>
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

        /// <summary>Raise anyone below the crew's best level.</summary>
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

        /// <summary>Debug only: hand the host's own player the levels listed in GrantOnStart.</summary>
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

            var all = PlayerCarry.All;
            PlayerUpgrades target = null;
            if (all != null)
            {
                for (var i = 0; i < all.Count; i++)
                {
                    var carry = all[i];
                    if (carry != null && carry.Upgrades != null && carry.IsOwner)
                    {
                        target = carry.Upgrades;
                        break;
                    }
                }

                if (target == null && all.Count > 0 && all[0] != null)
                {
                    target = all[0].Upgrades;
                }
            }

            if (target == null)
            {
                return;
            }

            _granted = true;
            ApplySpec(target, spec, "主机");
        }

        /// <summary>
        /// Debug only: once a second player is in, hand THOSE levels to the remote player only.
        /// This reproduces "a client bought an upgrade" without needing the shop UI, which is
        /// the exact state change ServerTryBuy makes on the buyer's component.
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

            var all = PlayerCarry.All;
            if (all == null)
            {
                return;
            }

            for (var i = 0; i < all.Count; i++)
            {
                var carry = all[i];
                if (carry == null || carry.IsOwner)
                {
                    continue;
                }

                var upgrades = carry.Upgrades;
                if (upgrades == null || !upgrades.IsServerInitialized)
                {
                    continue;
                }

                _grantedClient = true;
                ApplySpec(upgrades, spec, "客机");
                return;
            }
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
    }
}
