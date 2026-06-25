using UnityEngine;

namespace KuroAka
{
    public static class StageStateService
    {
        private static StageStateManager s_current;

        public static bool HasManager => s_current != null;
        public static StageStateManager Current => s_current;

        public static bool Bind(StageStateManager manager)
        {
            if (manager == null)
            {
                return false;
            }

            if (s_current != null && s_current != manager)
            {
                KuLogger.LogWarning("StageStateService: StageStateManager is already bound.");
                return false;
            }

            s_current = manager;
            return true;
        }

        public static void Unbind(StageStateManager manager)
        {
            if (s_current == manager)
            {
                s_current = null;
            }
        }

        public static bool RegisterMonster(StageMonsterTracker tracker)
        {
            if (s_current == null)
            {
                return false;
            }

            return s_current.RegisterMonster(tracker);
        }

        public static void UnregisterMonster(StageMonsterTracker tracker)
        {
            s_current?.UnregisterMonster(tracker);
        }

        public static void TryNotifyBossDefeated(GameObject defeatedTarget)
        {
            if (s_current == null || defeatedTarget == null)
            {
                return;
            }

            s_current.NotifyBossDefeated(defeatedTarget);
        }
    }
}
