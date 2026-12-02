using System;
using BepInEx;
using HarmonyLib;
using Pyramid.Data;
using Pyramid.Net;
using Pyramid.Player;
using UnityEngine;

namespace PyramidsProbe
{
    /// <summary>
    /// 只读观测器。用来证明「没有安装 Team Share 的客机，也能收到共享的升级等级」。
    /// 它不写入任何东西，只打印本地玩家已经同步到的 UpgradeLevels。
    ///
    /// 它顺带解除了正式版的「仅限 Steam」局域网限制 —— 否则本机第二份游戏根本连不进来。
    /// 这属于测试脚手架，不是 mod 的实际功能。
    /// </summary>
    [BepInPlugin("com.dsh.pyramids.probe", "Pyramids Probe", "1.0.0")]
    public sealed class ProbePlugin : BaseUnityPlugin
    {
        private float _timer;

        private void Awake()
        {
            var harmony = new Harmony("com.dsh.pyramids.probe");
            var awake = AccessTools.Method(typeof(NetBoot), "Awake");
            if (awake != null)
            {
                harmony.Patch(awake, postfix: new HarmonyMethod(
                    typeof(ProbePlugin), nameof(AllowLan)));
                Logger.LogWarning("[probe] 已放开 LAN 限制（仅测试脚手架）");
            }
        }

        private static void AllowLan()
        {
            try
            {
                AccessTools.Field(typeof(NetBoot), "<LanAllowed>k__BackingField")?.SetValue(null, true);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[probe] 无法放开 LAN：" + e.Message);
            }
        }

        private void Update()
        {
            _timer += Time.unscaledDeltaTime;
            if (_timer < 5f)
            {
                return;
            }

            _timer = 0f;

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

                var u = carry.Upgrades;
                var stats = carry.GetComponent<Pyramid.Training.PlayerStats>();
                var speed = stats != null ? stats.Data.Level(Pyramid.Data.TrainingStat.Speed) : -1;
                var strength = stats != null ? stats.Data.Level(Pyramid.Data.TrainingStat.Strength) : -1;

                Logger.LogInfo(
                    $"[probe] HandFan={u.Level(UpgradeType.HandFan)} " +
                    $"ClayBucket={u.Level(UpgradeType.ClayBucket)} " +
                    $"LongArms={u.Level(UpgradeType.LongArms)} " +
                    $"Gym={u.Level(UpgradeType.GymGear)} " +
                    $"ExtraHands={u.Level(UpgradeType.ExtraHands)} " +
                    $"Speed={speed} Strength={strength}");
                return;
            }
        }
    }
}
