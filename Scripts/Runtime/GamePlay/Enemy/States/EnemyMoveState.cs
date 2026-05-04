namespace KuroAka
{
    public class EnemyMoveState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Move);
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
            EnemyNavMeshGuards.SetStopped(owner.Agent, false);
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
