namespace KuroAka
{
    public class EnemyIdleState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Idle);
            EnemyNavMeshGuards.SetStopped(owner.Agent, true);
            EnemyNavMeshGuards.ResetPath(owner.Agent);
        }

        public void OnUpdate(EnemyContext owner)
        {
            if (!owner.Damageable.IsAlive)
            {
                owner.Controller.ForceState(EnemyStateId.Dead);
                return;
            }

            if (owner.Controller.IsTargetInDetectRange() || owner.Controller.IsDamagedThisFrame())
            {
                owner.Controller.RequestState(EnemyStateId.Chase);
                return;
            }

            if (owner.Controller.IsIdleDurationElapsed())
            {
                owner.Controller.RequestState(EnemyStateId.Patrol);
            }
        }

        public void OnExit(EnemyContext owner)
        {
            EnemyNavMeshGuards.SetStopped(owner.Agent, false);
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
