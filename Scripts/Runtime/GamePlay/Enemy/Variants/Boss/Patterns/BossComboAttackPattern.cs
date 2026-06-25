using UnityEngine;

namespace KuroAka
{
    public sealed class BossComboAttackPattern : BossPatternBase
    {
        private const int k_overlapMax = 16;
        [Header("1007 Combo")]
        [Tooltip("1007.csv: 1타 0.8x")]
        [SerializeField] private float m_firstHitDamageMultiplier = 0.8f;
        [Tooltip("1007.csv: 2타 1.4x")]
        [SerializeField] private float m_secondHitDamageMultiplier = 1.4f;
        [Tooltip("1007.csv: 2타 시작 시점 (Active 기준)")]
        [SerializeField] private float m_secondHitTime = 0.2f;
        [SerializeField] private Vector3 m_horizontalHalfExtents = BossPatternCastDefaults.Combo1007FirstHitHalfExtents;
        [SerializeField] private Vector3 m_verticalHalfExtents = BossPatternCastDefaults.Combo1007SecondHitHalfExtents;
        [SerializeField] private float m_hitCenterHeight = BossPatternCastDefaults.Combo1007HitCenterHeight;
        [SerializeField] private BossPlayerHitReactionKind m_firstHitReaction = BossPlayerHitReactionKind.StaggerWeak;
        [SerializeField] private BossPlayerHitReactionKind m_secondHitReaction = BossPlayerHitReactionKind.StaggerStrong;
        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        private float m_activeStartTime;
        private bool m_activeStarted;
        private bool m_firstHitDone;
        private bool m_secondHitDone;
        private void Reset()
        {
            m_patternId = BossPatternIds.Combo;
            m_patternKind = BossPatternKind.Attack;
            m_timing = BossPatternTimingDefaults.Combo1007();
            m_firstHitDamageMultiplier = BossPatternCastDefaults.Combo1007FirstHitDamageMultiplier;
            m_secondHitDamageMultiplier = BossPatternCastDefaults.Combo1007SecondHitDamageMultiplier;
            m_secondHitTime = BossPatternCastDefaults.Combo1007SecondHitDelaySeconds;
            m_horizontalHalfExtents = BossPatternCastDefaults.Combo1007FirstHitHalfExtents;
            m_verticalHalfExtents = BossPatternCastDefaults.Combo1007SecondHitHalfExtents;
            m_hitCenterHeight = BossPatternCastDefaults.Combo1007HitCenterHeight;
        }

        public override bool UsesMultiFrameActive
        {
            get
            {
                return true;
            }
        }

        public override bool ShouldStrikeOnActiveEnter
        {
            get
            {
                return false;
            }
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            return true;
        }

        public override void OnWindupEntered(EnemyController controller)
        {
            m_activeStarted = false;
            m_firstHitDone = false;
            m_secondHitDone = false;
            if (controller.HasTarget())
            {
                controller.FacePointFlat(controller.GetTarget().position);
            }
        }

        public override bool TickAttack(EnemyController controller)
        {
            if (!m_activeStarted)
            {
                m_activeStarted = true;
                m_activeStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
            }
            float elapsed = GameplayTime.GetTime(GameplayTimeDomain.Enemy) - m_activeStartTime;
            float secondHitTime = Mathf.Max(0.01f, m_secondHitTime);
            float activeSeconds = Mathf.Max(0.05f, Timing.ActiveSeconds);
            if (!m_firstHitDone)
            {
                ApplyHorizontalHit(controller);
                m_firstHitDone = true;
            }
            if (!m_secondHitDone && elapsed >= secondHitTime)
            {
                if (controller.HasTarget())
                {
                    controller.FacePointFlat(controller.GetTarget().position);
                }
                ApplyVerticalHit(controller);
                m_secondHitDone = true;
            }
            return elapsed >= activeSeconds;
        }

        private void ApplyHorizontalHit(EnemyController controller)
        {
            ApplyBoxHit(
                controller,
                m_horizontalHalfExtents,
                GetScaledDamage(controller, m_firstHitDamageMultiplier),
                m_firstHitReaction);
        }

        private void ApplyVerticalHit(EnemyController controller)
        {
            ApplyBoxHit(
                controller,
                m_verticalHalfExtents,
                GetScaledDamage(controller, m_secondHitDamageMultiplier),
                m_secondHitReaction);
        }

        private void ApplyBoxHit(
            EnemyController controller,
            Vector3 halfExtents,
            float damage,
            BossPlayerHitReactionKind hitReaction)
        {
            BossCombatBoxDamage.ApplyForwardBoxFromFeet(
                controller.transform.position,
                controller.transform.forward,
                m_hitCenterHeight,
                halfExtents,
                m_overlapBuffer,
                controller.Config.TargetMask,
                damage,
                controller.gameObject,
                hitReaction);
        }
    }
}
