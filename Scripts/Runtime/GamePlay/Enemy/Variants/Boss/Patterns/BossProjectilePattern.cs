using UnityEngine;

namespace KuroAka
{
    public sealed class BossProjectilePattern : BossPatternBase
    {
        [Header("1002 Projectile")]
        [Tooltip("1002.csv: 15m/s")]
        [SerializeField] private float m_projectileSpeed = BossPatternCastDefaults.Projectile1002Speed;
        [Tooltip("1002.csv: 최대 사거리 20m")]
        [SerializeField] private float m_maxRange = BossPatternCastDefaults.Projectile1002MaxRange;
        [Tooltip("1002.csv: 검기 스케일 (0.35, 1.5, 0.5) → half extents")]
        [SerializeField] private Vector3 m_projectileHalfExtents = BossPatternCastDefaults.Projectile1002HalfExtents;
        private void Reset()
        {
            m_patternId = BossPatternIds.Projectile;
            m_patternKind = BossPatternKind.Attack;
            m_timing = BossPatternTimingDefaults.Projectile1002();
            m_projectileSpeed = BossPatternCastDefaults.Projectile1002Speed;
            m_maxRange = BossPatternCastDefaults.Projectile1002MaxRange;
            m_projectileHalfExtents = BossPatternCastDefaults.Projectile1002HalfExtents;
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            float damage = GetScaledDamage(controller);
            return controller.TryFireBossProjectile(
                m_projectileSpeed,
                damage,
                m_maxRange,
                m_projectileHalfExtents);
        }
    }
}
