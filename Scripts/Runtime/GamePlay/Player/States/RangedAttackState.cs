using UnityEngine;

namespace KuroAka
{
    public class RangedAttackState : IState<PlayerContext>
    {
        public void OnEnter(PlayerContext owner)
        {
            KuLogger.Log("[Player] Enter RangedAttack");
        }

        public void OnUpdate(PlayerContext owner)
        {
            owner.TransitionBroker.RequestCombat(CombatStateId.None);
        }

        public void OnExit(PlayerContext owner)
        {
            KuLogger.Log("[Player] Exit RangedAttack");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
