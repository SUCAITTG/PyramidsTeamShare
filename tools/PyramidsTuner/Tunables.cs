using BepInEx.Configuration;
using BepInEx.Logging;
using Pyramid.Data;

namespace PyramidsTuner
{
    /// <summary>
    /// 可配置的数值。默认值全部取自游戏原版（来自 Pyramid.Data.GameTuning），
    /// 所以配置文件原封不动时，游戏行为不会有任何改变。
    /// </summary>
    internal static class Tunables
    {
        private static ConfigEntry<bool> _enabled = null!;

        private static ConfigEntry<float> _dryTime = null!;
        private static ConfigEntry<float> _blowBonus = null!;
        private static ConfigEntry<int> _gramsPerBrick = null!;

        private static ConfigEntry<int> _clayCapacity = null!;
        private static ConfigEntry<float> _clayCapacityPerStrength = null!;

        private static ConfigEntry<int> _stackBase = null!;
        private static ConfigEntry<float> _placeRange = null!;
        private static ConfigEntry<float> _placeInterval = null!;

        private static ConfigEntry<int> _coinsPerBrick = null!;

        internal static void Bind(ConfigFile cfg)
        {
            _enabled = cfg.Bind(
                "General", "Enabled", true,
                "总开关。false = 所有数值保持游戏原样。");

            _dryTime = cfg.Bind(
                "Molds", "DryTimeSeconds", 25f,
                "一个模具在没人帮忙的情况下彻底干透需要多少秒。原版 25。调低 = 整个前期流程变快。");
            _blowBonus = cfg.Bind(
                "Molds", "BlowBonus", 0.5f,
                "一个人对着模具吹气时的干燥加速（+0.5 = 快 50%）。原版 0.5。");
            _gramsPerBrick = cfg.Bind(
                "Molds", "GramsPerBrick", 600,
                "一个砖位需要多少克黏土。原版 600。");

            _clayCapacity = cfg.Bind(
                "Carrying", "ClayCapacity", 1000,
                "玩家空手能携带多少克黏土。原版 1000。");
            _clayCapacityPerStrength = cfg.Bind(
                "Carrying", "ClayCapacityPerStrength", 0.15f,
                "每级力量额外增加的黏土容量，按基础值的比例计算。原版 0.15。");

            _stackBase = cfg.Bind(
                "Building", "StackBase", 3,
                "在力量加成之前，玩家一次能摞多少块砖。原版 3。");
            _placeRange = cfg.Bind(
                "Building", "PlaceRange", 6f,
                "从脚下到可放置砖块位置的距离（米）。原版 6。");
            _placeInterval = cfg.Bind(
                "Building", "PlaceInterval", 0.125f,
                "按住放置时，两次放置之间的间隔（秒）。原版 0.125。");

            _coinsPerBrick = cfg.Bind(
                "Economy", "CoinsPerBrick", 1,
                "某一层砖块价值的倍率。原版 1。");
        }

        internal static void Apply(GameTuning tuning, ManualLogSource log)
        {
            if (!_enabled.Value)
            {
                log.LogInfo("配置里已关闭调参，游戏数值保持不变。");
                return;
            }

            log.LogInfo("正在应用数值：");
            Dump(log, nameof(tuning.dryTimeSeconds), tuning.dryTimeSeconds);
            Dump(log, nameof(tuning.stackBase), tuning.stackBase);
            Dump(log, nameof(tuning.placeRange), tuning.placeRange);

            tuning.dryTimeSeconds = _dryTime.Value;
            tuning.blowBonus = _blowBonus.Value;
            tuning.gramsPerBrick = _gramsPerBrick.Value;
            tuning.clayCapacity = _clayCapacity.Value;
            tuning.clayCapacityPerStrength = _clayCapacityPerStrength.Value;
            tuning.stackBase = _stackBase.Value;
            tuning.placeRange = _placeRange.Value;
            tuning.placeInterval = _placeInterval.Value;
            tuning.coinsPerBrick = _coinsPerBrick.Value;

            log.LogInfo(
                $"  dryTimeSeconds={tuning.dryTimeSeconds} stackBase={tuning.stackBase} " +
                $"placeRange={tuning.placeRange} coinsPerBrick={tuning.coinsPerBrick}");
            log.LogInfo("数值已应用。");
        }

        private static void Dump(ManualLogSource log, string name, object value)
        {
            log.LogInfo($"  修改前 {name} = {value}");
        }
    }
}
