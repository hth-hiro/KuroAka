namespace KuroAka
{
    public class EnemyMoveState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Move);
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

            bool moveFinished = owner.Controller.TickMoveState();
            if (!moveFinished)
            {
                return;
            }

            if (owner.Controller.IsTargetInAttackRange())
            {
                owner.Controller.RequestState(EnemyStateId.Attack);
                return;
            }

            owner.Controller.RequestState(EnemyStateId.Chase);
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
