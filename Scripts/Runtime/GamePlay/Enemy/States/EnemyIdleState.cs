namespace KuroAka
{
    public class EnemyIdleState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Idle);
            owner.Agent.isStopped = true;
            owner.Agent.ResetPath();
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
            owner.Agent.isStopped = false;
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
