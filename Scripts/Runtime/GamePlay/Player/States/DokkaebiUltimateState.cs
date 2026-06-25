using System;

using UnityEngine;



namespace KuroAka

{

    [Serializable]

    public class DokkaebiUltimateConfig

    {

        public float Duration = 10f;

        public float NonPlayerScale = 0.1f;

    }



    public sealed class DokkaebiUltimateState : IState<PlayerContext>

    {

        private static readonly int s_dokkaebiUltimateStart = Animator.StringToHash("DokkaebiUltimateStart");



        private float m_endTime;



        public void OnEnter(PlayerContext ctx)

        {

            KuLogger.Log("[Player] Enter DokkaebiUltimate");

            if (!ctx.UltimateGauge.TryConsumeForUltimate())

            {

                ctx.TransitionBroker.RequestSpecialExit();

                return;

            }



            DokkaebiUltimateController controller = ctx.DokkaebiUltimateController;

            if (controller == null)

            {

                KuLogger.LogWarning("[Player] Missing DokkaebiUltimateController.");

                ctx.TransitionBroker.RequestSpecialExit();

                return;

            }



            ctx.Animator.SetTrigger(s_dokkaebiUltimateStart);

            ctx.StealthVisibility.SetStealthed(true);

            ctx.FullscreenSmokeController.PlaySmokeIn();

            controller.BeginUltimate(

                ctx.Movement.DokkaebiUltimateConfig.Duration,

                ctx.Movement.DokkaebiUltimateConfig.NonPlayerScale);

            m_endTime = Time.time + Mathf.Max(0.1f, ctx.Movement.DokkaebiUltimateConfig.Duration);

        }



        public void OnUpdate(PlayerContext ctx)

        {

            if (Time.time >= m_endTime)

            {

                ctx.TransitionBroker.RequestSpecialExit();

                return;

            }



            if (ctx.DokkaebiUltimateController != null)

            {

                ctx.DokkaebiUltimateController.SetYondooHeld(ctx.YondooHeld);

            }



            // Keep Shift available during ultimate by forcing execution cooldown ready.

            ctx.Movement.ResetExecutionCooldown();

        }



        public void OnExit(PlayerContext ctx)

        {

            if (ctx.DokkaebiUltimateController != null)

            {

                ctx.DokkaebiUltimateController.EndUltimate();

            }



            ctx.StealthVisibility.SetStealthed(false);

            ctx.UltimateGauge.SetUltimateActive(false);

            ctx.FullscreenSmokeController.PlaySmokeOut();

            KuLogger.Log("[Player] Exit DokkaebiUltimate");

        }



        public bool CanTransitionTo(int nextStateId)

        {

            return true;

        }

    }

}

