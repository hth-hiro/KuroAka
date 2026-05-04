using UnityEngine;

namespace KuroAka
{
    public class RangedAttackState : IState<PlayerContext>
    {
        private static readonly int s_rangedAttackTrigger = Animator.StringToHash("RangedAttack");

        public void OnEnter(PlayerContext owner)
        {
            KuLogger.Log("[Player] Enter RangedAttack");
            if (!owner.Combat.TryFire(owner.AimCamera))
            {
                return;
            }

            owner.DidSuccessfulAttackThisFrame = true;
            owner.Animator.SetTrigger(s_rangedAttackTrigger);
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
