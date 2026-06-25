using UnityEngine;

namespace KuroAka
{
    public static class BossPlayerHitReaction
    {
        private const float k_staggerWeakSeconds = 0.15f;
        private const float k_staggerStrongSeconds = 0.3f;
        private const float k_knockdownSeconds = 1f;
        private const float k_airborneSeconds = 1f;
        private const float k_knockbackStrength = 6f;
        private const float k_airborneUpImpulse = 4f;

        public static void Apply(Transform target, BossPlayerHitReactionKind reactionKind, Vector3 sourcePosition)
        {
            if (target == null || reactionKind == BossPlayerHitReactionKind.None)
            {
                return;
            }

            PlayerController playerController = target.GetComponentInParent<PlayerController>();
            if (playerController == null)
            {
                return;
            }

            float duration = GetDuration(reactionKind);
            playerController.RequestBossHitReact(duration);
            KuLogger.Log($"[Player] Boss CC {GetReactionLabel(reactionKind)} | {duration:F2}s");

            FPSPlayerMovement movement = target.GetComponentInParent<FPSPlayerMovement>();
            if (movement == null)
            {
                return;
            }

            Vector3 away = target.position - sourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude <= 0.0001f)
            {
                away = -target.forward;
            }

            away.Normalize();
            if (reactionKind == BossPlayerHitReactionKind.Airborne)
            {
                Vector3 impulse = away * k_knockbackStrength + Vector3.up * k_airborneUpImpulse;
                movement.AddImpulse(impulse);
                return;
            }

            if (reactionKind == BossPlayerHitReactionKind.Knockdown)
            {
                movement.AddImpulse(away * k_knockbackStrength);
            }
        }

        private static float GetDuration(BossPlayerHitReactionKind reactionKind)
        {
            switch (reactionKind)
            {
                case BossPlayerHitReactionKind.StaggerWeak:
                    return k_staggerWeakSeconds;
                case BossPlayerHitReactionKind.StaggerStrong:
                    return k_staggerStrongSeconds;
                case BossPlayerHitReactionKind.Knockdown:
                    return k_knockdownSeconds;
                case BossPlayerHitReactionKind.Airborne:
                    return k_airborneSeconds;
                default:
                    return 0f;
            }
        }

        private static string GetReactionLabel(BossPlayerHitReactionKind reactionKind)
        {
            switch (reactionKind)
            {
                case BossPlayerHitReactionKind.StaggerWeak:
                    return "StaggerWeak";
                case BossPlayerHitReactionKind.StaggerStrong:
                    return "StaggerStrong";
                case BossPlayerHitReactionKind.Knockdown:
                    return "Knockdown";
                case BossPlayerHitReactionKind.Airborne:
                    return "Airborne";
                default:
                    return reactionKind.ToString();
            }
        }
    }
}
