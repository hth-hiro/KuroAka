using System;
using UnityEngine;

// 처형 스킬: 에임 반경 내 적이 있으면 뒤로 순간이동 후 피해, 없으면 카메라 방향 3D 대시.
namespace KuroAka
{
    [Serializable]
    public class ExecutionConfig
    {
        public float Cooldown;
        public float DetectRadius = 1f;
        public float AimLockRadius = 1f;
        public float AimLockRadiusUi = 1.2f;
        public Vector3 AimLockAnchorOffset = new Vector3(0f, 1f, 0f);
        public float Damage;
        public Vector3 BehindLocalOffset;
        public float MaxAimDistance;
        public float DashDistance;
        public float DashSpeedMultiplier;
        public LayerMask EnemyMask;
        public bool RequireLineOfSight = true;
        public LayerMask ObstacleMask = ~0;
    }

    public class ExecutionState : IState<PlayerContext>
    {
        private enum Phase
        {
            None,
            Dash,
        }

        private Phase m_phase;
        private float m_dashTravelled;
        private Vector3 m_dashDirection;
        private bool m_hasStartedCast;
        private bool m_shouldResetCooldown;
        private bool m_shouldExitOnUpdate;

        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Execution");
            m_phase = Phase.None;
            m_hasStartedCast = false;
            m_shouldResetCooldown = false;
            m_shouldExitOnUpdate = false;
            ctx.ExecutionConsumesMovement = false;

            if (!ctx.Movement.TryBeginExecutionCast())
            {
                m_shouldExitOnUpdate = true;
                return;
            }

            m_hasStartedCast = true;
            ctx.DidSuccessfulAttackThisFrame = true;
            Camera cam = ctx.AimCamera;
            Ray aimRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            if (ExecutionTargetResolver.TryGetBestTarget(
                    aimRay,
                    ctx.Movement.ExecutionConfig,
                    ExecutionLockMode.Execution,
                    out Damageable target,
                    out Collider hitCollider))
            {
                PerformTeleportBehind(ctx, target.transform);
                EnemyController bossTarget = target.GetComponentInParent<EnemyController>();
                bool killed = false;
                if (bossTarget != null && bossTarget.TryConsumeBossFinaleExecution())
                {
                    killed = true;
                }
                else
                {
                    target.TryApplyDamage(
                        ctx.Movement.ExecutionConfig.Damage,
                        ctx.Movement.gameObject,
                        hitCollider,
                        false,
                        true,
                        out killed);
                }

                if (killed)
                {
                    TryRegisterExecutionSkillKill(ctx, bossTarget != null);
                    m_shouldResetCooldown = true;
                }

                ctx.TransitionBroker.ClearExecutionInputBuffer();
                m_shouldExitOnUpdate = true;
                return;
            }

            m_dashDirection = cam.transform.forward.normalized;
            if (m_dashDirection.sqrMagnitude < 0.0001f)
            {
                m_dashDirection = ctx.Movement.transform.forward;
            }

            m_dashTravelled = 0f;
            m_phase = Phase.Dash;
            BossPlayerMobilitySignals.NotifyGroundMobility();
            ctx.ExecutionConsumesMovement = true;
        }

        public void OnUpdate(PlayerContext ctx)
        {
            if (m_shouldExitOnUpdate)
            {
                m_shouldExitOnUpdate = false;
                ctx.TransitionBroker.RequestCombat(CombatStateId.None);
                return;
            }

            if (m_phase != Phase.Dash)
            {
                return;
            }

            float dashDistance = ctx.Movement.ExecutionConfig.DashDistance;
            float speed = Mathf.Max(0.001f, ctx.Movement.MoveSpeed * ctx.Movement.ExecutionConfig.DashSpeedMultiplier);
            float step = speed * Time.deltaTime;
            float remaining = dashDistance - m_dashTravelled;
            float move = Mathf.Min(step, remaining);
            ctx.Movement.MoveCharacter(m_dashDirection * move);
            m_dashTravelled += move;

            if (m_dashTravelled >= dashDistance - 0.001f)
            {
                ctx.TransitionBroker.RequestCombat(CombatStateId.None);
            }
        }

        public void OnExit(PlayerContext ctx)
        {
            ctx.ExecutionConsumesMovement = false;

            if (m_hasStartedCast)
            {
                if (m_shouldResetCooldown)
                {
                    ctx.Movement.ResetExecutionCooldown();
                }
                else
                {
                    ctx.Movement.CompleteExecutionCastAndStartCooldown();
                }
            }

            KuLogger.Log("[Player] Exit Execution");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }

        private void TryRegisterExecutionSkillKill(PlayerContext ctx, bool wasBossExecution)
        {
            if (ctx.UltimateGauge != null && ctx.UltimateGauge.IsUltimateActive && !wasBossExecution)
            {
                return;
            }

            StageRankGameplayBinder rankGameplayBinder = UnityEngine.Object.FindFirstObjectByType<StageRankGameplayBinder>();
            if (rankGameplayBinder == null)
            {
                return;
            }

            rankGameplayBinder.RegisterSkillKill();
        }

        private static void PerformTeleportBehind(PlayerContext ctx, Transform enemy)
        {
            Vector3 desired = enemy.position + enemy.TransformDirection(ctx.Movement.ExecutionConfig.BehindLocalOffset);

            CharacterController cc = ctx.Movement.Controller;
            cc.enabled = false;
            ctx.Movement.transform.position = desired;
            cc.enabled = true;
            Physics.SyncTransforms();

            Vector3 flat = enemy.position - ctx.Movement.transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.0001f)
            {
                ctx.Movement.transform.rotation = Quaternion.LookRotation(flat.normalized);
            }
        }
    }

}
