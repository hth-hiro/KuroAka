using UnityEngine;

namespace KuroAka
{
    public class ReloadState : IState<PlayerContext>
    {
        private static readonly int s_reloadTrigger = Animator.StringToHash("Reload");

        public void OnEnter(PlayerContext owner)
        {
            KuLogger.Log("[Player] Enter Reload");
            owner.Animator.SetTrigger(s_reloadTrigger);
            if (owner.Combat.TryStartReload())
            {
                PlayerPassiveSkillController controller = PlayerPassiveSkillController.Instance;
                if (controller != null)
                {
                    controller.OnReloadTriggered();
                }
            }
        }

        public void OnUpdate(PlayerContext owner)
        {
            owner.TransitionBroker.RequestCombat(CombatStateId.None);
        }

        public void OnExit(PlayerContext owner)
        {
            KuLogger.Log("[Player] Exit Reload");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
