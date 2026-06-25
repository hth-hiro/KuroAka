using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class VaultConfig
    {
        public float RayForwardOffset;
        public float RayDownDistance;
        public float LandEpsilon;
    }

    public class VaultState : IState<PlayerContext>
    {
        private const float k_vaultExitNormalizedTime = 1f;
        private static readonly int s_vaultStateShortNameHash = Animator.StringToHash("Vault");

        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Vault");
            BossPlayerMobilitySignals.NotifyGroundMobility();

            ctx.Movement.EndClimb();

            ctx.Animator.applyRootMotion = true;
        }

        public void OnUpdate(PlayerContext ctx)
        {
            AnimatorStateInfo stateInfo = ctx.Animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.shortNameHash != s_vaultStateShortNameHash)
            {
                return;
            }

            if (stateInfo.normalizedTime < k_vaultExitNormalizedTime)
            {
                return;
            }

            ctx.WallClimbLockedUntilGrounded = true;
            ctx.TransitionBroker.RequestTraversalExit();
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
