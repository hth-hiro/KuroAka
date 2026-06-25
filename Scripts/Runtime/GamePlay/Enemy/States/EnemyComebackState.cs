namespace KuroAka
{
    public class EnemyComebackState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Comeback);
            owner.Controller.SetAgentSpeed(owner.Config.PatrolSpeedMultiplier);
            EnemyNavMeshGuards.SetStopped(owner.Agent, false);
            owner.Controller.TrySetDestination(owner.Controller.GetPatrolAnchor());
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

            if (owner.Controller.IsTargetInDetectRange())
            {
                owner.Controller.RequestState(EnemyStateId.Chase);
                return;
            }

            if (owner.Controller.IsAgentReachedDestination())
            {
                owner.Controller.RequestState(EnemyStateId.Idle);
            }
        }

        public void OnExit(EnemyContext owner)
        {
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
