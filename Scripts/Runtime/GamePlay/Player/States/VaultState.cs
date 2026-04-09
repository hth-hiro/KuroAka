using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class VaultConfig
    {
        public float RayHeightOffset;
        public float RayForwardOffset;
        public float RayDownDistance;
        public float LandEpsilon;
        public float ClipDuration;
    }

    public class VaultState : IState<PlayerContext>
    {
        private float m_elapsed;

        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Vault");

            m_elapsed = 0f;
            ctx.Movement.EndClimb();

            ctx.Animator.applyRootMotion = true;
        }

        public void OnUpdate(PlayerContext ctx)
        {
            m_elapsed += Time.deltaTime;
            if (m_elapsed >= ctx.Movement.VaultConfig.ClipDuration)
            {
                ctx.WallClimbLockedUntilGrounded = true;
                ctx.TransitionBroker.RequestTraversalExit();
            }
        }

        public void OnExit(PlayerContext ctx)
        {
            ctx.Animator.applyRootMotion = false;

            KuLogger.Log("[Player] Exit Vault");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }

}
