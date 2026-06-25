using UnityEngine;

namespace KuroAka
{
    public class EnemyPatrolState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Patrol);
            owner.Controller.SetAgentSpeed(owner.Config.PatrolSpeedMultiplier);
            EnemyNavMeshGuards.SetStopped(owner.Agent, false);
            TrySetNextPatrolPoint(owner);
        }

        public void OnUpdate(EnemyContext owner)
        {
            if (!owner.Damageable.IsAlive)
            {
                owner.Controller.ForceState(EnemyStateId.Dead);
                return;
            }

            if (owner.Controller.ShouldForceEliteChase())
            {
                owner.Controller.RequestState(EnemyStateId.Chase);
                return;
            }

            if (owner.Controller.HasNearbyEngagedAlly())
            {
                owner.Controller.EnterCombatFromAllyAlert();
                return;
            }

            if (owner.Controller.IsTargetInDetectRange() || owner.Controller.IsDamagedThisFrame())
            {
                owner.Controller.RequestState(EnemyStateId.Chase);
                return;
            }

            if (owner.Controller.IsAgentReachedDestination())
            {
                owner.Controller.RequestState(EnemyStateId.Idle);
                return;
            }

            if (Vector3.Distance(owner.Controller.GetPatrolAnchor(), owner.Controller.transform.position) > Mathf.Max(0f, owner.Config.PatrolRadius) * 1.5f)
            {
                owner.Controller.RequestState(EnemyStateId.Comeback);
            }
        }

        public void OnExit(EnemyContext owner)
        {
            EnemyNavMeshGuards.ResetPath(owner.Agent);
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }

        private static void TrySetNextPatrolPoint(EnemyContext owner)
        {
            if (owner.Controller.TryPickRandomPatrolPoint(out Vector3 point))
            {
                owner.Runtime.PatrolDestination = point;
                owner.Controller.TrySetDestination(point);
            }
            else
            {
                owner.Controller.TrySetDestination(owner.Controller.GetPatrolAnchor());
            }
        }
    }
}
