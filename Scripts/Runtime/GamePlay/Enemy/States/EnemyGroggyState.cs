namespace KuroAka
{
    public class EnemyGroggyState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Groggy);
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

            if (owner.Controller.IsBossMode() && owner.Controller.HasActiveBossPattern())
            {
                if (!owner.Controller.TickBossAttackPattern())
                {
                    return;
                }

                if (owner.Controller.ShouldBlockBossCombatLogic())
                {
                    return;
                }

                owner.Controller.RequestBossCombatIdle();
                return;
            }

            if (owner.Controller.IsBossGroggy())
            {
                return;
            }

            owner.Controller.RequestBossCombatIdle();
        }

        public void OnExit(EnemyContext owner)
        {
            if (owner.Controller.IsBossMode())
            {
                KuLogger.Log("[Boss] FSM Groggy end");
            }
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
