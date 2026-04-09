using UnityEngine;

namespace KuroAka
{
    public class ReloadState : IState<PlayerContext>
    {
        public void OnEnter(PlayerContext owner)
        {
            KuLogger.Log("[Player] Enter Reload");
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
