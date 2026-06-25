using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public sealed class BossJumpShockwavePattern : BossPatternBase
    {
        private const int k_overlapMax = 16;
        private enum JumpPhase
        {
            None = 0,
            Aerial = 1,
            Shockwave = 2,
            Complete = 3,
        }

        [Header("1009 Jump Shockwave")]
        [SerializeField] private float m_jumpRiseHeight = 5f;
        [Tooltip("1009.csv: 착지 원형 반지름 3m")]
        [SerializeField] private float m_landingRadius = BossPatternCastDefaults.JumpShockwave1009LandingRadius;
        [Tooltip("1009.csv: 충격파 확산 0.3s")]
        [SerializeField] private float m_shockwaveDuration = 0.3f;
        [Tooltip("1009.csv: 10m/s 확산")]
        [SerializeField] private float m_shockwaveExpandSpeed = 10f;
        [Tooltip("1009.csv: 충격파 데미지 0.7x")]
        [SerializeField] private float m_shockwaveDamageMultiplier = 0.7f;
        [Tooltip("1009.csv: 지면 판정 높이 0.5m")]
        [SerializeField] private float m_shockwaveMaxPlayerHeightAboveGround = 0.5f;
        [SerializeField] private float m_navMeshSampleDistance = 4f;
        [SerializeField] private float m_ringHitTolerance = 0.75f;
        [SerializeField] private GameObject m_bodyVisualRoot;
        [SerializeField] private GameObject m_stealthVisualRoot;
        [SerializeField] private BossPlayerHitReactionKind m_landingHitReaction = BossPlayerHitReactionKind.Airborne;
        [SerializeField] private BossPlayerHitReactionKind m_shockwaveHitReaction = BossPlayerHitReactionKind.Knockdown;
        [Header("1009 Presentation (에디터 배선)")]
        [SerializeField] private BossPatternPresentationSlot m_onAerialBeginPresentation;
        [SerializeField] private BossPatternPresentationSlot m_onLandingPresentation;
        [SerializeField] private BossPatternPresentationSlot m_onShockwaveBeginPresentation;
        private bool m_skipToFallPhase;
        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        private readonly HashSet<int> m_hitInstanceIds = new HashSet<int>(8);
        private Vector3 m_startPosition;
        private Vector3 m_risePosition;
        private Vector3 m_landingPosition;
        private float m_groundHeight;
        private float m_activeStartTime;
        private float m_shockwaveStartTime;
        private float m_shockwaveRadius;
        private JumpPhase m_jumpPhase = JumpPhase.None;
        private void Reset()
        {
            m_patternId = BossPatternIds.JumpShockwave;
            m_patternKind = BossPatternKind.Move;
            m_timing = BossPatternTimingDefaults.JumpShockwave1009();
            m_landingRadius = BossPatternCastDefaults.JumpShockwave1009LandingRadius;
        }

        public override float GetWindupSeconds(EnemyController controller)
        {
            if (controller.IsBossEnraged())
            {
                return 0.5f;
            }
            return Timing.WindupSeconds;
        }

        public override float GetActiveSeconds(EnemyController controller)
        {
            if (controller.IsBossEnraged())
            {
                return 0.3f + Mathf.Max(0.05f, m_shockwaveDuration);
            }
            return Timing.ActiveSeconds;
        }

        public void ConfigureSkipToFallPhase(bool skipToFallPhase)
        {
            m_skipToFallPhase = skipToFallPhase;
        }

        public override void OnWindupEntered(EnemyController controller)
        {
            ResetRuntimeState();
            m_startPosition = controller.transform.position;
            m_landingPosition = ResolveLandingPosition(controller);
            m_groundHeight = m_landingPosition.y;
            m_risePosition = m_startPosition + Vector3.up * Mathf.Max(1f, m_jumpRiseHeight);
            controller.FacePointFlat(m_landingPosition);
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            return true;
        }

        public override bool TickMove(EnemyController controller)
        {
            if (m_jumpPhase == JumpPhase.Complete)
            {
                return true;
            }
            if (m_jumpPhase == JumpPhase.None)
            {
                BeginAerialPhase(controller);
            }
            float activeSeconds = Mathf.Max(0.05f, GetActiveSeconds(controller));
            float diveDuration = Mathf.Max(0.05f, activeSeconds - Mathf.Max(0.05f, m_shockwaveDuration));
            float elapsed = GameplayTime.GetTime(GameplayTimeDomain.Enemy) - m_activeStartTime;
            if (m_jumpPhase == JumpPhase.Aerial)
            {
                float diveT = Mathf.Clamp01(elapsed / diveDuration);
                Vector3 position = diveT < 0.35f
                    ? Vector3.Lerp(m_startPosition, m_risePosition, diveT / 0.35f)
                    : Vector3.Lerp(m_risePosition, m_landingPosition, (diveT - 0.35f) / 0.65f);
                controller.SetBossOffNavMeshPosition(position);
                if (diveT < 1f)
                {
                    return false;
                }
                controller.SetBossOffNavMeshPosition(m_landingPosition);
                ApplyLandingDamage(controller);
                BeginShockwavePhase(controller);
                return false;
            }
            if (m_jumpPhase == JumpPhase.Shockwave)
            {
                float shockwaveElapsed = GameplayTime.GetTime(GameplayTimeDomain.Enemy) - m_shockwaveStartTime;
                float deltaTime = GameplayTime.GetDeltaTime(GameplayTimeDomain.Enemy);
                float maxRadius = m_landingRadius + m_shockwaveExpandSpeed * Mathf.Max(0.05f, m_shockwaveDuration);
                BossCombatRadialDamage.TickExpandingRing(
                    m_landingPosition,
                    m_groundHeight,
                    ref m_shockwaveRadius,
                    m_shockwaveExpandSpeed,
                    maxRadius,
                    m_ringHitTolerance,
                    m_shockwaveMaxPlayerHeightAboveGround,
                    deltaTime,
                    m_overlapBuffer,
                    controller.Config.TargetMask,
                    GetShockwaveDamage(controller),
                    controller.gameObject,
                    m_shockwaveHitReaction,
                    m_hitInstanceIds);
                if (shockwaveElapsed < m_shockwaveDuration)
                {
                    return false;
                }
                EndAerialPhase(controller);
                m_jumpPhase = JumpPhase.Complete;
                return true;
            }
            return false;
        }

        public override void OnRecoveryEntered(EnemyController controller)
        {
            EndAerialPhase(controller);
            m_jumpPhase = JumpPhase.Complete;
            m_hitInstanceIds.Clear();
        }

        public override void OnWindupInterrupted(EnemyController controller)
        {
            EndAerialPhase(controller);
            ResetRuntimeState();
        }

        private void BeginAerialPhase(EnemyController controller)
        {
            m_jumpPhase = JumpPhase.Aerial;
            m_activeStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
            m_hitInstanceIds.Clear();
            controller.BeginBossOffNavMeshMove();
            controller.SetBossInvulnerable(true);
            ApplyStealthPresentation(controller, true);
            PlayPresentationSlot(m_onAerialBeginPresentation);
            if (m_skipToFallPhase)
            {
                m_skipToFallPhase = false;
                float activeSeconds = Mathf.Max(0.05f, GetActiveSeconds(controller));
                float diveDuration = Mathf.Max(0.05f, activeSeconds - Mathf.Max(0.05f, m_shockwaveDuration));
                m_activeStartTime -= diveDuration * 0.35f;
                controller.SetBossOffNavMeshPosition(m_risePosition);
            }
        }

        private void BeginShockwavePhase(EnemyController controller)
        {
            m_jumpPhase = JumpPhase.Shockwave;
            m_shockwaveStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
            m_shockwaveRadius = Mathf.Max(0.1f, m_landingRadius * 0.5f);
            ApplyStealthPresentation(controller, false);
            PlayPresentationSlot(m_onShockwaveBeginPresentation);
        }

        private void EndAerialPhase(EnemyController controller)
        {
            controller.SetBossInvulnerable(false);
            ApplyStealthPresentation(controller, false);
            controller.EndBossOffNavMeshMoveIfActive();
        }

        private void ResetRuntimeState()
        {
            m_jumpPhase = JumpPhase.None;
            m_shockwaveRadius = 0f;
            m_hitInstanceIds.Clear();
        }

        private Vector3 ResolveLandingPosition(EnemyController controller)
        {
            if (!controller.HasTarget())
            {
                return controller.transform.position;
            }
            Vector3 desired = controller.GetTarget().position;
            float sampleDistance = Mathf.Max(0.5f, m_navMeshSampleDistance);
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return new Vector3(desired.x, m_startPosition.y, desired.z);
        }

        private void ApplyLandingDamage(EnemyController controller)
        {
            PlayPresentationSlot(m_onLandingPresentation);
            BossCombatRadialDamage.ApplyCircle(
                m_landingPosition,
                Mathf.Max(0.1f, m_landingRadius),
                m_overlapBuffer,
                controller.Config.TargetMask,
                GetScaledDamage(controller),
                controller.gameObject,
                m_landingHitReaction);
        }

        private float GetShockwaveDamage(EnemyController controller)
        {
            float baseDamage = controller.Config.AttackDamage;
            float patternMultiplier = Mathf.Max(0f, Timing.DamageMultiplier);
            float shockwaveMultiplier = Mathf.Max(0f, m_shockwaveDamageMultiplier);
            return Mathf.Max(0f, baseDamage * patternMultiplier * shockwaveMultiplier);
        }

        private void ApplyStealthPresentation(EnemyController controller, bool isStealth)
        {
            BossStealthPresentation.Apply(controller, m_bodyVisualRoot, m_stealthVisualRoot, isStealth);
        }
    }
}
