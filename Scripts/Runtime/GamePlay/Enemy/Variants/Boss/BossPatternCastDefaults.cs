using UnityEngine;

namespace KuroAka
{
    /// <summary>
    /// ver1.6.2 패턴 시트 '시전 거리 밸런스' 컬럼 기준 기본값.
    /// 새 컴포넌트 Reset() 및 런타임 기본 참조용.
    /// </summary>
    public static class BossPatternCastDefaults
    {
        public static Vector3 ScaleToHalfExtents(Vector3 scale)
        {
            return new Vector3(scale.x * 0.5f, scale.y * 0.5f, scale.z * 0.5f);
        }

        public static readonly Vector3 Melee0002HalfExtents = ScaleToHalfExtents(new Vector3(1f, 1f, 0.8f));
        public const float Melee0002CenterHeight = 1.5f;
        public const float Melee0002ActivationMaxDistance = 2.5f;
        public static readonly Vector3 Projectile1002HalfExtents = ScaleToHalfExtents(new Vector3(0.35f, 1.5f, 0.5f));
        public const float Projectile1002CenterHeight = 1.5f;
        public const float Projectile1002Speed = 15f;
        public const float Projectile1002MaxRange = 20f;
        public const float TripleProjectile1008Speed = 18f;
        public const float TripleProjectile1008MaxRange = 25f;
        public const float TripleProjectile1008SpreadAngleDegrees = 30f;
        public const int TripleProjectile1008Count = 3;
        public const float Combo1007FirstHitDamageMultiplier = 0.8f;
        public const float Combo1007SecondHitDamageMultiplier = 1.4f;
        public const float Combo1007SecondHitDelaySeconds = 0.2f;
        public static readonly Vector3 Combo1007FirstHitHalfExtents = ScaleToHalfExtents(new Vector3(1.5f, 0.35f, 0.8f));
        public static readonly Vector3 Combo1007SecondHitHalfExtents = ScaleToHalfExtents(new Vector3(0.35f, 1.5f, 0.8f));
        public const float Combo1007HitCenterHeight = 1.5f;
        public static readonly Vector3 Charge1004HalfExtents = ScaleToHalfExtents(new Vector3(1f, 1f, 0.8f));
        public const float Charge1004CenterHeight = 1.5f;
        public const float Charge1004Speed = 22f;
        public const float Charge1004MaxDistance = 8.8f;
        public const float Stealth1003BehindPlayerDistance = 2f;
        public const float DiveSlam1005LandingRadius = 2.5f;
        public const float Charging1006ExplosionRadius = 8f;
        public const float JumpShockwave1009LandingRadius = 3f;
        public const float Afterimage1010LateralOffset = 5.4f;
        public const float Afterimage1010DashSpeed = 9f;
        public const float Afterimage1010BodySlashRadius = 2.5f;
        public const float Afterimage1010GhostAttackRadius = 2f;
    }
}
