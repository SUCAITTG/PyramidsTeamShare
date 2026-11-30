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
    /// 入口。BepInEx 会从 BepInEx/plugins/PyramidsTuner.dll 自动加载它。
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
            Log.LogInfo($"Pyramids Tuner {Version} 正在加载");

            Tunables.Bind(Config);
            StartCoroutine(ApplyWhenWorldIsReady());
        }

        /// <summary>
        /// 等待游戏场景就绪（SceneContext 出现），然后把配置里的数值写到游戏的
        /// GameTuning 资产上。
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
                        yield return null; // 先让游戏自己把组件接完
                        Tunables.Apply(tuning, Log);
                        yield break;
                    }
                }

                waited += Time.unscaledDeltaTime;
                if (waited > 120f)
                {
                    Log.LogWarning("等待 GameTuning 实例超时，本次没有修改任何数值。");
                    yield break;
                }

                yield return null;
            }
        }
    }
}
