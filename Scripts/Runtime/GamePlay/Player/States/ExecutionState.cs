using System;
using UnityEngine;

// 처형 스킬: 에임 반경 내 적이 있으면 뒤로 순간이동 후 피해, 없으면 카메라 방향 3D 대시.
namespace KuroAka
{
    [Serializable]
    public class ExecutionConfig
    {
        public float Cooldown;
        public float DetectRadius;
        public float Damage;
        public Vector3 BehindLocalOffset;
        public float MaxAimDistance;
        public float DashDistance;
        public float DashSpeedMultiplier;
        public LayerMask EnemyMask;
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

        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Execution");
            m_phase = Phase.None;
            ctx.ExecutionConsumesMovement = false;

            if (!ctx.Movement.TryBeginExecutionCooldown())
            {
                ctx.TransitionBroker.RequestCombat(CombatStateId.None);
                return;
            }

            ctx.DidSuccessfulAttackThisFrame = true;
            Camera cam = ctx.AimCamera;
            Ray aimRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            if (TryResolveTarget(ctx, aimRay, out Damageable target))
            {
                PerformTeleportBehind(ctx, target.transform);
                bool killed = target.TryApplyDamage(ctx.Movement.ExecutionConfig.Damage, ctx.Movement.gameObject);
                if (killed)
                {
                    ctx.Movement.ResetExecutionCooldown();
                }

                ctx.TransitionBroker.RequestCombat(CombatStateId.None);
                return;
            }

            m_dashDirection = cam.transform.forward.normalized;
            if (m_dashDirection.sqrMagnitude < 0.0001f)
            {
                m_dashDirection = ctx.Movement.transform.forward;
            }

            m_dashTravelled = 0f;
            m_phase = Phase.Dash;
            ctx.ExecutionConsumesMovement = true;
        }

        public void OnUpdate(PlayerContext ctx)
        {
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
            KuLogger.Log("[Player] Exit Execution");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }

        private static bool TryResolveTarget(PlayerContext ctx, Ray ray, out Damageable target)
        {
            target = null;
            LayerMask enemyMask = ctx.Movement.ExecutionConfig.EnemyMask;
            float maxDist = ctx.Movement.ExecutionConfig.MaxAimDistance;
            float radius = ctx.Movement.ExecutionConfig.DetectRadius;

            if (Physics.Raycast(ray, out RaycastHit rayHit, maxDist, enemyMask, QueryTriggerInteraction.Ignore))
            {
                Damageable fromRay = rayHit.collider.GetComponentInParent<Damageable>();
                if (fromRay != null && fromRay.IsAlive)
                {
                    target = fromRay;
                    return true;
                }
            }

            Vector3 probePoint = ray.origin + ray.direction * maxDist;
            if (Physics.Raycast(ray, out RaycastHit blockHit, maxDist, ~0, QueryTriggerInteraction.Ignore))
            {
                probePoint = blockHit.point;
            }

            Collider[] overlaps = Physics.OverlapSphere(probePoint, radius, enemyMask, QueryTriggerInteraction.Ignore);
            float bestDistSq = float.PositiveInfinity;
            Damageable best = null;

            for (int i = 0; i < overlaps.Length; i++)
            {
                Damageable d = overlaps[i].GetComponentInParent<Damageable>();
                if (d == null || !d.IsAlive)
                {
                    continue;
                }

                float distSq = DistancePointToRaySq(ray.origin, ray.direction, d.transform.position);
                if (distSq >= bestDistSq)
                {
                    continue;
                }

                bestDistSq = distSq;
                best = d;
            }

            target = best;
            return best != null;
        }

        private static float DistancePointToRaySq(Vector3 rayOrigin, Vector3 rayDir, Vector3 point)
        {
            Vector3 dir = rayDir.normalized;
            Vector3 toPoint = point - rayOrigin;
            float t = Vector3.Dot(toPoint, dir);
            if (t < 0f)
            {
                t = 0f;
            }

            Vector3 closest = rayOrigin + dir * t;
            return (point - closest).sqrMagnitude;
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