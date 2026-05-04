using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class SmokeUltimateConfig
    {
        public float Duration = 10f;
        public float RestealthDelay = 1f;
        public float MoveSpeedMultiplier = 1.2f;
        public float StartAnimationLockDuration = 0.35f;
    }

    public class SmokeUltimateState : IState<PlayerContext>
    {
        private static readonly int s_smokeUltimateStart = Animator.StringToHash("SmokeUltimateStart");

        private float m_endTime;
        private float m_restealthAt;
        private float m_unlockInputAt;
        private bool m_isStealthed;

        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter SmokeUltimate");

            if (!ctx.UltimateGauge.TryConsumeForUltimate())
            {
                ctx.TransitionBroker.RequestSpecialExit();
                return;
            }

            ctx.Animator.SetTrigger(s_smokeUltimateStart);
            ctx.Movement.SetUltimateMoveSpeedMultiplier(ctx.Movement.SmokeUltimateConfig.MoveSpeedMultiplier);
            ctx.SpecialStateInputLocked = true;
            SetStealthState(ctx, true);

            m_restealthAt = float.PositiveInfinity;
            m_unlockInputAt = Time.time + Mathf.Max(0f, ctx.Movement.SmokeUltimateConfig.StartAnimationLockDuration);
            m_endTime = Time.time + Mathf.Max(0f, ctx.Movement.SmokeUltimateConfig.Duration);
        }

        public void OnUpdate(PlayerContext ctx)
        {
            if (ctx.SpecialStateInputLocked && Time.time >= m_unlockInputAt)
            {
                ctx.SpecialStateInputLocked = false;
            }

            if (Time.time >= m_endTime)
            {
                ctx.TransitionBroker.RequestSpecialExit();
                return;
            }

            bool attacked = ctx.DidSuccessfulAttackThisFrame;
            if (attacked)
            {
                if (m_isStealthed)
                {
                    SetStealthState(ctx, false);
                }

                m_restealthAt = Time.time + Mathf.Max(0f, ctx.Movement.SmokeUltimateConfig.RestealthDelay);
                return;
            }

            if (!m_isStealthed && Time.time >= m_restealthAt)
            {
                SetStealthState(ctx, true);
            }
        }

        public void OnExit(PlayerContext ctx)
        {
            ctx.Movement.SetUltimateMoveSpeedMultiplier(1f);
            ctx.SpecialStateInputLocked = false;
            SetStealthState(ctx, false);
            ctx.UltimateGauge.SetUltimateActive(false);

            KuLogger.Log("[Player] Exit SmokeUltimate");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }

        private void SetStealthState(PlayerContext ctx, bool isStealthed)
        {
            m_isStealthed = isStealthed;
            ctx.StealthVisibility.SetStealthed(isStealthed);

            if (isStealthed)
            {
                ctx.FullscreenSmokeController.PlaySmokeIn();
            }
            else
            {
                ctx.FullscreenSmokeController.PlaySmokeOut();
            }
        }
    }
}
