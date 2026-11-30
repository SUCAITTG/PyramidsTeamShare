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
    /// Read-only observer used to prove that a client WITHOUT the Team Share mod still
    /// receives the shared upgrade levels. It never writes anything - it only prints what
    /// the local player's synced UpgradeLevels contain.
    ///
    /// It also lifts the release build's "Steam only" LAN restriction, because otherwise a
    /// second local copy cannot join at all. That is test scaffolding, not mod behaviour.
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
                Logger.LogWarning("[probe] LAN restriction lifted (test scaffolding only)");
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
                UnityEngine.Debug.LogWarning("[probe] could not lift LAN: " + e.Message);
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
                Logger.LogInfo(
                    $"[probe] HandFan={u.Level(UpgradeType.HandFan)} " +
                    $"ClayBucket={u.Level(UpgradeType.ClayBucket)} " +
                    $"LongArms={u.Level(UpgradeType.LongArms)} " +
                    $"Gym={u.Level(UpgradeType.GymGear)} " +
                    $"ExtraHands={u.Level(UpgradeType.ExtraHands)}");
                return;
            }
        }
    }
}
