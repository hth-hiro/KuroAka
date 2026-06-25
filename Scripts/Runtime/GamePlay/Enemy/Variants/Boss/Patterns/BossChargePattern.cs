using UnityEngine;

namespace KuroAka
{
    public sealed class BossChargePattern : BossPatternBase
    {
        [Header("1004 Charge")]
        [Tooltip("1004.csv: 22m/s")]
        [SerializeField] private float m_chargeSpeed = BossPatternCastDefaults.Charge1004Speed;
        [Tooltip("1004.csv: 돌진 최대 이동 거리(m) — Inspector에서 튜닝")]
        [SerializeField] private float m_chargeMaxDistance = BossPatternCastDefaults.Charge1004MaxDistance;
        [SerializeField] private Vector3 m_hitHalfExtents = BossPatternCastDefaults.Charge1004HalfExtents;
        [SerializeField] private float m_hitCenterHeight = BossPatternCastDefaults.Charge1004CenterHeight;
        [SerializeField] private BossPlayerHitReactionKind m_hitReaction = BossPlayerHitReactionKind.Knockdown;
        private bool m_chargeStarted;
        private bool m_chargeFinished;
        private void Reset()
        {
            m_patternId = BossPatternIds.Charge;
            m_patternKind = BossPatternKind.Move;
            m_timing = BossPatternTimingDefaults.Charge1004();
            m_chargeSpeed = BossPatternCastDefaults.Charge1004Speed;
            m_chargeMaxDistance = BossPatternCastDefaults.Charge1004MaxDistance;
            m_hitHalfExtents = BossPatternCastDefaults.Charge1004HalfExtents;
            m_hitCenterHeight = BossPatternCastDefaults.Charge1004CenterHeight;
        }

        public override void OnWindupEntered(EnemyController controller)
        {
            m_chargeStarted = false;
            m_chargeFinished = false;
            if (controller.HasTarget())
            {
                controller.FaceTargetFlat();
            }
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            return true;
        }

        public override bool TickMove(EnemyController controller)
        {
            if (!m_chargeStarted)
            {
                if (!controller.HasTarget())
                {
                    return true;
                }
                Vector3 toTarget = controller.GetFlatDirectionToTarget();
                float damage = GetScaledDamage(controller);
                m_chargeStarted = controller.TryBeginBossChargeDash(
                    toTarget,
                    m_chargeMaxDistance,
                    m_chargeSpeed,
                    damage,
                    m_hitReaction,
                    m_hitHalfExtents,
                    m_hitCenterHeight);
                if (!m_chargeStarted)
                {
                    return true;
                }
                return false;
            }
            if (m_chargeFinished)
            {
                return true;
            }
            m_chargeFinished = controller.TickBossChargeDashMovement();
            return m_chargeFinished;
        }
    }
}
