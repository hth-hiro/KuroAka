using UnityEngine;

namespace KuroAka
{
    public class MeleeAttackState : IState<PlayerContext>
    {
        private static readonly int s_meleeAttackTrigger = Animator.StringToHash("MeleeAttack");

        public void OnEnter(PlayerContext owner)
        {
            KuLogger.Log("[Player] Enter MeleeAttack");
            if (!owner.Combat.TryMeleeAttack(owner.AimCamera))
            {
                return;
            }

            owner.DidSuccessfulAttackThisFrame = true;
            owner.Animator.SetTrigger(s_meleeAttackTrigger);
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
