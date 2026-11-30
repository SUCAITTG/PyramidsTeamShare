using System;
using HarmonyLib;
using Pyramid.Net;

namespace PyramidsTeamShare
{
    /// <summary>
    /// Test-only. Release builds force "Steam only" and refuse LAN sessions, which makes it
    /// impossible to try a mod with two copies on one machine. With EnableTestHooks on we flip
    /// that one flag back on (and nothing else), so `-host` / `-join 127.0.0.1` work locally.
    /// Never enabled by default.
    /// </summary>
    internal static class TestHooksPatches
    {
        internal static void Apply(Harmony harmony)
        {
            try
            {
                var awake = AccessTools.Method(typeof(NetBoot), "Awake");
                if (awake == null)
                {
                    Plugin.Log.LogWarning("测试钩子：找不到 NetBoot.Awake，LAN 不会被放开。");
                    return;
                }

                harmony.Patch(
                    awake,
                    postfix: new HarmonyMethod(typeof(TestHooksPatches), nameof(AllowLanAfterBoot)));

                Plugin.Log.LogWarning("[测试] 已放开 LAN 限制（仅本机联机测试用）");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("测试钩子安装失败：" + e.Message);
            }
        }

        private static void AllowLanAfterBoot()
        {
            try
            {
                AccessTools.Field(typeof(NetBoot), "<LanAllowed>k__BackingField")?.SetValue(null, true);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("无法放开 LAN：" + e.Message);
            }
        }
    }
}
