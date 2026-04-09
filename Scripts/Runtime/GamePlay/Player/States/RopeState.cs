using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class RopeConfig
    {
        public float Cooldown;
        public float MinDistance;
        public float MaxDistance;
        public float FireSpeedMultiplier;
        public float MoveSpeedMultiplier;
        public float AimAssistRadius;
        public float AimPointSearchDepth;
        public float PlatformForwardDotMin;
        public float PlatformInset;
        public float PlatformLandingOffset;
        public float FloorLandingOffset;
        public float WallStandOffMargin;
        public float ArrivalEpsilon;
        public float CancelDistanceThreshold;
        public float CancelCarryFactor;
        public LayerMask GrapplePlatformMask;
        public LayerMask GrappleWallMask;
        public LayerMask GrappleFloorMask;
        public LayerMask GrappleCeilingMask;
        public Transform HandAnchor;
        public Transform VisualCylinder;
        public float CylinderThickness;
        public string PunchTrigger;
        public string PunchStateName;
        public float PunchHoldNormalizedTime;
    }

    public class RopeState : IState<PlayerContext>
    {
        private enum RopePhase
        {
            AcquireTarget,
            FireVisual,
            TravelToTarget,
            CeilingDrop,
            Finish,
        }

        private enum RopeTargetType
        {
            Platform,
            Wall,
            Floor,
            Ceiling,
        }

        private static float s_nextReadyTime;

        private RopePhase m_phase;
        private RopeTargetType m_targetType;
        private Vector3 m_visualAnchor;
        private Vector3 m_moveTarget;
        private Vector3 m_travelDirection;
        private float m_fireTravelDistance;
        private float m_totalFireDistance;
        private float m_totalTravelDistance;
        private bool m_shouldRefundCooldown;
        private bool m_hasValidTarget;
        private float m_stuckTime;
        private bool m_punchHoldApplied;

        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Rope");
            RopeConfig ropeConfig = ctx.Movement.RopeConfig;
            m_phase = RopePhase.AcquireTarget;
            m_shouldRefundCooldown = false;
            m_hasValidTarget = false;
            m_stuckTime = 0f;
            m_punchHoldApplied = false;
            ctx.RopeConsumesMovement = false;

            if (Time.time < s_nextReadyTime)
            {
                ctx.TransitionBroker.RequestTraversalExit();
                return;
            }

            s_nextReadyTime = Time.time + ropeConfig.Cooldown;

            Vector3 start = ctx.Movement.transform.position;
            if (!TryAcquireTarget(ctx, out m_targetType, out m_visualAnchor, out m_moveTarget))
            {
                // No attach target: still play a short rope fire visual, then cancel/refund cooldown.
                m_shouldRefundCooldown = true;
                m_targetType = RopeTargetType.Wall;
                Camera cam = ctx.AimCamera;
                Vector3 aimDir = cam.transform.forward;
                m_visualAnchor = GetHandPosition(ctx) + aimDir.normalized * ropeConfig.MaxDistance;
                m_moveTarget = start;
                m_totalTravelDistance = 0f;
                m_hasValidTarget = false;
            }
            else
            {
                m_hasValidTarget = true;
                m_travelDirection = (m_moveTarget - start).normalized;
                m_totalTravelDistance = Vector3.Distance(start, m_moveTarget);
            }

            m_totalFireDistance = Vector3.Distance(GetHandPosition(ctx), m_visualAnchor);
            m_fireTravelDistance = 0f;

            if (m_hasValidTarget
                && (m_totalTravelDistance < ropeConfig.MinDistance || m_totalTravelDistance > ropeConfig.MaxDistance))
            {
                m_shouldRefundCooldown = true;
                m_hasValidTarget = false;
            }

            ctx.Animator.SetTrigger(Animator.StringToHash(ropeConfig.PunchTrigger));

            SetRopeVisualActive(ctx, true);
            UpdateRopeVisual(ctx, GetHandPosition(ctx), GetHandPosition(ctx));
            m_phase = RopePhase.FireVisual;
        }

        public void OnUpdate(PlayerContext ctx)
        {
            TryApplyPunchHold(ctx);

            switch (m_phase)
            {
                case RopePhase.AcquireTarget:
                    m_phase = RopePhase.Finish;
                    break;
                case RopePhase.FireVisual:
                    UpdateFireVisual(ctx);
                    break;
                case RopePhase.TravelToTarget:
                    UpdateTravel(ctx);
                    break;
                case RopePhase.CeilingDrop:
                    UpdateCeilingDrop(ctx);
                    break;
                case RopePhase.Finish:
                    Finish(ctx);
                    break;
            }
        }

        public void OnExit(PlayerContext ctx)
        {
            // Resume the paused punch clip and let it finish naturally.
            ctx.Animator.speed = 1f;

            SetRopeVisualActive(ctx, false);
            ctx.RopeConsumesMovement = false;
            KuLogger.Log("[Player] Exit Rope");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return true;
        }

        private void UpdateFireVisual(PlayerContext ctx)
        {
            RopeConfig ropeConfig = ctx.Movement.RopeConfig;
            Vector3 hand = GetHandPosition(ctx);
            float speed = Mathf.Max(0.001f, ctx.Movement.MoveSpeed * ropeConfig.FireSpeedMultiplier);
            m_fireTravelDistance = Mathf.Min(m_totalFireDistance, m_fireTravelDistance + speed * Time.deltaTime);
            float t = (m_totalFireDistance <= 0.0001f) ? 1f : (m_fireTravelDistance / m_totalFireDistance);
            Vector3 tip = Vector3.Lerp(hand, m_visualAnchor, t);
            UpdateRopeVisual(ctx, hand, tip);

            if (t >= 1f)
            {
                if (!m_hasValidTarget)
                {
                    m_phase = RopePhase.Finish;
                    return;
                }

                ctx.RopeConsumesMovement = true;
                m_phase = RopePhase.TravelToTarget;
            }
        }

        private void UpdateTravel(PlayerContext ctx)
        {
            RopeConfig ropeConfig = ctx.Movement.RopeConfig;
            Vector3 current = ctx.Movement.transform.position;
            float remaining = Vector3.Distance(current, m_moveTarget);
            bool cancelInput = ctx.JumpPressed || ctx.RangedAttackPressed || ctx.MeleeAttackPressed;

            if (cancelInput && remaining >= ropeConfig.CancelDistanceThreshold)
            {
                // Remaining distance >= threshold: cancel rope, keep momentum, then fall with gravity.
                ctx.Movement.AddCarryVelocity(m_travelDirection * (ctx.Movement.MoveSpeed * ropeConfig.CancelCarryFactor));
                m_phase = RopePhase.Finish;
                return;
            }

            float speed = Mathf.Max(0.001f, ctx.Movement.MoveSpeed * ropeConfig.MoveSpeedMultiplier);
            Vector3 next = Vector3.MoveTowards(current, m_moveTarget, speed * Time.deltaTime);
            Vector3 before = ctx.Movement.transform.position;
            ctx.Movement.MoveCharacter(next - current);
            float movedDistance = Vector3.Distance(before, ctx.Movement.transform.position);

            UpdateRopeVisual(ctx, GetHandPosition(ctx), m_visualAnchor);
            CharacterController cc = ctx.Movement.Controller;
            float arrivalThreshold = Mathf.Max(
                ropeConfig.ArrivalEpsilon,
                cc.radius * 0.35f + cc.skinWidth
            );

            float remainingAfterMove = Vector3.Distance(ctx.Movement.transform.position, m_moveTarget);
            if (remainingAfterMove > arrivalThreshold)
            {
                // If we are very close but cannot move any further due to collisions, finish gracefully.
                if (remainingAfterMove <= arrivalThreshold * 1.8f && movedDistance <= 0.0015f)
                {
                    m_stuckTime += Time.deltaTime;
                    if (m_stuckTime < 0.12f)
                    {
                        return;
                    }
                }
                else
                {
                    m_stuckTime = 0f;
                    return;
                }
            }

            if (m_targetType == RopeTargetType.Ceiling)
            {
                ctx.RopeConsumesMovement = false;
                m_phase = RopePhase.CeilingDrop;
                return;
            }

            m_phase = RopePhase.Finish;
        }

        private void UpdateCeilingDrop(PlayerContext ctx)
        {
            // Let default movement(gravity) take over until grounded.
            if (ctx.Movement.IsGrounded)
            {
                m_phase = RopePhase.Finish;
            }
        }

        private void Finish(PlayerContext ctx)
        {
            if (m_shouldRefundCooldown)
            {
                s_nextReadyTime = Time.time;
            }

            ctx.TransitionBroker.RequestTraversalExit();
        }

        private bool TryAcquireTarget(
            PlayerContext ctx,
            out RopeTargetType targetType,
            out Vector3 visualAnchor,
            out Vector3 moveTarget)
        {
            targetType = RopeTargetType.Wall;
            visualAnchor = Vector3.zero;
            moveTarget = Vector3.zero;

            Camera cam = ctx.AimCamera;
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RopeConfig ropeConfig = ctx.Movement.RopeConfig;
            LayerMask allGrappleMask =
                ropeConfig.GrapplePlatformMask
                | ropeConfig.GrappleWallMask
                | ropeConfig.GrappleFloorMask
                | ropeConfig.GrappleCeilingMask;

            Vector3 aimPoint = ray.origin + ray.direction * Mathf.Min(ropeConfig.MaxDistance, ropeConfig.AimPointSearchDepth);
            if (Physics.Raycast(ray, out RaycastHit aimHit, Mathf.Min(ropeConfig.MaxDistance, ropeConfig.AimPointSearchDepth), allGrappleMask, QueryTriggerInteraction.Ignore))
            {
                aimPoint = aimHit.point;
            }

            if (TryFindPlatformCandidate(ctx, aimPoint, ray.direction, out Collider platformCol, out Vector3 platformPoint))
            {
                targetType = RopeTargetType.Platform;
                visualAnchor = platformPoint;
                Vector3 outward = platformCol.transform.forward.normalized;
                moveTarget =
                    platformPoint
                    + Vector3.up * ropeConfig.PlatformLandingOffset
                    - outward * ropeConfig.PlatformInset;
                return true;
            }

            if (!Physics.Raycast(ray, out RaycastHit hit, ropeConfig.MaxDistance, allGrappleMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            int layer = hit.collider.gameObject.layer;
            CharacterController cc = ctx.Movement.Controller;
            float standOff = cc.radius + cc.skinWidth + ropeConfig.WallStandOffMargin;

            if (LayerContains(ropeConfig.GrappleWallMask, layer))
            {
                targetType = RopeTargetType.Wall;
                visualAnchor = hit.point;
                moveTarget = hit.point + hit.normal * standOff;
                return true;
            }

            if (LayerContains(ropeConfig.GrappleFloorMask, layer))
            {
                targetType = RopeTargetType.Floor;
                visualAnchor = hit.point;
                moveTarget = hit.point + Vector3.up * ropeConfig.FloorLandingOffset;
                return true;
            }

            if (LayerContains(ropeConfig.GrappleCeilingMask, layer))
            {
                targetType = RopeTargetType.Ceiling;
                visualAnchor = hit.point;
                moveTarget = hit.point + hit.normal * standOff;
                return true;
            }

            return false;
        }

        private bool TryFindPlatformCandidate(
            PlayerContext ctx,
            Vector3 aimPoint,
            Vector3 aimVector,
            out Collider bestCollider,
            out Vector3 bestPoint)
        {
            bestCollider = null;
            bestPoint = Vector3.zero;

            Collider[] overlaps = Physics.OverlapSphere(
                aimPoint,
                ctx.Movement.RopeConfig.AimAssistRadius,
                ctx.Movement.RopeConfig.GrapplePlatformMask,
                QueryTriggerInteraction.Ignore
            );

            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider col = overlaps[i];
                float dot = Vector3.Dot(col.transform.forward.normalized, aimVector.normalized);
                // platform.forward is defined as outward, so valid aim should point opposite direction.
                if (dot >= ctx.Movement.RopeConfig.PlatformForwardDotMin)
                {
                    continue;
                }

                Vector3 point = col.ClosestPoint(aimPoint);
                float d = Vector3.Distance(point, aimPoint);
                if (d >= bestDistance)
                {
                    continue;
                }

                bestDistance = d;
                bestCollider = col;
                bestPoint = point;
            }

            return bestCollider != null;
        }

        private Vector3 GetHandPosition(PlayerContext ctx)
        {
            if (ctx.Movement.RopeConfig.HandAnchor != null)
            {
                return ctx.Movement.RopeConfig.HandAnchor.position;
            }

            return ctx.Movement.transform.position + Vector3.up * 1.2f + ctx.Movement.transform.forward * 0.25f;
        }

        private void SetRopeVisualActive(PlayerContext ctx, bool active)
        {
            Transform rope = ctx.Movement.RopeConfig.VisualCylinder;
            if (rope != null)
            {
                rope.gameObject.SetActive(active);
            }
        }

        private void UpdateRopeVisual(PlayerContext ctx, Vector3 start, Vector3 end)
        {
            Transform rope = ctx.Movement.RopeConfig.VisualCylinder;
            if (rope == null)
            {
                return;
            }

            Vector3 dir = end - start;
            float dist = dir.magnitude;
            if (dist <= 0.0001f)
            {
                return;
            }

            rope.position = start + dir * 0.5f;
            rope.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            float t = Mathf.Max(0.001f, ctx.Movement.RopeConfig.CylinderThickness);
            rope.localScale = new Vector3(t, dist * 0.5f, t);
        }

        private void TryApplyPunchHold(PlayerContext ctx)
        {
            if (m_punchHoldApplied)
            {
                return;
            }

            Animator animator = ctx.Animator;
            if (animator.IsInTransition(0))
            {
                return;
            }

            string stateName = ctx.Movement.RopeConfig.PunchStateName;
            if (string.IsNullOrWhiteSpace(stateName))
            {
                return;
            }

            AnimatorStateInfo st = animator.GetCurrentAnimatorStateInfo(0);
            if (!st.IsName(stateName) && !st.IsName("Base Layer." + stateName))
            {
                return;
            }

            float holdAt = Mathf.Clamp01(ctx.Movement.RopeConfig.PunchHoldNormalizedTime);
            if (st.normalizedTime < holdAt)
            {
                return;
            }

            animator.speed = 0f;
            m_punchHoldApplied = true;
        }

        private static bool LayerContains(LayerMask mask, int layer)
        {
            return (mask.value & (1 << layer)) != 0;
        }
    }

}
