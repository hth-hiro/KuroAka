using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public static class GameplayTime
    {
        private const int k_domainCount = 8;

        private static readonly float[] s_layerScales = new float[k_domainCount];
        private static readonly float[] s_effectiveScales = new float[k_domainCount];
        private static readonly float[] s_deltaTimes = new float[k_domainCount];
        private static readonly float[] s_times = new float[k_domainCount];
        private static readonly List<GameplayTimeHandle>[] s_handles = new List<GameplayTimeHandle>[k_domainCount];
        private static readonly List<GameplayTimeHandle> s_notifyBuffer = new(16);

        private static bool s_isInitialized;
        private static bool s_isWorldPaused;
        private static GameplayTimeRunner s_runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_isInitialized = false;
            s_isWorldPaused = false;
            s_runner = null;

            for (int i = 0; i < k_domainCount; i++)
            {
                s_layerScales[i] = 1f;
                s_effectiveScales[i] = 1f;
                s_deltaTimes[i] = 0f;
                s_times[i] = 0f;

                if (s_handles[i] != null)
                {
                    s_handles[i].Clear();
                }
            }

            s_notifyBuffer.Clear();
        }

        public static GameplayTimeHandle Subscribe(
            GameplayTimeDomain domain,
            IGameplayTimeScaleListener listener = null)
        {
            EnsureInitialized();

            int index = ToIndex(domain);
            GameplayTimeHandle handle = new GameplayTimeHandle(domain, listener);
            s_handles[index].Add(handle);
            listener?.OnGameplayTimeScaleChanged(s_effectiveScales[index]);
            return handle;
        }

        public static void SetLayerScale(GameplayTimeDomain domain, float scale)
        {
            EnsureInitialized();

            int index = ToIndex(domain);
            float clampedScale = Mathf.Max(0f, scale);
            if (Mathf.Approximately(s_layerScales[index], clampedScale))
            {
                return;
            }

            s_layerScales[index] = clampedScale;
            RefreshEffectiveScale(domain);
        }

        public static float GetLayerScale(GameplayTimeDomain domain)
        {
            EnsureInitialized();
            return s_layerScales[ToIndex(domain)];
        }

        public static float GetScale(GameplayTimeDomain domain)
        {
            EnsureInitialized();
            return s_effectiveScales[ToIndex(domain)];
        }

        public static float GetDeltaTime(GameplayTimeDomain domain)
        {
            EnsureInitialized();
            return s_deltaTimes[ToIndex(domain)];
        }

        public static float GetTime(GameplayTimeDomain domain)
        {
            EnsureInitialized();
            return s_times[ToIndex(domain)];
        }

        public static void ResetLayerScales()
        {
            EnsureInitialized();

            for (int i = 0; i < k_domainCount; i++)
            {
                s_layerScales[i] = 1f;
            }

            RefreshAllEffectiveScales();
        }

        internal static void Unsubscribe(GameplayTimeHandle handle)
        {
            if (handle == null)
            {
                return;
            }

            int index = ToIndex(handle.Domain);
            if (s_handles[index] != null)
            {
                s_handles[index].Remove(handle);
            }
        }

        internal static void Tick(float unscaledDeltaTime)
        {
            EnsureInitialized();

            float safeDeltaTime = Mathf.Max(0f, unscaledDeltaTime);
            for (int i = 0; i < k_domainCount; i++)
            {
                float dt = safeDeltaTime * s_effectiveScales[i];
                s_deltaTimes[i] = dt;
                s_times[i] += dt;
            }
        }

        internal static void SetWorldPaused(bool isPaused)
        {
            EnsureInitialized();

            if (s_isWorldPaused == isPaused)
            {
                return;
            }

            s_isWorldPaused = isPaused;
            RefreshAllEffectiveScales();
        }

        private static void EnsureInitialized()
        {
            if (s_isInitialized)
            {
                return;
            }

            s_isInitialized = true;
            for (int i = 0; i < k_domainCount; i++)
            {
                s_layerScales[i] = 1f;
                s_effectiveScales[i] = 1f;
                s_deltaTimes[i] = 0f;
                s_times[i] = 0f;
                s_handles[i] ??= new List<GameplayTimeHandle>(8);
            }

            EnsureRunner();
        }

        private static void EnsureRunner()
        {
            if (s_runner != null)
            {
                return;
            }

            GameObject runnerObject = new GameObject("[GameplayTime]");
            Object.DontDestroyOnLoad(runnerObject);
            s_runner = runnerObject.AddComponent<GameplayTimeRunner>();
        }

        private static void RefreshAllEffectiveScales()
        {
            for (int i = 0; i < k_domainCount; i++)
            {
                RefreshEffectiveScale((GameplayTimeDomain)i);
            }
        }

        private static void RefreshEffectiveScale(GameplayTimeDomain domain)
        {
            int index = ToIndex(domain);
            float pauseScale = ShouldIgnoreWorldPause(domain) || !s_isWorldPaused ? 1f : 0f;
            float newScale = s_layerScales[index] * pauseScale;
            if (Mathf.Approximately(s_effectiveScales[index], newScale))
            {
                return;
            }

            s_effectiveScales[index] = newScale;
            NotifyScaleChanged(index, newScale);
        }

        private static void NotifyScaleChanged(int index, float scale)
        {
            List<GameplayTimeHandle> handles = s_handles[index];
            if (handles == null || handles.Count == 0)
            {
                return;
            }

            s_notifyBuffer.Clear();
            s_notifyBuffer.AddRange(handles);

            for (int i = 0; i < s_notifyBuffer.Count; i++)
            {
                s_notifyBuffer[i].Listener?.OnGameplayTimeScaleChanged(scale);
            }

            s_notifyBuffer.Clear();
        }

        private static bool ShouldIgnoreWorldPause(GameplayTimeDomain domain)
        {
            return domain == GameplayTimeDomain.UI;
        }

        private static int ToIndex(GameplayTimeDomain domain)
        {
            return Mathf.Clamp((int)domain, 0, k_domainCount - 1);
        }
    }
}
