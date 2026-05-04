namespace KuroAka
{
    public class EnemyAttackState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Attack);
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

            if (!owner.Controller.HasTarget())
            {
                owner.Controller.RequestState(EnemyStateId.Comeback);
                return;
            }

            if (!owner.Controller.IsTargetInAttackRange())
            {
                owner.Controller.RequestState(EnemyStateId.Chase);
                return;
            }

            if (!owner.Controller.CanAttackNow() && !owner.Runtime.IsAttackInProgress)
            {
                return;
            }

            if (!owner.Runtime.IsAttackInProgress)
            {
                if (owner.Config.Type == EnemyType.Melee && owner.Controller.TryBeginMeleeDash())
                {
                    return;
                }

                owner.Controller.StartAttackWindup();
                return;
            }

            if (!owner.Controller.IsAttackWindupDone())
            {
                return;
            }

            owner.Controller.TryPerformAttack();
            owner.Controller.CompleteAttackCooldown();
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
