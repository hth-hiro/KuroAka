using UnityEngine;

namespace KuroAka
{
    public sealed class BossChargingBreakablePattern : BossPatternBase
    {
        private const int k_overlapMax = 24;

        [Header("1006 Charging")]
        [Tooltip("1006.csv: 반지름 8m")]
        [SerializeField] private float m_explosionRadius = 8f;
        [Tooltip("파훼: 헤드샷 기준 평타 2회 분량")]
        [SerializeField] private float m_breakDamageThreshold = 80f;
        [Tooltip("1006.csv: 그로기 3s")]
        [SerializeField] private float m_groggySeconds = 3f;
        [Tooltip("1006.csv: 충격파 확산 0.3s")]
        [SerializeField] private float m_shockwaveDuration = 0.3f;
        [Tooltip("1006.csv: 10m/s")]
        [SerializeField] private float m_shockwaveExpandSpeed = 10f;
        [SerializeField] private float m_shockwaveMaxPlayerHeightAboveGround = 0.5f;
        [SerializeField] private float m_ringHitTolerance = 0.75f;
        [SerializeField] private BossPlayerHitReactionKind m_explosionHitReaction = BossPlayerHitReactionKind.Knockdown;

        [Header("1006 Presentation (에디터 배선)")]
        [SerializeField] private BossPatternPresentationSlot m_onBreakSuccessPresentation;
        [SerializeField] private BossPatternPresentationSlot m_onExplosionPresentation;

        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        private readonly System.Collections.Generic.HashSet<int> m_hitInstanceIds = new System.Collections.Generic.HashSet<int>(8);

        private EnemyController m_controller;
        private float m_accumulatedDamage;
        private bool m_isTrackingDamage;
        private bool m_isBroken;
        private bool m_explosionStarted;
        private float m_explosionStartTime;
        private float m_shockwaveRadius;
        private float m_groundHeight;

        private void Reset()
        {
            m_patternId = BossPatternIds.Charging;
            m_patternKind = BossPatternKind.Attack;
            m_timing = BossPatternTimingDefaults.Charging1006();
            m_explosionRadius = BossPatternCastDefaults.Charging1006ExplosionRadius;
        }

        public override bool UsesMultiFrameWindup
        {
            get
            {
                return true;
            }
        }

        public override void OnWindupEntered(EnemyController controller)
        {
            m_controller = controller;
            m_accumulatedDamage = 0f;
            m_isBroken = false;
            m_isTrackingDamage = true;
            m_explosionStarted = false;
            m_hitInstanceIds.Clear();
            Damageable.OnDamageApplied += HandleDamageApplied;
        }

        public override BossPatternWindupTickResult TickAttackWindup(EnemyController controller)
        {
            if (m_isBroken)
            {
                return BossPatternWindupTickResult.EndEarly;
            }

            return BossPatternWindupTickResult.Continue;
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            m_groundHeight = controller.transform.position.y;
            BossCombatRadialDamage.ApplyCircle(
                controller.transform.position,
                Mathf.Max(0.1f, m_explosionRadius),
                m_overlapBuffer,
                controller.Config.TargetMask,
                GetScaledDamage(controller),
                controller.gameObject,
                m_explosionHitReaction);

            m_explosionStarted = true;
            m_explosionStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
            m_shockwaveRadius = Mathf.Max(0.5f, m_explosionRadius * 0.5f);
            m_hitInstanceIds.Clear();
            PlayPresentationSlot(m_onExplosionPresentation);
            return true;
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
                return true;
            }
        }

        public override bool TickAttack(EnemyController controller)
        {
            if (!m_explosionStarted)
            {
                return true;
            }

            float elapsed = GameplayTime.GetTime(GameplayTimeDomain.Enemy) - m_explosionStartTime;
            float deltaTime = GameplayTime.GetDeltaTime(GameplayTimeDomain.Enemy);
            float maxRadius = m_explosionRadius + m_shockwaveExpandSpeed * Mathf.Max(0.05f, m_shockwaveDuration);
            float shockwaveDamage = GetScaledDamage(controller) * 0.7f;
            BossCombatRadialDamage.TickExpandingRing(
                controller.transform.position,
                m_groundHeight,
                ref m_shockwaveRadius,
                m_shockwaveExpandSpeed,
                maxRadius,
                m_ringHitTolerance,
                m_shockwaveMaxPlayerHeightAboveGround,
                deltaTime,
                m_overlapBuffer,
                controller.Config.TargetMask,
                shockwaveDamage,
                controller.gameObject,
                BossPlayerHitReactionKind.Knockdown,
                m_hitInstanceIds);

            return elapsed >= m_shockwaveDuration;
        }

        public override void OnWindupInterrupted(EnemyController controller)
        {
            StopDamageTracking();
            PlayPresentationSlot(m_onBreakSuccessPresentation);
            controller.ApplyBossGroggy(m_groggySeconds);
        }

        public override float GetInterruptedRecoverySeconds()
        {
            return m_groggySeconds;
        }

        public override void OnRecoveryEntered(EnemyController controller)
        {
            StopDamageTracking();
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)
        {
            if (!m_isTrackingDamage || m_isBroken || m_controller == null)
            {
                return;
            }

            if (info.Target != m_controller.gameObject)
            {
                return;
            }

            if (info.Attacker == null)
            {
                return;
            }

            if (info.Attacker.GetComponentInParent<PlayerController>() == null)
            {
                return;
            }

            m_accumulatedDamage += info.Damage;
            if (m_accumulatedDamage < m_breakDamageThreshold)
            {
                return;
            }

            m_isBroken = true;
        }

        private void StopDamageTracking()
        {
            m_isTrackingDamage = false;
            Damageable.OnDamageApplied -= HandleDamageApplied;
        }
    }
}
