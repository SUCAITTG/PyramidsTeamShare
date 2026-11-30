using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PyramidsTeamShare
{
    /// <summary>
    /// Makes the Brick Bazaar's PERSONAL upgrades behave like team upgrades:
    /// once anyone on the crew owns a level, everybody has it.
    ///
    /// How: the host periodically takes, for each personal upgrade, the highest level
    /// owned by any online player and writes that level onto every player. The level
    /// itself lives in a FishNet SyncVar, so plain-vanilla clients receive it as a
    /// normal server update - only the host needs this mod.
    /// </summary>
    [BepInPlugin(Guid, "Pyramids Team Share", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.dsh.pyramids.teamshare";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log = null!;

        internal static ConfigEntry<bool> Enabled = null!;
        internal static ConfigEntry<float> Interval = null!;
        internal static ConfigEntry<bool> Verbose = null!;

        internal static ConfigEntry<bool> TestHooks = null!;
        internal static ConfigEntry<string> GrantOnStart = null!;
        internal static ConfigEntry<string> GrantToClient = null!;

        private void Awake()
        {
            Log = Logger;

            Enabled = Config.Bind("General", "Enabled", true,
                "打开后，砖块集市的个人升级对全队生效。");
            Interval = Config.Bind("General", "SyncIntervalSeconds", 0.5f,
                "主机多久对账一次（秒）。越小反应越快，0.5 足够。");
            Verbose = Config.Bind("General", "Verbose", true,
                "在日志里记录每一次等级同步。");

            TestHooks = Config.Bind("Debug", "EnableTestHooks", false,
                "仅用于本机双开测试：允许正式版走 LAN 联机，并在开局时白送等级。正常游戏请保持 false。");
            GrantOnStart = Config.Bind("Debug", "GrantOnStart", "",
                "测试用：开局时给主机玩家白送等级，格式 \"HandFan=3,LongArms=2\"。留空 = 不发。");
            GrantToClient = Config.Bind("Debug", "GrantToClient", "",
                "测试用：等第一位客机进来后，白送给「客机」这些等级，用来验证反方向同步。格式同上。");

            if (TestHooks.Value)
            {
                TestHooksPatches.Apply(new Harmony(Guid));
            }

            var host = new GameObject("PyramidsTeamShare");
            Object.DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            host.AddComponent<TeamSync>();

            Log.LogInfo($"Pyramids Team Share {Version} 已加载（个人升级 → 全队共享）");
        }
    }
}
