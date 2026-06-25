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

            if (Time.time < owner.HitReactEndTime)

            {

                return;

            }



            owner.TransitionBroker.RequestCombat(CombatStateId.None);

        }



        public void OnExit(PlayerContext owner)

        {

            owner.HitReactEndTime = 0f;

            KuLogger.Log("[Player] Exit HitReact");

        }



        public bool CanTransitionTo(int nextStateId)

        {

            return true;

        }

    }

}

