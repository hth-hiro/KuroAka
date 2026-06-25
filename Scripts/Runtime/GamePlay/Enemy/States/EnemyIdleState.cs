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

            if (owner.Controller.IsBossMode())
            {
                TickBossCombatIdle(owner);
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

            DetectVolumeMode detectMode = owner.Controller.ShouldUseIdleSphereDetect()
                ? DetectVolumeMode.Sphere
                : DetectVolumeMode.Default;
            if (owner.Controller.IsTargetInDetectRange(detectMode) || owner.Controller.IsDamagedThisFrame())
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

        private static void TickBossCombatIdle(EnemyContext owner)
        {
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

            if (owner.Controller.TryEnsureBossPatternExecution())
            {
                return;
            }

            if (owner.Controller.TryBeginBossPatternFromChase())
            {
                return;
            }

            owner.Controller.RequestState(EnemyStateId.Chase);
        }
    }
}
