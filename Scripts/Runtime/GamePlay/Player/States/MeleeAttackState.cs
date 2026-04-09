using UnityEngine;

namespace KuroAka
{
    public class MeleeAttackState : IState<PlayerContext>
    {
        public void OnEnter(PlayerContext owner)
        {
            KuLogger.Log("[Player] Enter MeleeAttack");
        }

        public void OnUpdate(PlayerContext owner)
        {
            owner.TransitionBroker.RequestCombat(CombatStateId.None);
        }

        public void OnExit(PlayerContext owner)
        {
            KuLogger.Log("[Player] Exit MeleeAttack");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
