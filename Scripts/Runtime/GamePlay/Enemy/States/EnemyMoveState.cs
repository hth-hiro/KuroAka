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

            if (owner.Controller.IsPassiveNeutralized)
            {
                return;
            }

            if (owner.Controller.TryEnterBossGroggyStateIfNeeded())
            {
                return;
            }

            if (owner.Controller.IsBossMovePatternActive())
            {
                if (!owner.Controller.TickBossMovePattern())
                {
                    return;
                }

                if (owner.Controller.ShouldBlockBossCombatLogic())
                {
                    owner.Controller.TryEnterBossGroggyStateIfNeeded();
                    return;
                }

                owner.Controller.RequestBossCombatIdle();
                return;
            }

            if (owner.Controller.IsTargetLostForChase())
            {
                owner.Controller.RequestState(EnemyStateId.Comeback);
                return;
            }

            bool moveFinished = owner.Controller.TickMoveState();

            if (!moveFinished)
            {
                return;
            }

            if (owner.Controller.IsTargetLostForChase())
            {
                owner.Controller.RequestState(EnemyStateId.Comeback);
                return;
            }

            if (owner.Controller.IsBossMode())
            {
                owner.Controller.RequestBossCombatIdle();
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
            owner.Controller.NotifyMoveStateExited();
            EnemyNavMeshGuards.SetStopped(owner.Agent, false);
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
