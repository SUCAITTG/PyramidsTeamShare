using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PyramidsTeamShare
{
    /// <summary>
    /// 把砖块集市的「个人升级」变成团队升级：只要队里有人拥有某一级，全队都有。
    ///
    /// 做法：主机定期针对每一种个人升级取出「全队最高等级」，再把这个等级写给每一位玩家。
    /// 等级本身存在 FishNet 的 SyncVar 里，所以原版客机也能像收到普通服务端更新一样收到它
    /// —— 只需要主机装这个 mod。
    /// </summary>
    [BepInPlugin(Guid, "Pyramids Team Share", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.dsh.pyramids.teamshare";
        public const string Version = "1.1.0";

        internal static ManualLogSource Log = null!;

        internal static ConfigEntry<bool> Enabled = null!;
        internal static ConfigEntry<float> Interval = null!;
        internal static ConfigEntry<bool> Verbose = null!;
        internal static ConfigEntry<bool> ShareTraining = null!;

        internal static ConfigEntry<bool> TestHooks = null!;
        internal static ConfigEntry<string> GrantOnStart = null!;
        internal static ConfigEntry<string> GrantToClient = null!;
        internal static ConfigEntry<string> GrantTrainingOnStart = null!;
        internal static ConfigEntry<string> GrantTrainingToClient = null!;

        private void Awake()
        {
            Log = Logger;

            Enabled = Config.Bind("General", "Enabled", true,
                "打开后，砖块集市的个人升级对全队生效。");
            Interval = Config.Bind("General", "SyncIntervalSeconds", 0.5f,
                "主机多久对账一次（秒）。越小反应越快，0.5 足够。");
            Verbose = Config.Bind("General", "Verbose", true,
                "在日志里记录每一次等级同步。");
            ShareTraining = Config.Bind("General", "ShareTraining", true,
                "把健身房练出来的「速度 / 力量」等级也做成全队共享。false = 训练等级恢复成各人独立。");

            TestHooks = Config.Bind("Debug", "EnableTestHooks", false,
                "仅用于本机双开测试：允许正式版走 LAN 联机，并在开局时白送等级。正常游戏请保持 false。");
            GrantOnStart = Config.Bind("Debug", "GrantOnStart", "",
                "测试用：开局时给主机玩家白送个人升级，格式 \"HandFan=3,LongArms=2\"。留空 = 不发。");
            GrantToClient = Config.Bind("Debug", "GrantToClient", "",
                "测试用：等第一位客机进来后，白送给「客机」这些个人升级。格式同上。");
            GrantTrainingOnStart = Config.Bind("Debug", "GrantTrainingOnStart", "",
                "测试用：开局时给主机玩家白送训练等级，格式 \"Speed=5,Strength=3\"。留空 = 不发。");
            GrantTrainingToClient = Config.Bind("Debug", "GrantTrainingToClient", "",
                "测试用：给第一位客机白送训练等级，用来验证反方向同步。格式同上。");

            if (TestHooks.Value)
            {
                TestHooksPatches.Apply(new Harmony(Guid));
            }

            var host = new GameObject("PyramidsTeamShare");
            Object.DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            host.AddComponent<TeamSync>();

            Log.LogInfo($"Pyramids Team Share {Version} 已加载（个人升级 + 训练等级 → 全队共享）");
        }
    }
}
