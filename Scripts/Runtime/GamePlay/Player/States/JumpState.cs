using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class JumpConfig
    {
        public float JumpHeight;
        public float CoyoteTime;
    }

    public class JumpState : IState<PlayerContext>
    {
        private bool m_leftGround;

        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Jump");
            m_leftGround = false;
            ctx.Movement.BeginJump();
            ctx.Animator.SetTrigger(Animator.StringToHash("Jump"));
        }

        public void OnUpdate(PlayerContext ctx)
        {
            ctx.Movement.RequestAirMove();

            if (ctx.JumpHeld
                && ctx.ForwardHeld
                && !ctx.WallClimbLockedUntilGrounded
                && !ctx.Movement.IsGrounded
                && ctx.Movement.IsNearClimbableWall())
            {
                ctx.TransitionBroker.RequestTraversal(TraversalStateId.Climb);
                return;
            }

            if (!ctx.Movement.IsGrounded)
            {
                m_leftGround = true;
                return;
            }

            // 점프 후 공중에 떴다가 착지했을 때만 Idle로
            if (m_leftGround && ctx.Movement.VerticalVelocity <= 0f)
            {
                ctx.TransitionBroker.RequestLocomotion(LocomotionStateId.Idle);
            }
        }

        public void OnExit(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Exit Jump");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }
    }

}
