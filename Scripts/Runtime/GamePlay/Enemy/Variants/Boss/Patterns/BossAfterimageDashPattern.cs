using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public sealed class BossAfterimageDashPattern : BossPatternBase
    {
        private const int k_pathPointCount = 4;
        private const int k_afterimageSpawnCount = 3;
        private const int k_overlapMax = 8;

        [Header("1010 Afterimage Dash")]
        [Tooltip("1010.csv: 질주 0.6s")]
        [SerializeField] private float m_dashDuration = 0.6f;
        [Tooltip("1010.csv: 잔상 유지 0.8s")]
        [SerializeField] private float m_afterimageLifetime = 0.8f;
        [Tooltip("1010.csv: 구간당 대쉬 거리 5.4m")]
        [SerializeField] private float m_lateralOffset = BossPatternCastDefaults.Afterimage1010LateralOffset;
        [Tooltip("1010.csv: 이동 속도 9m/s")]
        [SerializeField] private float m_dashSpeed = BossPatternCastDefaults.Afterimage1010DashSpeed;
        [SerializeField] private float m_chargeStopStandoff = 1.25f;
        [SerializeField] private float m_navMeshSampleDistance = 2f;
        [Tooltip("1010.csv: 본체 참격 반지름")]
        [SerializeField] private float m_bodySlashRadius = BossPatternCastDefaults.Afterimage1010BodySlashRadius;
        [Tooltip("1010.csv: 잔상 근접 공격 반지름")]
        [SerializeField] private float m_afterimageAttackRadius = BossPatternCastDefaults.Afterimage1010GhostAttackRadius;
        [Tooltip("1010.csv: 잔상 데미지 0.6x")]
        [SerializeField] private float m_afterimageDamageMultiplier = 0.6f;
        [SerializeField] private BossPlayerHitReactionKind m_bodyHitReaction = BossPlayerHitReactionKind.StaggerWeak;
        [SerializeField] private BossPlayerHitReactionKind m_afterimageHitReaction = BossPlayerHitReactionKind.None;
        [SerializeField] private GameObject m_afterimageClonePrefab;

        private readonly Vector3[] m_pathPoints = new Vector3[k_pathPointCount];
        private readonly float[] m_pathSegmentLengths = new float[k_pathPointCount - 1];
        private readonly bool[] m_afterimageSpawned = new bool[k_afterimageSpawnCount];
        private readonly List<BossAfterimageCloneActor> m_activeClones = new List<BossAfterimageCloneActor>(4);
        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        private float m_pathTotalLength;
        private float m_dashStartTime;
        private bool m_dashStarted;
        private bool m_bodySlashApplied;

        private void Reset()
        {
            m_patternId = BossPatternIds.Afterimage;
            m_patternKind = BossPatternKind.Move;
            m_timing = BossPatternTimingDefaults.Afterimage1010();
            m_lateralOffset = BossPatternCastDefaults.Afterimage1010LateralOffset;
            m_dashSpeed = BossPatternCastDefaults.Afterimage1010DashSpeed;
            m_bodySlashRadius = BossPatternCastDefaults.Afterimage1010BodySlashRadius;
            m_afterimageAttackRadius = BossPatternCastDefaults.Afterimage1010GhostAttackRadius;
        }

        public override float GetActiveSeconds(EnemyController controller)
        {
            if (controller.IsBossEnraged())
            {
                return 0.4f + Mathf.Max(0f, Timing.ActiveSeconds - m_dashDuration);
            }

            return Timing.ActiveSeconds;
        }

        private float GetDashDuration(EnemyController controller)
        {
            if (controller.IsBossEnraged())
            {
                return 0.4f;
            }

            if (m_dashSpeed > 0.01f && m_pathTotalLength > 0.0001f)
            {
                return Mathf.Max(0.05f, m_pathTotalLength / m_dashSpeed);
            }

            return m_dashDuration;
        }

        public override void OnWindupEntered(EnemyController controller)
        {
            m_dashStarted = false;
            m_bodySlashApplied = false;
            for (int i = 0; i < m_afterimageSpawned.Length; i++)
            {
                m_afterimageSpawned[i] = false;
            }

            ClearClones();
            BuildPath(controller);
            controller.FacePointFlat(m_pathPoints[k_pathPointCount - 1]);
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            return true;
        }

        public override bool TickMove(EnemyController controller)
        {
            float activeSeconds = Mathf.Max(0.05f, GetActiveSeconds(controller));
            float dashDuration = Mathf.Max(0.05f, GetDashDuration(controller));
            float lingerDuration = Mathf.Max(0f, activeSeconds - dashDuration);
            float elapsed = 0f;
            if (!m_dashStarted)
            {
                m_dashStarted = true;
                m_dashStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
                controller.BeginBossOffNavMeshMove();
                SpawnAfterimage(controller, 0);
                m_afterimageSpawned[0] = true;
            }
            else
            {
                elapsed = GameplayTime.GetTime(GameplayTimeDomain.Enemy) - m_dashStartTime;
            }

            if (elapsed < dashDuration)
            {
                float pathT = Mathf.Clamp01(elapsed / dashDuration);
                Vector3 position = EvaluatePathPosition(pathT);
                controller.SetBossOffNavMeshPosition(position);
                TrySpawnAfterimagesAtPathProgress(controller, pathT);
                return false;
            }

            Vector3 endPosition = m_pathPoints[k_pathPointCount - 1];
            controller.SetBossOffNavMeshPosition(endPosition);
            TrySpawnAfterimagesAtPathProgress(controller, 1f);
            if (!m_bodySlashApplied)
            {
                m_bodySlashApplied = true;
                TryApplyBodySlash(controller, endPosition);
            }

            if (elapsed < dashDuration + lingerDuration)
            {
                return false;
            }

            controller.EndBossOffNavMeshMoveIfActive();
            return true;
        }

        public override void OnRecoveryEntered(EnemyController controller)
        {
            controller.EndBossOffNavMeshMoveIfActive();
            ClearClones();
        }

        public override void OnWindupInterrupted(EnemyController controller)
        {
            ClearClones();
        }

        private void BuildPath(EnemyController controller)
        {
            Vector3 start = controller.transform.position;
            Vector3 end = start;
            Vector3 playerFlat = start;
            if (controller.HasTarget())
            {
                playerFlat = controller.GetTarget().position;
                playerFlat.y = start.y;
                end = controller.GetBossChargeStopPositionNearTarget(m_chargeStopStandoff);
            }

            float stepDistance = Mathf.Max(0.5f, m_lateralOffset);

            m_pathPoints[0] = SampleNavMeshPoint(start);
            if (!TryResolveDiagonalStep(start, playerFlat, useRightDiagonal: true, stepDistance, out Vector3 firstStep))
            {
                firstStep = start;
            }

            m_pathPoints[1] = SampleNavMeshPoint(firstStep);

            if (!TryResolveDiagonalStep(m_pathPoints[1], playerFlat, useRightDiagonal: false, stepDistance, out Vector3 secondStep))
            {
                secondStep = m_pathPoints[1];
            }

            m_pathPoints[2] = SampleNavMeshPoint(secondStep);
            m_pathPoints[3] = SampleNavMeshPoint(end);

            m_pathTotalLength = 0f;
            for (int i = 0; i < m_pathSegmentLengths.Length; i++)
            {
                float segmentLength = Vector3.Distance(m_pathPoints[i], m_pathPoints[i + 1]);
                m_pathSegmentLengths[i] = segmentLength;
                m_pathTotalLength += segmentLength;
            }

            if (m_pathTotalLength <= 0.0001f)
            {
                m_pathTotalLength = 0.0001f;
            }
        }

        private bool TryResolveDiagonalStep(
            Vector3 from,
            Vector3 playerFlat,
            bool useRightDiagonal,
            float distance,
            out Vector3 resolved)
        {
            resolved = from;
            Vector3 toPlayer = playerFlat - from;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            toPlayer.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, toPlayer);
            if (right.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            right.Normalize();
            Vector3 direction = useRightDiagonal ? toPlayer + right : toPlayer - right;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            direction.Normalize();
            resolved = from + direction * distance;
            return true;
        }

        private Vector3 SampleNavMeshPoint(Vector3 desired)
        {
            float sampleDistance = Mathf.Max(0.5f, m_navMeshSampleDistance);
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
            {
                return hit.position;
            }

            return desired;
        }

        private Vector3 EvaluatePathPosition(float t)
        {
            float targetDistance = Mathf.Clamp01(t) * m_pathTotalLength;
            float traveled = 0f;
            for (int i = 0; i < m_pathSegmentLengths.Length; i++)
            {
                float segmentLength = m_pathSegmentLengths[i];
                if (traveled + segmentLength >= targetDistance)
                {
                    float segmentT = segmentLength <= 0.0001f
                        ? 1f
                        : (targetDistance - traveled) / segmentLength;
                    return Vector3.Lerp(m_pathPoints[i], m_pathPoints[i + 1], segmentT);
                }

                traveled += segmentLength;
            }

            return m_pathPoints[k_pathPointCount - 1];
        }

        private void TrySpawnAfterimagesAtPathProgress(EnemyController controller, float pathT)
        {
            if (!m_afterimageSpawned[1] && pathT >= 0.34f)
            {
                SpawnAfterimage(controller, 1);
                m_afterimageSpawned[1] = true;
            }

            if (!m_afterimageSpawned[2] && pathT >= 0.67f)
            {
                SpawnAfterimage(controller, 2);
                m_afterimageSpawned[2] = true;
            }
        }

        private void SpawnAfterimage(EnemyController controller, int pathPointIndex)
        {
            pathPointIndex = Mathf.Clamp(pathPointIndex, 0, k_afterimageSpawnCount - 1);
            Vector3 spawnPosition = m_pathPoints[pathPointIndex];
            Quaternion spawnRotation = controller.transform.rotation;
            if (!TrySpawnAfterimageClone(controller, spawnPosition, spawnRotation, out BossAfterimageCloneActor clone))
            {
                return;
            }

            m_activeClones.Add(clone);
        }

        private bool TrySpawnAfterimageClone(
            EnemyController controller,
            Vector3 spawnPosition,
            Quaternion spawnRotation,
            out BossAfterimageCloneActor clone)
        {
            clone = null;
            if (m_afterimageClonePrefab == null)
            {
                return false;
            }

            GameObject instance = App.PoolManager.Get(m_afterimageClonePrefab, spawnPosition, spawnRotation);
            if (instance == null)
            {
                return false;
            }

            ConfigureAfterimageCloneInstance(instance);
            clone = instance.GetComponent<BossAfterimageCloneActor>();
            if (clone == null)
            {
                clone = instance.AddComponent<BossAfterimageCloneActor>();
            }

            clone.Initialize(
                controller,
                GetAfterimageDamage(controller),
                m_afterimageLifetime,
                m_afterimageAttackRadius,
                m_afterimageHitReaction,
                spawnRotation);
            return true;
        }

        private static void ConfigureAfterimageCloneInstance(GameObject instance)
        {
            EnemyController cloneEnemy = instance.GetComponentInChildren<EnemyController>();
            if (cloneEnemy != null)
            {
                cloneEnemy.enabled = false;
            }

            NavMeshAgent cloneAgent = instance.GetComponentInChildren<NavMeshAgent>();
            if (cloneAgent != null)
            {
                cloneAgent.enabled = false;
            }

            Damageable damageable = instance.GetComponentInChildren<Damageable>();
            if (damageable != null)
            {
                damageable.enabled = false;
            }

            BossCloneFinaleActor finaleActor = instance.GetComponent<BossCloneFinaleActor>();
            if (finaleActor != null)
            {
                finaleActor.enabled = false;
            }
        }

        private void TryApplyBodySlash(EnemyController controller, Vector3 endPosition)
        {
            BossCombatRadialDamage.ApplyCircle(
                endPosition,
                Mathf.Max(0.1f, m_bodySlashRadius),
                m_overlapBuffer,
                controller.Config.TargetMask,
                GetScaledDamage(controller),
                controller.gameObject,
                m_bodyHitReaction);
        }

        private float GetAfterimageDamage(EnemyController controller)
        {
            float baseDamage = controller.Config.AttackDamage;
            float patternMultiplier = Mathf.Max(0f, Timing.DamageMultiplier);
            float afterimageMultiplier = Mathf.Max(0f, m_afterimageDamageMultiplier);
            return Mathf.Max(0f, baseDamage * patternMultiplier * afterimageMultiplier);
        }

        private void ClearClones()
        {
            for (int i = m_activeClones.Count - 1; i >= 0; i--)
            {
                BossAfterimageCloneActor clone = m_activeClones[i];
                if (clone != null)
                {
                    clone.ForceExpire();
                }
            }

            m_activeClones.Clear();
        }
    }
}
