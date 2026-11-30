using BepInEx.Configuration;
using BepInEx.Logging;
using Pyramid.Data;

namespace PyramidsTuner
{
    /// <summary>
    /// The configurable numbers. Defaults are the game's own vanilla values
    /// (taken from Pyramid.Data.GameTuning), so an untouched config changes nothing.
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
                "Master switch. False = leave every number exactly as the game ships it.");

            _dryTime = cfg.Bind(
                "Molds", "DryTimeSeconds", 25f,
                "Seconds for a full mold to dry with no help. Vanilla 25. Lower = the whole early game runs faster.");
            _blowBonus = cfg.Bind(
                "Molds", "BlowBonus", 0.5f,
                "Drying speed bonus while one player blows on a mold (+0.5 = 50% faster). Vanilla 0.5.");
            _gramsPerBrick = cfg.Bind(
                "Molds", "GramsPerBrick", 600,
                "Clay (grams) one brick cavity needs. Vanilla 600.");

            _clayCapacity = cfg.Bind(
                "Carrying", "ClayCapacity", 1000,
                "Grams of clay a player can carry with bare hands. Vanilla 1000.");
            _clayCapacityPerStrength = cfg.Bind(
                "Carrying", "ClayCapacityPerStrength", 0.15f,
                "Extra clay capacity per Strength level, as a fraction of the base. Vanilla 0.15.");

            _stackBase = cfg.Bind(
                "Building", "StackBase", 3,
                "Bricks a player can stack before Strength levels. Vanilla 3.");
            _placeRange = cfg.Bind(
                "Building", "PlaceRange", 6f,
                "Metres from your feet to an empty slot you can place into. Vanilla 6.");
            _placeInterval = cfg.Bind(
                "Building", "PlaceInterval", 0.125f,
                "Seconds between placements while holding the action. Vanilla 0.125.");

            _coinsPerBrick = cfg.Bind(
                "Economy", "CoinsPerBrick", 1,
                "Multiplier on the brick value of a layer. Vanilla 1.");
        }

        internal static void Apply(GameTuning tuning, ManualLogSource log)
        {
            if (!_enabled.Value)
            {
                log.LogInfo("Tuner disabled in config - game values untouched.");
                return;
            }

            log.LogInfo("Applying tuning:");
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
            log.LogInfo("Tuning applied.");
        }

        private static void Dump(ManualLogSource log, string name, object value)
        {
            log.LogInfo($"  before {name} = {value}");
        }
    }
}
