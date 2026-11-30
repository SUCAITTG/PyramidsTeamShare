using System.Collections;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Pyramid.Core;
using Pyramid.Data;
using UnityEngine;

namespace PyramidsTuner
{
    /// <summary>
    /// Entry point. BepInEx loads this automatically from BepInEx/plugins/PyramidsTuner.dll.
    /// </summary>
    [BepInPlugin(Guid, "Pyramids Tuner", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.dsh.pyramids.tuner";
        public const string Version = "0.1.0";

        internal static ManualLogSource Log = null!;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo($"Pyramids Tuner {Version} loading");

            Tunables.Bind(Config);
            StartCoroutine(ApplyWhenWorldIsReady());
        }

        /// <summary>
        /// Waits until the gameplay scene is up (SceneContext present) and then applies the
        /// configured values onto the game's GameTuning asset.
        /// </summary>
        private IEnumerator ApplyWhenWorldIsReady()
        {
            var waited = 0f;
            while (true)
            {
                var contexts = Resources.FindObjectsOfTypeAll<SceneContext>();
                if (contexts != null && contexts.Length > 0)
                {
                    var tuning = contexts[0] != null ? contexts[0].GameTuning : null;
                    if (tuning != null)
                    {
                        yield return null; // let the game finish wiring itself up first
                        Tunables.Apply(tuning, Log);
                        yield break;
                    }
                }

                waited += Time.unscaledDeltaTime;
                if (waited > 120f)
                {
                    Log.LogWarning("Gave up waiting for a GameTuning instance; nothing was changed.");
                    yield break;
                }

                yield return null;
            }
        }
    }
}
