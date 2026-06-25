namespace KuroAka
{
    public class EnemyChaseState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Chase);
            owner.Controller.SetAgentSpeed(owner.Config.ChaseSpeedMultiplier);
            owner.Controller.MarkChaseStart();
            EnemyNavMeshGuards.SetStopped(owner.Agent, false);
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

            if (!owner.Controller.HasTarget())
            {
                owner.Controller.RequestState(EnemyStateId.Comeback);
                return;
            }

            if (owner.Controller.IsBossMode())
            {
                if (owner.Controller.TryEnsureBossPatternExecution())
                {
                    return;
                }

                owner.Controller.TrySetDestination(owner.Controller.GetTarget().position);

                if (owner.Controller.ShouldBossLeaveChaseForCombatIdle())
                {
                    owner.Controller.RequestBossCombatIdle();
                }

                return;
            }

            if (owner.Config.Type == EnemyType.Ranged
                && !owner.Controller.ShouldSkipRangedChaseDuration()
                && owner.Controller.IsChaseDurationExpired())
            {
                owner.Controller.RequestState(EnemyStateId.Comeback);
                return;
            }

            if (owner.Controller.IsTargetLostForChase())
            {
                owner.Controller.RequestState(EnemyStateId.Comeback);
                return;
            }

            owner.Controller.TickEliteStealthMoveChase();

            if (owner.Controller.TryBeginEliteStealthMove())
            {
                return;
            }

            if (owner.Controller.IsTargetInAttackRange())
            {
                owner.Controller.RequestState(EnemyStateId.Attack);
                return;
            }

            if (!owner.Controller.IsEliteStealthSequenceActive())
            {
                owner.Controller.TickEliteTeleportChase();

                if (owner.Controller.TryBeginEliteTeleport())
                {
                    return;
                }
            }

            if (owner.Config.Type == EnemyType.Melee && owner.Controller.CanMeleeDashFromChase())
            {
                if (owner.Controller.TryBeginMeleeDash())
                {
                    return;
                }
            }

            owner.Controller.TrySetDestination(owner.Controller.GetTarget().position);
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
