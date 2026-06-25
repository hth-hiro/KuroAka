using UnityEngine;

namespace KuroAka
{
    public static class BossPlayerThreatSignals
    {
        private const GameplayTimeDomain k_gameplayTimeDomain = GameplayTimeDomain.Enemy;

        private static float s_lastThreatTime = float.NegativeInfinity;

        public static void NotifyThreat()
        {
            s_lastThreatTime = GameplayTime.GetTime(k_gameplayTimeDomain);
        }

        public static bool HasRecentThreat(float maxAgeSeconds = 0.35f)
        {
            float age = GameplayTime.GetTime(k_gameplayTimeDomain) - s_lastThreatTime;
            return age >= 0f && age <= Mathf.Max(0.01f, maxAgeSeconds);
        }
    }
}
