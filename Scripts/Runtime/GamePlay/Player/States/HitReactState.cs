using UnityEngine;

namespace KuroAka
{
    public class HitReactState : IState<PlayerContext>
    {
        public void OnEnter(PlayerContext owner)
        {
            KuLogger.Log("[Player] Enter HitReact");
        }

        public void OnUpdate(PlayerContext owner)
        {
            owner.TransitionBroker.RequestCombat(CombatStateId.None);
        }

        public void OnExit(PlayerContext owner)
        {
            KuLogger.Log("[Player] Exit HitReact");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }
}
