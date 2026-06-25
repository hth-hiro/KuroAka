using UnityEngine;

namespace KuroAka
{
    public sealed class BossMeleeAttackPattern : BossPatternBase
    {
        private const int k_overlapMax = 16;
        [Header("0002 Melee")]
        [Tooltip("0002.csv: 큐브 스케일 (1, 1, 0.8) → half extents")]
        [SerializeField] private Vector3 m_hitHalfExtents = BossPatternCastDefaults.Melee0002HalfExtents;
        [Tooltip("0002.csv: 히트박스 중심 높이")]
        [SerializeField] private float m_hitCenterHeight = BossPatternCastDefaults.Melee0002CenterHeight;
        [SerializeField] private BossPlayerHitReactionKind m_hitReaction = BossPlayerHitReactionKind.StaggerWeak;
        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        private void Reset()
        {
            m_patternId = BossPatternIds.MeleeAttack;
            m_patternKind = BossPatternKind.Attack;
            m_timing = BossPatternTimingDefaults.Melee0002();
            m_hitHalfExtents = BossPatternCastDefaults.Melee0002HalfExtents;
            m_hitCenterHeight = BossPatternCastDefaults.Melee0002CenterHeight;
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            if (!controller.HasTarget())
            {
                return false;
            }
            float damage = GetScaledDamage(controller);
            int hitCount = BossCombatBoxDamage.ApplyForwardBoxFromFeet(
                controller.transform.position,
                controller.transform.forward,
                m_hitCenterHeight,
                m_hitHalfExtents,
                m_overlapBuffer,
                controller.Config.TargetMask,
                damage,
                controller.gameObject,
                m_hitReaction);
            return hitCount > 0;
        }
    }
}
