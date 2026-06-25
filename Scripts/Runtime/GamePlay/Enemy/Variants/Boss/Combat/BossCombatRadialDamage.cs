using UnityEngine;

namespace KuroAka
{
    public static class BossCombatRadialDamage
    {
        public static int ApplyCircle(
            Vector3 center,
            float radius,
            Collider[] overlapBuffer,
            LayerMask targetMask,
            float damage,
            GameObject owner,
            BossPlayerHitReactionKind hitReaction)
        {
            if (overlapBuffer == null || overlapBuffer.Length == 0 || radius <= 0f || damage <= 0f)
            {
                return 0;
            }

            int count = Physics.OverlapSphereNonAlloc(
                center,
                radius,
                overlapBuffer,
                targetMask,
                QueryTriggerInteraction.Ignore);

            int hitCount = 0;
            for (int i = 0; i < count; i++)
            {
                Collider hit = overlapBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                Damageable damageable = hit.GetComponentInParent<Damageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }

                if (damageable.TryApplyDamage(damage, owner))
                {
                    BossPlayerHitReaction.Apply(hit.transform, hitReaction, center);
                    hitCount++;
                }
            }

            return hitCount;
        }

        public static int TickExpandingRing(
            Vector3 center,
            float groundHeight,
            ref float currentRadius,
            float expandSpeed,
            float maxRadius,
            float ringHitTolerance,
            float maxPlayerHeightAboveGround,
            float deltaTime,
            Collider[] overlapBuffer,
            LayerMask targetMask,
            float damage,
            GameObject owner,
            BossPlayerHitReactionKind hitReaction,
            System.Collections.Generic.HashSet<int> hitInstanceIds)
        {
            if (deltaTime <= 0f || expandSpeed <= 0f || maxRadius <= 0f || damage <= 0f)
            {
                return 0;
            }

            float previousRadius = currentRadius;
            currentRadius = Mathf.Min(maxRadius, currentRadius + expandSpeed * deltaTime);
            if (currentRadius <= previousRadius)
            {
                return 0;
            }

            int count = Physics.OverlapSphereNonAlloc(
                center,
                currentRadius + ringHitTolerance,
                overlapBuffer,
                targetMask,
                QueryTriggerInteraction.Ignore);

            int hitCount = 0;
            float innerRadius = Mathf.Max(0f, previousRadius - ringHitTolerance);
            float outerRadius = currentRadius + ringHitTolerance;
            for (int i = 0; i < count; i++)
            {
                Collider hit = overlapBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                Transform targetTransform = hit.transform;
                int instanceId = targetTransform.root.GetInstanceID();
                if (hitInstanceIds != null && hitInstanceIds.Contains(instanceId))
                {
                    continue;
                }

                Vector3 targetPosition = targetTransform.position;
                if (targetPosition.y > groundHeight + maxPlayerHeightAboveGround)
                {
                    continue;
                }

                Vector3 flatOffset = targetPosition - center;
                flatOffset.y = 0f;
                float distance = flatOffset.magnitude;
                if (distance < innerRadius || distance > outerRadius)
                {
                    continue;
                }

                Damageable damageable = hit.GetComponentInParent<Damageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }

                if (damageable.TryApplyDamage(damage, owner))
                {
                    BossPlayerHitReaction.Apply(targetTransform, hitReaction, center);
                    hitInstanceIds?.Add(instanceId);
                    hitCount++;
                }
            }

            return hitCount;
        }
    }
}
