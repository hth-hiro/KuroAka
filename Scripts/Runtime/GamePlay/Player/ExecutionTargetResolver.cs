using UnityEngine;

namespace KuroAka
{
    public enum ExecutionLockMode
    {
        Execution,
        UI,
    }

    public static class ExecutionTargetResolver
    {
        private const int k_candidateMax = 128;
        private static readonly Collider[] s_candidateBuffer = new Collider[k_candidateMax];

        public static bool TryGetBestTarget(
            Ray worldRay,
            ExecutionConfig config,
            ExecutionLockMode lockMode,
            out Damageable target,
            out Collider hitCollider)
        {
            target = null;
            hitCollider = null;

            if (config == null)
            {
                return false;
            }

            float maxAimDistance = Mathf.Max(0.01f, config.MaxAimDistance);
            float lockRadius = GetLockRadius(config, lockMode);
            float lockRadiusSq = lockRadius * lockRadius;
            float maxAimDistanceSq = maxAimDistance * maxAimDistance;
            LayerMask enemyMask = config.EnemyMask;

            if (Physics.Raycast(worldRay, out RaycastHit rayHit, maxAimDistance, enemyMask, QueryTriggerInteraction.Collide))
            {
                Damageable fromRay = rayHit.collider.GetComponentInParent<Damageable>();
                if (fromRay != null
                    && fromRay.IsAlive
                    && !IsBossFinaleUntargetable(fromRay)
                    && HasLineOfSight(worldRay.origin, GetAnchorPoint(fromRay.transform, config.AimLockAnchorOffset), fromRay.transform, config))
                {
                    target = fromRay;
                    hitCollider = rayHit.collider;
                    return true;
                }
            }

            int hitCount = Physics.OverlapSphereNonAlloc(
                worldRay.origin,
                maxAimDistance,
                s_candidateBuffer,
                enemyMask,
                QueryTriggerInteraction.Collide);

            float bestRayDistanceSq = float.PositiveInfinity;
            float bestRangeDistanceSq = float.PositiveInfinity;
            Damageable bestDamageable = null;
            Collider bestCollider = null;

            for (int i = 0; i < hitCount; i++)
            {
                Collider candidateCollider = s_candidateBuffer[i];
                if (candidateCollider == null)
                {
                    continue;
                }

                Damageable candidateDamageable = candidateCollider.GetComponentInParent<Damageable>();
                if (candidateDamageable == null || !candidateDamageable.IsAlive)
                {
                    continue;
                }

                if (IsBossFinaleUntargetable(candidateDamageable))
                {
                    continue;
                }

                Vector3 anchor = GetAnchorPoint(candidateDamageable.transform, config.AimLockAnchorOffset);
                float rangeDistanceSq = (anchor - worldRay.origin).sqrMagnitude;
                if (rangeDistanceSq > maxAimDistanceSq)
                {
                    continue;
                }

                float rayDistanceSq = DistancePointToRaySq(worldRay.origin, worldRay.direction, anchor);
                if (rayDistanceSq > lockRadiusSq)
                {
                    continue;
                }

                if (!HasLineOfSight(worldRay.origin, anchor, candidateDamageable.transform, config))
                {
                    continue;
                }

                if (rayDistanceSq > bestRayDistanceSq)
                {
                    continue;
                }

                if (Mathf.Abs(rayDistanceSq - bestRayDistanceSq) <= 0.0001f
                    && rangeDistanceSq >= bestRangeDistanceSq)
                {
                    continue;
                }

                bestRayDistanceSq = rayDistanceSq;
                bestRangeDistanceSq = rangeDistanceSq;
                bestDamageable = candidateDamageable;
                bestCollider = candidateCollider;
            }

            target = bestDamageable;
            hitCollider = bestCollider;
            return bestDamageable != null;
        }

        private static bool IsBossFinaleUntargetable(Damageable damageable)
        {
            EnemyController enemyController = damageable.GetComponentInParent<EnemyController>();
            if (enemyController == null)
            {
                return false;
            }

            return enemyController.IsBossFinaleUntargetable();
        }

        private static float GetLockRadius(ExecutionConfig config, ExecutionLockMode lockMode)
        {
            float fallback = Mathf.Max(0.01f, config.DetectRadius);
            if (lockMode == ExecutionLockMode.UI)
            {
                return Mathf.Max(fallback, config.AimLockRadiusUi);
            }

            return Mathf.Max(fallback, config.AimLockRadius);
        }

        private static Vector3 GetAnchorPoint(Transform target, Vector3 localOffset)
        {
            return target.position + target.TransformVector(localOffset);
        }

        private static bool HasLineOfSight(Vector3 origin, Vector3 targetPoint, Transform targetRoot, ExecutionConfig config)
        {
            if (!config.RequireLineOfSight)
            {
                return true;
            }

            Vector3 toTarget = targetPoint - origin;
            float distance = toTarget.magnitude;
            if (distance <= 0.001f)
            {
                return true;
            }

            if (!Physics.Raycast(
                    origin,
                    toTarget / distance,
                    out RaycastHit hit,
                    distance,
                    config.ObstacleMask,
                    QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            return hit.transform == targetRoot || hit.transform.IsChildOf(targetRoot);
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
    }
}
