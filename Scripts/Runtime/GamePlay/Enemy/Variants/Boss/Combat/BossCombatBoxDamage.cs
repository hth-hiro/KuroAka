using UnityEngine;

namespace KuroAka
{
    public static class BossCombatBoxDamage
    {
        public static int ApplyBox(
            Vector3 center,
            Vector3 halfExtents,
            Quaternion rotation,
            Collider[] overlapBuffer,
            LayerMask targetMask,
            float damage,
            GameObject owner,
            BossPlayerHitReactionKind hitReaction)
        {
            if (overlapBuffer == null || overlapBuffer.Length == 0 || damage <= 0f)
            {
                return 0;
            }
            Vector3 clampedHalfExtents = new Vector3(
                Mathf.Max(0.05f, halfExtents.x),
                Mathf.Max(0.05f, halfExtents.y),
                Mathf.Max(0.05f, halfExtents.z));
            int count = Physics.OverlapBoxNonAlloc(
                center,
                clampedHalfExtents,
                overlapBuffer,
                rotation,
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
                if (owner != null && hit.transform.IsChildOf(owner.transform))
                {
                    continue;
                }
                Damageable damageable = hit.GetComponentInParent<Damageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }
                if (damageable.TryApplyDamage(damage, owner, hit))
                {
                    if (hitReaction != BossPlayerHitReactionKind.None)
                    {
                        BossPlayerHitReaction.Apply(hit.transform, hitReaction, owner != null ? owner.transform.position : center);
                    }
                    hitCount++;
                }
            }
            return hitCount;
        }

        public static int ApplyForwardBoxFromFeet(
            Vector3 feetPosition,
            Vector3 forward,
            float centerHeight,
            Vector3 halfExtents,
            Collider[] overlapBuffer,
            LayerMask targetMask,
            float damage,
            GameObject owner,
            BossPlayerHitReactionKind hitReaction)
        {
            Vector3 flatForward = forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude <= 0.0001f)
            {
                return 0;
            }
            flatForward.Normalize();
            Vector3 clampedHalfExtents = new Vector3(
                Mathf.Max(0.05f, halfExtents.x),
                Mathf.Max(0.05f, halfExtents.y),
                Mathf.Max(0.05f, halfExtents.z));
            Vector3 center = feetPosition
                + Vector3.up * Mathf.Max(0f, centerHeight)
                + flatForward * clampedHalfExtents.z;
            Quaternion rotation = Quaternion.LookRotation(flatForward, Vector3.up);
            return ApplyBox(center, clampedHalfExtents, rotation, overlapBuffer, targetMask, damage, owner, hitReaction);
        }
    }
}
