using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public static class EnemyNavMeshGuards
    {
        public static bool CanControl(NavMeshAgent agent)
        {
            return agent != null && agent.enabled && agent.isOnNavMesh;
        }

        public static void SetStopped(NavMeshAgent agent, bool isStopped)
        {
            if (!CanControl(agent))
            {
                return;
            }

            agent.isStopped = isStopped;
        }

        public static void ResetPath(NavMeshAgent agent)
        {
            if (!CanControl(agent))
            {
                return;
            }

            agent.ResetPath();
        }
    }
}
