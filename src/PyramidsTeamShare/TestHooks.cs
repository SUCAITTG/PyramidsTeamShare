using System;
using HarmonyLib;
using Pyramid.Net;

namespace PyramidsTeamShare
{
    /// <summary>
    /// 仅供测试。正式版游戏强制「只能走 Steam」并拒绝局域网连接，这会导致
    /// 没法在一台机器上开两份游戏来测试 mod。打开 EnableTestHooks 后，
    /// 这里只把这个开关翻回 true（别的什么都不改），于是 `-host` /
    /// `-join 127.0.0.1` 就能在本机用了。默认永远不启用。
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
