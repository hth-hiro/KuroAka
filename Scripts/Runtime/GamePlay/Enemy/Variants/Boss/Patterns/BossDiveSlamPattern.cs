using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public sealed class BossDiveSlamPattern : BossPatternBase
    {
        private const int k_overlapMax = 16;
        [Header("1005 Dive Slam")]
        [Tooltip("1005.csv: 착지 원형 반지름")]
        [SerializeField] private float m_landingRadius = BossPatternCastDefaults.DiveSlam1005LandingRadius;
        [SerializeField] private float m_diveRiseHeight = 3f;
        [SerializeField] private float m_navMeshSampleDistance = 4f;
        [SerializeField] private BossPlayerHitReactionKind m_hitReaction = BossPlayerHitReactionKind.Knockdown;
        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        private Vector3 m_landingPosition;
        private Vector3 m_startPosition;
        private Vector3 m_risePosition;
        private float m_diveStartTime;
        private bool m_hasLanded;
        private bool m_diveStarted;
        private void Reset()
        {
            m_patternId = BossPatternIds.DiveSlam;
            m_patternKind = BossPatternKind.Move;
            m_timing = BossPatternTimingDefaults.DiveSlam1005();
            m_landingRadius = BossPatternCastDefaults.DiveSlam1005LandingRadius;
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
                return 0.2f;
            }
            return Timing.ActiveSeconds;
        }

        public override void OnWindupEntered(EnemyController controller)
        {
            m_hasLanded = false;
            m_diveStarted = false;
            m_startPosition = controller.transform.position;
            m_landingPosition = ResolveLandingPosition(controller);
            controller.FacePointFlat(m_landingPosition);
            m_risePosition = m_startPosition + Vector3.up * Mathf.Max(0.5f, m_diveRiseHeight);
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            return true;
        }

        public override bool TickMove(EnemyController controller)
        {
            if (m_hasLanded)
            {
                return true;
            }
            if (!m_diveStarted)
            {
                m_diveStarted = true;
                m_diveStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
                controller.BeginBossOffNavMeshMove();
                controller.SetBossOffNavMeshPosition(m_risePosition);
            }
            float activeSeconds = Mathf.Max(0.05f, GetActiveSeconds(controller));
            float elapsed = GameplayTime.GetTime(GameplayTimeDomain.Enemy) - m_diveStartTime;
            float t = Mathf.Clamp01(elapsed / activeSeconds);
            Vector3 position = Vector3.Lerp(m_risePosition, m_landingPosition, t);
            controller.SetBossOffNavMeshPosition(position);
            if (t < 1f)
            {
                return false;
            }
            controller.SetBossOffNavMeshPosition(m_landingPosition);
            controller.EndBossOffNavMeshMove();
            ApplyLandingDamage(controller);
            m_hasLanded = true;
            return true;
        }

        public override void OnRecoveryEntered(EnemyController controller)
        {
            controller.EndBossOffNavMeshMoveIfActive();
        }

        private Vector3 ResolveLandingPosition(EnemyController controller)
        {
            if (!controller.HasTarget())
            {
                return m_startPosition;
            }
            Transform target = controller.GetTarget();
            Vector3 desired = target.position;
            float sampleDistance = Mathf.Max(0.5f, m_navMeshSampleDistance);
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return new Vector3(desired.x, m_startPosition.y, desired.z);
        }

        private void ApplyLandingDamage(EnemyController controller)
        {
            float radius = Mathf.Max(0.1f, m_landingRadius);
            int count = Physics.OverlapSphereNonAlloc(
                m_landingPosition,
                radius,
                m_overlapBuffer,
                controller.Config.TargetMask,
                QueryTriggerInteraction.Ignore);
            float damage = GetScaledDamage(controller);
            for (int i = 0; i < count; i++)
            {
                Collider hit = m_overlapBuffer[i];
                if (hit == null)
                {
                    continue;
                }
                Damageable damageable = hit.GetComponentInParent<Damageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }
                if (damageable.TryApplyDamage(damage, controller.gameObject))
                {
                    BossPlayerHitReaction.Apply(hit.transform, m_hitReaction, controller.transform.position);
                }
            }
        }
    }
}
