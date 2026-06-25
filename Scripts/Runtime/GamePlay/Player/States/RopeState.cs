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
        public float PlatformAssistMinDistance = 2.5f;
        public float PlatformForwardDotMin;
        public float PlatformInset;
        public float PlatformLandingOffset;
        public float PlatformApproachHeightOffset = 0.4f;
        public float FloorLandingOffset;
        public float WallStandOffMargin;
        public float ArrivalEpsilon;
        public float SpaceReleaseCarryFactor;
        public float TravelColliderScale = 0.75f;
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
        public bool DebugPlatformSearch;
    }

    public class RopeState : IState<PlayerContext>
    {
        private enum RopePhase
        {
            AcquireTarget,
            FireVisual,
            TravelToTarget,
            ArcToLanding,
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
        private Vector3 m_landingTarget;
        private Vector3 m_travelDirection;
        private Vector3 m_arcControl;
        private float m_arcProgress;
        private float m_arcLength;
        private bool m_usesAssistedPlatformLanding;
        private float m_fireTravelDistance;
        private float m_totalFireDistance;
        private float m_totalTravelDistance;
        private bool m_shouldStartCooldown;
        private bool m_hasAppliedCooldown;
        private bool m_hasValidTarget;
        private float m_stuckTime;
        private bool m_punchHoldApplied;
        private readonly RaycastHit[] m_platformCastHits = new RaycastHit[24];

        public void OnEnter(PlayerContext ctx)
        {
            KuLogger.Log("[Player] Enter Rope");
            RopeConfig ropeConfig = ctx.Movement.RopeConfig;
            m_phase = RopePhase.AcquireTarget;
            m_shouldStartCooldown = false;
            m_hasAppliedCooldown = false;
            m_hasValidTarget = false;
            m_stuckTime = 0f;
            m_punchHoldApplied = false;
            m_usesAssistedPlatformLanding = false;
            m_arcProgress = 0f;
            m_arcLength = 0f;
            ctx.RopeConsumesMovement = false;
            ctx.RopeLocksLocomotionTransitions = false;
            ctx.Movement.EndRopeCast();

            if (Time.time < s_nextReadyTime)
            {
                ctx.TransitionBroker.RequestTraversalExit();
                return;
            }

            ctx.Movement.BeginRopeCast();
            Vector3 start = ctx.Movement.transform.position;
            if (!TryAcquireTarget(ctx, out m_targetType, out m_visualAnchor, out m_moveTarget))
            {
                // No attach target: still play a short rope fire visual, then end without starting cooldown.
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
                m_hasValidTarget = false;
            }

            ctx.Animator.SetTrigger(Animator.StringToHash(ropeConfig.PunchTrigger));

            SetRopeVisualActive(ctx, true);
            UpdateRopeVisual(ctx, GetHandPosition(ctx), GetHandPosition(ctx));
            if (m_hasValidTarget)
            {
                BossPlayerMobilitySignals.NotifyGroundMobility();
            }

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
                case RopePhase.ArcToLanding:
                    UpdateArcToLanding(ctx);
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
            ctx.RopeLocksLocomotionTransitions = false;
            ctx.Movement.EndRopeTravelCollider();
            ctx.Movement.EndRopeCast();
            KuLogger.Log("[Player] Exit Rope");
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return nextStateId == (int)TraversalStateId.None;
        }

        public static float GetRemainingCooldown()
        {
            return Mathf.Max(0f, s_nextReadyTime - Time.time);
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

                m_shouldStartCooldown = true;
                ctx.RopeConsumesMovement = true;
                ctx.Movement.BeginRopeTravelCollider();
                m_phase = RopePhase.TravelToTarget;
            }
        }

        private void UpdateTravel(PlayerContext ctx)
        {
            RopeConfig ropeConfig = ctx.Movement.RopeConfig;

            if (TryHandleJumpRelease(ctx, m_travelDirection))
            {
                return;
            }

            Vector3 current = ctx.Movement.transform.position;
            float speed = Mathf.Max(0.001f, ctx.Movement.MoveSpeed * ropeConfig.MoveSpeedMultiplier);
            Vector3 next = Vector3.MoveTowards(current, m_moveTarget, speed * Time.deltaTime);
            float remainingBeforeMove = Vector3.Distance(current, m_moveTarget);
            float intendedMoveDistance = Vector3.Distance(next, current);
            Vector3 before = ctx.Movement.transform.position;
            CollisionFlags moveFlags = ctx.Movement.MoveCharacter(next - current);
            float movedDistance = Vector3.Distance(before, ctx.Movement.transform.position);
            bool movingUpward = (next.y - current.y) > 0.0001f || m_travelDirection.y > 0.05f;

            UpdateRopeVisual(ctx, GetHandPosition(ctx), m_visualAnchor);

            if (TryHandleCeilingBlock(ctx, moveFlags, movingUpward))
            {
                return;
            }

            float arrivalThreshold = GetArrivalThreshold(ctx, ropeConfig);
            float remainingAfterMove = Vector3.Distance(ctx.Movement.transform.position, m_moveTarget);
            if (remainingAfterMove > arrivalThreshold)
            {
                if (!TryAdvancePastStuck(
                        remainingBeforeMove,
                        remainingAfterMove,
                        intendedMoveDistance,
                        movedDistance,
                        moveFlags))
                {
                    return;
                }
            }

            if (m_usesAssistedPlatformLanding && m_targetType == RopeTargetType.Platform)
            {
                BeginArcToLanding(ctx);
                return;
            }

            if (m_targetType == RopeTargetType.Ceiling)
            {
                ctx.RopeConsumesMovement = false;
                ctx.RopeLocksLocomotionTransitions = false;
            }

            m_phase = RopePhase.Finish;
        }

        private void UpdateArcToLanding(PlayerContext ctx)
        {
            RopeConfig ropeConfig = ctx.Movement.RopeConfig;
            Vector3 arcStart = m_moveTarget;
            Vector3 arcTangent = EvaluateQuadraticBezierTangent(arcStart, m_arcControl, m_landingTarget, m_arcProgress);
            if (arcTangent.sqrMagnitude > 0.0001f)
            {
                arcTangent.Normalize();
            }
            else
            {
                arcTangent = (m_landingTarget - arcStart).normalized;
            }

            if (TryHandleJumpRelease(ctx, arcTangent))
            {
                return;
            }

            float speed = Mathf.Max(0.001f, ctx.Movement.MoveSpeed * ropeConfig.MoveSpeedMultiplier);
            float progressStep = (m_arcLength <= 0.0001f) ? 1f : ((speed * Time.deltaTime) / m_arcLength);
            float nextProgress = Mathf.Min(1f, m_arcProgress + progressStep);
            Vector3 current = ctx.Movement.transform.position;
            Vector3 desired = EvaluateQuadraticBezier(arcStart, m_arcControl, m_landingTarget, nextProgress);
            Vector3 before = current;
            CollisionFlags moveFlags = ctx.Movement.MoveCharacter(desired - current);
            float movedDistance = Vector3.Distance(before, ctx.Movement.transform.position);
            bool movingUpward = (desired.y - current.y) > 0.0001f || arcTangent.y > 0.05f;

            UpdateRopeVisual(ctx, GetHandPosition(ctx), m_visualAnchor);
            m_arcProgress = nextProgress;

            if (TryHandleCeilingBlock(ctx, moveFlags, movingUpward))
            {
                return;
            }

            float arrivalThreshold = GetArrivalThreshold(ctx, ropeConfig);
            float remainingToLanding = Vector3.Distance(ctx.Movement.transform.position, m_landingTarget);
            if (m_arcProgress < 1f && remainingToLanding > arrivalThreshold)
            {
                float intendedMoveDistance = Vector3.Distance(desired, current);
                float remainingBeforeMove = Vector3.Distance(current, m_landingTarget);
                float remainingAfterMove = remainingToLanding;
                if (!TryAdvancePastStuck(
                        remainingBeforeMove,
                        remainingAfterMove,
                        intendedMoveDistance,
                        movedDistance,
                        moveFlags))
                {
                    return;
                }
            }

            m_phase = RopePhase.Finish;
        }

        private void BeginArcToLanding(PlayerContext ctx)
        {
            RopeConfig ropeConfig = ctx.Movement.RopeConfig;
            Vector3 arcStart = m_moveTarget;
            float arcPeakHeight = Mathf.Max(0.01f, ropeConfig.PlatformApproachHeightOffset);
            m_arcControl = (arcStart + m_landingTarget) * 0.5f + Vector3.up * arcPeakHeight;
            m_arcLength = EstimateQuadraticBezierLength(arcStart, m_arcControl, m_landingTarget);
            m_arcProgress = 0f;
            m_stuckTime = 0f;
            m_phase = RopePhase.ArcToLanding;
        }

        private bool TryHandleJumpRelease(PlayerContext ctx, Vector3 releaseDirection)
        {
            if (!ctx.JumpPressed)
            {
                return false;
            }

            RopeConfig ropeConfig = ctx.Movement.RopeConfig;
            ctx.RopeJumpLockedUntilGrounded = true;
            Vector3 planarRelease = releaseDirection;
            if (planarRelease.sqrMagnitude > 0.0001f)
            {
                planarRelease.Normalize();
            }
            else
            {
                planarRelease = m_travelDirection;
            }

            ctx.Movement.AddCarryVelocity(
                planarRelease * (ctx.Movement.MoveSpeed * ropeConfig.SpaceReleaseCarryFactor));
            m_phase = RopePhase.Finish;
            return true;
        }

        private bool TryHandleCeilingBlock(PlayerContext ctx, CollisionFlags moveFlags, bool movingUpward)
        {
            if ((moveFlags & CollisionFlags.Above) == 0 || !movingUpward)
            {
                return false;
            }

            ctx.RopeConsumesMovement = false;
            ctx.RopeLocksLocomotionTransitions = false;
            m_phase = RopePhase.Finish;
            return true;
        }

        private static float GetArrivalThreshold(PlayerContext ctx, RopeConfig ropeConfig)
        {
            CharacterController cc = ctx.Movement.Controller;
            return Mathf.Max(
                ropeConfig.ArrivalEpsilon,
                cc.radius * 0.35f + cc.skinWidth
            );
        }

        private bool TryAdvancePastStuck(
            float remainingBeforeMove,
            float remainingAfterMove,
            float intendedMoveDistance,
            float movedDistance,
            CollisionFlags moveFlags)
        {
            bool hasBlockingCollision =
                (moveFlags & CollisionFlags.Sides) != 0 || (moveFlags & CollisionFlags.Above) != 0;
            bool hasEnoughIntendedMove = intendedMoveDistance > 0.005f;
            float progressRatio = hasEnoughIntendedMove ? movedDistance / intendedMoveDistance : 1f;
            bool isBlockedWithoutProgress = hasBlockingCollision && progressRatio <= 0.1f;
            bool madeNoMeaningfulProgress =
                Mathf.Abs(remainingBeforeMove - remainingAfterMove) <= 0.001f;

            if (hasEnoughIntendedMove && (isBlockedWithoutProgress || madeNoMeaningfulProgress))
            {
                m_stuckTime += Time.deltaTime;
                if (m_stuckTime < 0.12f)
                {
                    return false;
                }
            }
            else
            {
                m_stuckTime = 0f;
                return false;
            }

            return true;
        }

        private static Vector3 EvaluateQuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float u = 1f - t;
            return (u * u * p0) + (2f * u * t * p1) + (t * t * p2);
        }

        private static Vector3 EvaluateQuadraticBezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float u = 1f - t;
            return (2f * u * (p1 - p0)) + (2f * t * (p2 - p1));
        }

        private static float EstimateQuadraticBezierLength(Vector3 p0, Vector3 p1, Vector3 p2)
        {
            return Vector3.Distance(p0, p1) + Vector3.Distance(p1, p2);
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
            if (m_shouldStartCooldown && !m_hasAppliedCooldown)
            {
                s_nextReadyTime = Time.time + ctx.Movement.RopeConfig.Cooldown;
                m_hasAppliedCooldown = true;
                // After a successful rope use, require touching ground once before wall-climb can start again.
                ctx.WallClimbLockedUntilGrounded = true;
            }

            ctx.Movement.EndRopeCast();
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
            bool isDebugEnabled = ropeConfig.DebugPlatformSearch;

            float platformSearchDistance = Mathf.Min(ropeConfig.MaxDistance, ropeConfig.AimPointSearchDepth);
            if (TryFindPlatformCandidateAlongRay(
                    ctx,
                    ray,
                    platformSearchDistance,
                    ropeConfig.PlatformAssistMinDistance,
                    allGrappleMask,
                    out Collider platformCol,
                    out Vector3 platformPoint))
            {
                if (isDebugEnabled)
                {
                    KuLogger.Log($"[RopeDebug] AssistApplied:true target:{platformCol.name}");
                }

                targetType = RopeTargetType.Platform;
                visualAnchor = platformPoint;
                Vector3 outward = platformCol.transform.forward.normalized;
                m_usesAssistedPlatformLanding = true;
                m_landingTarget =
                    platformPoint
                    + Vector3.up * ropeConfig.PlatformLandingOffset
                    - outward * ropeConfig.PlatformInset;
                moveTarget =
                    platformPoint
                    + Vector3.up * (ropeConfig.PlatformLandingOffset + ropeConfig.PlatformApproachHeightOffset)
                    + outward * ropeConfig.PlatformInset;
                return true;
            }

            if (!Physics.Raycast(ray, out RaycastHit hit, ropeConfig.MaxDistance, allGrappleMask, QueryTriggerInteraction.Ignore))
            {
                if (isDebugEnabled)
                {
                    KuLogger.Log("[RopeDebug] AssistApplied:false directHit:none");
                }

                return false;
            }

            int layer = hit.collider.gameObject.layer;
            CharacterController cc = ctx.Movement.Controller;
            float standOff = cc.radius + cc.skinWidth + ropeConfig.WallStandOffMargin;

            if (LayerContains(ropeConfig.GrappleWallMask, layer))
            {
                if (isDebugEnabled)
                {
                    KuLogger.Log("[RopeDebug] AssistApplied:false fallback:Wall");
                }

                targetType = RopeTargetType.Wall;
                visualAnchor = hit.point;
                moveTarget = hit.point + hit.normal * standOff;
                return true;
            }

            if (LayerContains(ropeConfig.GrappleFloorMask, layer))
            {
                if (isDebugEnabled)
                {
                    KuLogger.Log("[RopeDebug] AssistApplied:false fallback:Floor");
                }

                targetType = RopeTargetType.Floor;
                visualAnchor = hit.point;
                moveTarget = hit.point + Vector3.up * ropeConfig.FloorLandingOffset;
                return true;
            }

            if (LayerContains(ropeConfig.GrappleCeilingMask, layer))
            {
                if (isDebugEnabled)
                {
                    KuLogger.Log("[RopeDebug] AssistApplied:false fallback:Ceiling");
                }

                targetType = RopeTargetType.Ceiling;
                visualAnchor = hit.point;
                moveTarget = hit.point + hit.normal * standOff;
                return true;
            }

            return false;
        }

        private bool TryFindPlatformCandidateAlongRay(
            PlayerContext ctx,
            Ray ray,
            float searchDistance,
            float minAssistDistance,
            LayerMask allGrappleMask,
            out Collider bestCollider,
            out Vector3 bestPoint)
        {
            bestCollider = null;
            bestPoint = Vector3.zero;
            bool isDebugEnabled = ctx.Movement.RopeConfig.DebugPlatformSearch;

            float bestDistance = float.PositiveInfinity;
            int hitCount = Physics.SphereCastNonAlloc(
                ray,
                Mathf.Max(0.01f, ctx.Movement.RopeConfig.AimAssistRadius),
                m_platformCastHits,
                searchDistance,
                ctx.Movement.RopeConfig.GrapplePlatformMask,
                QueryTriggerInteraction.Ignore
            );

            Vector3 aimVector = ray.direction.normalized;
            int nearRejectCount = 0;
            int duplicateRejectCount = 0;
            int facingRejectCount = 0;
            int losRejectCount = 0;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit candidateHit = m_platformCastHits[i];
                Collider col = candidateHit.collider;
                if (col == null)
                {
                    continue;
                }

                if (candidateHit.distance < minAssistDistance)
                {
                    nearRejectCount++;
                    continue;
                }

                // Deduplicate repeated triangle hits from the same collider.
                bool isDuplicate = false;
                for (int j = 0; j < i; j++)
                {
                    if (m_platformCastHits[j].collider == col)
                    {
                        isDuplicate = true;
                        break;
                    }
                }

                if (isDuplicate)
                {
                    duplicateRejectCount++;
                    continue;
                }

                float dot = Vector3.Dot(col.transform.forward.normalized, aimVector);
                // platform.forward is defined as outward, so valid aim should point opposite direction.
                if (dot >= ctx.Movement.RopeConfig.PlatformForwardDotMin)
                {
                    facingRejectCount++;
                    if (isDebugEnabled)
                    {
                        Debug.DrawLine(ray.origin, candidateHit.point, Color.yellow, 1.2f);
                    }

                    continue;
                }

                Vector3 rayPoint = ray.origin + aimVector * Mathf.Clamp(candidateHit.distance, 0f, searchDistance);
                Vector3 point = col.ClosestPoint(rayPoint);
                float d = candidateHit.distance;
                if (d >= bestDistance)
                {
                    continue;
                }

                if (!HasLineOfSightToPlatformPoint(ctx, point, col, allGrappleMask))
                {
                    losRejectCount++;
                    if (isDebugEnabled)
                    {
                        Debug.DrawLine(GetHandPosition(ctx), point, Color.red, 1.2f);
                    }

                    continue;
                }

                bestDistance = d;
                bestCollider = col;
                bestPoint = point;
                if (isDebugEnabled)
                {
                    Debug.DrawLine(GetHandPosition(ctx), point, Color.green, 1.2f);
                }
            }

            if (isDebugEnabled)
            {
                KuLogger.Log(
                    $"[RopeDebug] Platform search | hits:{hitCount} nearReject:{nearRejectCount} dupReject:{duplicateRejectCount} facingReject:{facingRejectCount} losReject:{losRejectCount} selected:{(bestCollider != null ? bestCollider.name : "none")}"
                );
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

        private bool HasLineOfSightToPlatformPoint(
            PlayerContext ctx,
            Vector3 targetPoint,
            Collider targetCollider,
            LayerMask allGrappleMask)
        {
            Vector3 start = GetHandPosition(ctx);
            Vector3 dir = targetPoint - start;
            float distance = dir.magnitude;
            if (distance <= 0.001f)
            {
                return true;
            }

            // LOS for platform assist should only consider grapple surfaces.
            // Non-grapple world colliders must not invalidate platform candidates.
            if (!Physics.Raycast(
                    start,
                    dir / distance,
                    out RaycastHit blockHit,
                    distance,
                    allGrappleMask,
                    QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            if (blockHit.collider == targetCollider)
            {
                return true;
            }

            // Allow tiny overlap/precision errors near the candidate point.
            float overlapTolerance = Mathf.Max(0.03f, ctx.Movement.RopeConfig.AimAssistRadius * 0.08f);
            if ((distance - blockHit.distance) <= overlapTolerance)
            {
                return true;
            }

            Vector3 targetClosest = targetCollider.ClosestPoint(blockHit.point);
            float blockToTargetDistance = Vector3.Distance(blockHit.point, targetClosest);
            return blockToTargetDistance <= overlapTolerance;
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
