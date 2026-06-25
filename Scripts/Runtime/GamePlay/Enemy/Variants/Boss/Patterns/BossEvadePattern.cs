using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public sealed class BossEvadePattern : BossPatternBase
    {
        [Header("1001 Evade")]
        [SerializeField] private float m_evadeDistance = 3f;
        [SerializeField] private float m_navMeshSampleDistance = 2f;
        [SerializeField] private AfterimageEmitter m_afterimageEmitter;

        private Vector3 m_evadeDirection;
        private Vector3 m_evadeStartPosition;
        private float m_evadeStartTime;
        private bool m_evadeStarted;

        private void Awake()
        {
            if (m_afterimageEmitter == null)
            {
                m_afterimageEmitter = GetComponent<AfterimageEmitter>();
            }
        }

        private void Reset()
        {
            m_patternId = BossPatternIds.Evade;
            m_patternKind = BossPatternKind.Move;
            m_timing = BossPatternTimingDefaults.Evade1001();
            m_afterimageEmitter = GetComponent<AfterimageEmitter>();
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
            m_evadeStarted = false;
            m_evadeDirection = ResolveEvadeDirection(controller);
            if (m_afterimageEmitter != null)
            {
                m_afterimageEmitter.BeginSession();
            }
        }

        public override bool TryPerformStrike(EnemyController controller)
        {
            return true;
        }

        public override bool TickMove(EnemyController controller)
        {
            if (!m_evadeStarted)
            {
                m_evadeStarted = true;
                m_evadeStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
                m_evadeStartPosition = controller.transform.position;
                controller.BeginBossOffNavMeshMove();
            }

            float activeSeconds = Mathf.Max(0.05f, GetActiveSeconds(controller));
            float elapsed = GameplayTime.GetTime(GameplayTimeDomain.Enemy) - m_evadeStartTime;
            float t = Mathf.Clamp01(elapsed / activeSeconds);
            float distance = Mathf.Max(0.5f, m_evadeDistance);
            Vector3 target = m_evadeStartPosition + m_evadeDirection * distance;
            controller.SetBossOffNavMeshPosition(Vector3.Lerp(m_evadeStartPosition, target, t));
            if (m_afterimageEmitter != null)
            {
                m_afterimageEmitter.TryEmit(controller.transform.position, controller.transform.rotation);
            }

            if (t < 1f)
            {
                return false;
            }

            if (m_afterimageEmitter != null)
            {
                m_afterimageEmitter.EndSession();
            }

            controller.EndBossOffNavMeshMove();
            return true;
        }

        public override void OnRecoveryEntered(EnemyController controller)
        {
            controller.EndBossOffNavMeshMoveIfActive();
            if (m_afterimageEmitter != null)
            {
                m_afterimageEmitter.EndSession();
            }
        }

        public override void OnWindupInterrupted(EnemyController controller)
        {
            if (m_afterimageEmitter != null)
            {
                m_afterimageEmitter.EndSession();
            }
        }

        private Vector3 ResolveEvadeDirection(EnemyController controller)
        {
            Vector3 backward = -controller.transform.forward;
            backward.y = 0f;
            if (controller.HasTarget())
            {
                Vector3 awayFromPlayer = controller.transform.position - controller.GetTarget().position;
                awayFromPlayer.y = 0f;
                if (awayFromPlayer.sqrMagnitude > 0.0001f)
                {
                    backward = awayFromPlayer.normalized;
                }
            }

            if (backward.sqrMagnitude <= 0.0001f)
            {
                backward = Vector3.back;
            }
            else
            {
                backward.Normalize();
            }

            if (TryResolveNavigableDirection(controller, backward, out Vector3 resolved))
            {
                return resolved;
            }

            Vector3 right = Vector3.Cross(Vector3.up, backward).normalized;
            if (TryResolveNavigableDirection(controller, right, out resolved))
            {
                return resolved;
            }

            if (TryResolveNavigableDirection(controller, -right, out resolved))
            {
                return resolved;
            }

            return backward;
        }

        private bool TryResolveNavigableDirection(EnemyController controller, Vector3 direction, out Vector3 resolved)
        {
            resolved = direction;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            direction.Normalize();
            Vector3 origin = controller.transform.position + Vector3.up * 0.5f;
            float probeDistance = Mathf.Max(0.5f, m_evadeDistance);
            if (NavMesh.Raycast(origin, origin + direction * probeDistance, out NavMeshHit hit, NavMesh.AllAreas))
            {
                Vector3 slide = Vector3.ProjectOnPlane(direction, hit.normal);
                slide.y = 0f;
                if (slide.sqrMagnitude <= 0.0001f)
                {
                    return false;
                }

                resolved = slide.normalized;
                return true;
            }

            Vector3 destination = controller.transform.position + direction * probeDistance;
            float sampleDistance = Mathf.Max(0.5f, m_navMeshSampleDistance);
            if (NavMesh.SamplePosition(destination, out NavMeshHit sampleHit, sampleDistance, NavMesh.AllAreas))
            {
                resolved = direction;
                return true;
            }

            return false;
        }
    }
}
