using UnityEngine;

namespace KuroAka
{
    public static class BossPlayerMobilitySignals
    {
        private const GameplayTimeDomain k_gameplayTimeDomain = GameplayTimeDomain.Enemy;

        private static float s_lastGroundMobilityTime = float.NegativeInfinity;

        public static void NotifyGroundMobility()
        {
            s_lastGroundMobilityTime = GameplayTime.GetTime(k_gameplayTimeDomain);
        }

        public static bool HasRecentGroundMobility(float maxAgeSeconds = 4f)
        {
            float age = GameplayTime.GetTime(k_gameplayTimeDomain) - s_lastGroundMobilityTime;
            return age >= 0f && age <= Mathf.Max(0.01f, maxAgeSeconds);
        }
    }
}
