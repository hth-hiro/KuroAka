using UnityEngine;

namespace KuroAka
{
    public sealed class BossTripleProjectilePattern : BossPatternBase
    {
        [Header("1008 Triple Projectile")]
        [Tooltip("1008.csv: 18m/s")]
        [SerializeField] private float m_projectileSpeed = BossPatternCastDefaults.TripleProjectile1008Speed;
        [Tooltip("1008.csv: 최대 사거리 25m")]
        [SerializeField] private float m_maxRange = BossPatternCastDefaults.TripleProjectile1008MaxRange;
        [Tooltip("1008.csv: 좌우 ±30도")]
        [SerializeField] private float m_spreadAngleDegrees = BossPatternCastDefaults.TripleProjectile1008SpreadAngleDegrees;
        [SerializeField] private int m_projectileCount = BossPatternCastDefaults.TripleProjectile1008Count;
        [Tooltip("1008.csv: 검기 스케일 (0.35, 1.5, 0.5) → half extents")]
        [SerializeField] private Vector3 m_projectileHalfExtents = BossPatternCastDefaults.Projectile1002HalfExtents;
        [SerializeField] private BossPlayerHitReactionKind m_hitReaction = BossPlayerHitReactionKind.StaggerStrong;
        private void Reset()
        {
            m_patternId = BossPatternIds.TripleProjectile;
            m_patternKind = BossPatternKind.Attack;
            m_timing = BossPatternTimingDefaults.TripleProjectile1008();
            m_projectileSpeed = BossPatternCastDefaults.TripleProjectile1008Speed;
            m_maxRange = BossPatternCastDefaults.TripleProjectile1008MaxRange;
            m_spreadAngleDegrees = BossPatternCastDefaults.TripleProjectile1008SpreadAngleDegrees;
            m_projectileCount = BossPatternCastDefaults.TripleProjectile1008Count;
            m_projectileHalfExtents = BossPatternCastDefaults.Projectile1002HalfExtents;
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            float damage = GetScaledDamage(controller);
            return controller.TryFireBossProjectileVolley(
                m_projectileSpeed,
                damage,
                m_maxRange,
                m_spreadAngleDegrees,
                m_projectileCount,
                m_hitReaction,
                m_projectileHalfExtents);
        }
    }
}
