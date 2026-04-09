using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class ClimbConfig
    {
        public LayerMask ClimbableMask;
        public float WallCheckDistance;
        public float WallMinFacingDot;
        public float ClimbUpSpeed;
        public float ClimbDuration;
        public float ClimbStickSpeed;
    }

    public class ClimbState : IState<PlayerContext>
    {
        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Climb");
            ctx.Movement.BeginClimb();
        }

        public void OnUpdate(PlayerContext ctx)
        {
            if (ctx.Movement.HitCeilingThisFrame)
            {
                ctx.TransitionBroker.RequestTraversalExit();
                return;
            }

            bool lostWall = !ctx.Movement.IsNearClimbableWallUpperBody();
            bool releasedJump = !ctx.JumpHeld;
            bool releasedForward = !ctx.ForwardHeld;
            bool timeOver = ctx.Movement.IsClimbTimeOver;

            if (lostWall)
            {
                if (ctx.Movement.TryGetVaultLandPoint(out _))
                {
                    ctx.TransitionBroker.RequestTraversal(TraversalStateId.Vault);
                }
                else
                {
                    ctx.TransitionBroker.RequestTraversalExit();
                }
                return;
            }

            if (releasedJump || releasedForward || timeOver)
            {
                ctx.TransitionBroker.RequestTraversalExit();
                return;
            }

            // Genji-like: hold jump while touching wall to keep climbing up.
            ctx.Movement.RequestClimbMove();
        }

        public void OnExit(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Exit Climb");
            ctx.Movement.EndClimb();
            // Once wall climb ends, disallow re-entry until grounded.
            ctx.WallClimbLockedUntilGrounded = true;
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }

}
