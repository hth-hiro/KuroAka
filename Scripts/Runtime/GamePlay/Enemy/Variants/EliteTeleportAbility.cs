using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    [RequireComponent(typeof(EnemyController))]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EliteTeleportAbility : MonoBehaviour
    {
        private enum TeleportSubPhase
        {
            None = 0,
            Preparing = 1,
        }

        private const GameplayTimeDomain k_gameplayTimeDomain = GameplayTimeDomain.Enemy;

        [Header("Timing")]
        [SerializeField] private float m_cooldownSeconds = 6f;
        [SerializeField] private float m_unseenDurationSeconds = 3f;
        [SerializeField] private float m_prepDurationSeconds = 2f;

        [Header("Destination Sampling")]
        [SerializeField] private float m_rangeXZ = 10f;
        [SerializeField] private float m_rangeY = 2f;
        [SerializeField] private float m_navMeshSampleDistance = 2f;
        [SerializeField] private int m_maxSampleAttempts = 10;
        [SerializeField] private float m_minDistanceFromPlayer = 2f;

        [Header("Cancel")]
        [SerializeField] private int m_cancelHitCount = 3;

        [Header("Presentation")]
        [SerializeField] private EliteTeleportMarker m_markerPrefab;
        [SerializeField] private string m_prepAnimTrigger = "TeleportPrep";

        [Header("Debug")]
        [SerializeField] private bool m_drawDebugGizmos;

        private EnemyController m_controller;
        private NavMeshAgent m_agent;
        private int m_prepAnimTriggerHash;

        private float m_unseenAccumulated;
        private float m_lastTeleportTime;
        private float m_prepEndTime;
        private Vector3 m_destination;
        private TeleportSubPhase m_subPhase;
        private EliteTeleportMarker m_activeMarker;

        public bool IsTeleportPhaseActive
        {
            get
            {
                return m_subPhase != TeleportSubPhase.None;
            }
        }

        private void Awake()
        {
            m_controller = GetComponent<EnemyController>();
            m_agent = GetComponent<NavMeshAgent>();
            m_prepAnimTriggerHash = Animator.StringToHash(m_prepAnimTrigger);
        }

        private void OnDisable()
        {
            ForceCleanup();
        }

        public void ResetForSpawn()
        {
            ForceCleanup();
            m_unseenAccumulated = 0f;
            float spawnTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            m_lastTeleportTime = spawnTime - Mathf.Max(0.01f, m_cooldownSeconds);
            m_prepEndTime = 0f;
            m_destination = Vector3.zero;
        }

        public void ForceCleanup()
        {
            DestroyActiveMarker();
            m_subPhase = TeleportSubPhase.None;
            if (m_controller != null && m_controller.Runtime != null)
            {
                m_controller.Runtime.IsTeleportPhase = false;
            }

            RestoreNavigationDriving();
        }

        public void TickChase(EnemyController controller)
        {
            if (m_subPhase != TeleportSubPhase.None)
            {
                return;
            }

            if (!controller.HasTarget())
            {
                m_unseenAccumulated = 0f;
                return;
            }

            if (controller.IsTargetInDetectRange())
            {
                m_unseenAccumulated = 0f;
                return;
            }

            m_unseenAccumulated += GameplayTime.GetDeltaTime(k_gameplayTimeDomain);
        }

        public bool TryBeginTeleport(EnemyController controller)
        {
            if (m_subPhase != TeleportSubPhase.None)
            {
                return false;
            }

            if (controller.IsPassiveNeutralized)
            {
                return false;
            }

            if (!controller.HasTarget())
            {
                return false;
            }

            if (m_unseenAccumulated < Mathf.Max(0f, m_unseenDurationSeconds))
            {
                return false;
            }

            if (!CanTeleportNow())
            {
                return false;
            }

            if (!TryPickTeleportDestination(controller, out Vector3 destination))
            {
                return false;
            }

            BeginTeleportPrep(controller, destination);
            return true;
        }

        public bool TickTeleportMove(EnemyController controller)
        {
            if (m_subPhase != TeleportSubPhase.Preparing)
            {
                return true;
            }

            float now = GameplayTime.GetTime(k_gameplayTimeDomain);
            if (now < m_prepEndTime)
            {
                return false;
            }

            CompleteTeleport(controller);
            return true;
        }

        public bool OverridesTargetLostForChase(EnemyController controller)
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }

            if (!controller.HasTarget())
            {
                return false;
            }

            if (controller.IsTargetInDetectRange())
            {
                return false;
            }

            float loseRadius = Mathf.Max(controller.Config.DetectRadius, controller.Config.LoseTargetRadius);
            float distance = Vector3.Distance(controller.transform.position, controller.GetTarget().position);
            return distance <= loseRadius;
        }

        public void CancelTeleportFromMarker()
        {
            if (m_subPhase == TeleportSubPhase.None)
            {
                return;
            }

            DestroyActiveMarker();
            m_subPhase = TeleportSubPhase.None;
            m_controller.Runtime.IsTeleportPhase = false;
            m_unseenAccumulated = 0f;
            m_lastTeleportTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            RestoreNavigationDriving();
            m_controller.RequestState(EnemyStateId.Chase);
        }

        private bool CanTeleportNow()
        {
            float cooldown = Mathf.Max(0.01f, m_cooldownSeconds);
            return GameplayTime.GetTime(k_gameplayTimeDomain) >= m_lastTeleportTime + cooldown;
        }

        private void BeginTeleportPrep(EnemyController controller, Vector3 destination)
        {
            m_destination = destination;
            m_subPhase = TeleportSubPhase.Preparing;
            controller.Runtime.IsTeleportPhase = true;
            m_prepEndTime = GameplayTime.GetTime(k_gameplayTimeDomain) + Mathf.Max(0f, m_prepDurationSeconds);
            SpawnMarker(destination);
            BeginNavigationLock();
            PlayPrepAnimTrigger();
            controller.RequestState(EnemyStateId.Move);
        }

        private void CompleteTeleport(EnemyController controller)
        {
            DestroyActiveMarker();
            WarpToDestination(controller);
            FacePlayerFlat(controller);
            m_subPhase = TeleportSubPhase.None;
            controller.Runtime.IsTeleportPhase = false;
            m_unseenAccumulated = 0f;
            m_lastTeleportTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            RestoreNavigationDriving();
        }

        private void WarpToDestination(EnemyController controller)
        {
            Vector3 warpPosition = m_destination;
            controller.transform.position = warpPosition;
            if (m_agent != null && m_agent.enabled)
            {
                if (NavMesh.SamplePosition(warpPosition, out NavMeshHit hit, Mathf.Max(0.5f, m_navMeshSampleDistance), NavMesh.AllAreas))
                {
                    warpPosition = hit.position;
                    controller.transform.position = warpPosition;
                }

                m_agent.Warp(warpPosition);
            }
        }

        private void FacePlayerFlat(EnemyController controller)
        {
            if (!controller.HasTarget())
            {
                return;
            }

            Vector3 toTarget = controller.GetTarget().position - controller.transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            controller.transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        }

        private void BeginNavigationLock()
        {
            if (m_agent == null)
            {
                return;
            }

            m_controller.Runtime.StoredNavMeshAgentUpdatePosition = m_agent.updatePosition;
            m_controller.Runtime.StoredNavMeshAgentUpdateRotation = m_agent.updateRotation;
            m_agent.updatePosition = false;
            m_agent.updateRotation = false;
            EnemyNavMeshGuards.SetStopped(m_agent, true);
            EnemyNavMeshGuards.ResetPath(m_agent);
        }

        private void RestoreNavigationDriving()
        {
            if (m_agent == null)
            {
                return;
            }

            m_agent.updatePosition = m_controller.Runtime.StoredNavMeshAgentUpdatePosition;
            m_agent.updateRotation = m_controller.Runtime.StoredNavMeshAgentUpdateRotation;
            EnemyNavMeshGuards.SetStopped(m_agent, false);
        }

        private void PlayPrepAnimTrigger()
        {
            Animator animator = m_controller.GetComponent<Animator>();
            if (animator == null || string.IsNullOrEmpty(m_prepAnimTrigger))
            {
                return;
            }

            animator.SetTrigger(m_prepAnimTriggerHash);
        }

        private void SpawnMarker(Vector3 destination)
        {
            DestroyActiveMarker();
            if (m_markerPrefab == null)
            {
                return;
            }

            EliteTeleportMarker marker = Instantiate(m_markerPrefab, destination, Quaternion.identity);
            marker.Initialize(this, m_cancelHitCount);
            m_activeMarker = marker;
        }

        private void DestroyActiveMarker()
        {
            if (m_activeMarker == null)
            {
                return;
            }

            Destroy(m_activeMarker.gameObject);
            m_activeMarker = null;
        }

        private bool TryPickTeleportDestination(EnemyController controller, out Vector3 destination)
        {
            destination = Vector3.zero;
            Transform target = controller.GetTarget();
            if (target == null)
            {
                return false;
            }

            Vector3 playerPosition = target.position;
            float rangeXZ = Mathf.Max(0.1f, m_rangeXZ);
            float rangeY = Mathf.Max(0f, m_rangeY);
            float sampleDistance = Mathf.Max(0.2f, m_navMeshSampleDistance);
            float minDistance = Mathf.Max(0f, m_minDistanceFromPlayer);
            int attempts = Mathf.Max(1, m_maxSampleAttempts);

            for (int i = 0; i < attempts; i++)
            {
                Vector2 offsetXZ = Random.insideUnitCircle * rangeXZ;
                float offsetY = rangeY <= 0.0001f ? 0f : Random.Range(-rangeY, rangeY);
                Vector3 candidate = playerPosition + new Vector3(offsetXZ.x, offsetY, offsetXZ.y);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
                {
                    continue;
                }

                Vector3 sampled = hit.position;
                if (!IsInsideCylinder(sampled, playerPosition, rangeXZ, rangeY))
                {
                    continue;
                }

                if (minDistance > 0.0001f)
                {
                    float flatDistance = GetHorizontalDistance(sampled, playerPosition);
                    if (flatDistance < minDistance)
                    {
                        continue;
                    }
                }

                destination = sampled;
                return true;
            }

            return false;
        }

        private static bool IsInsideCylinder(Vector3 point, Vector3 center, float rangeXZ, float rangeY)
        {
            float flatDistance = GetHorizontalDistance(point, center);
            if (flatDistance > rangeXZ)
            {
                return false;
            }

            if (rangeY > 0.0001f && Mathf.Abs(point.y - center.y) > rangeY)
            {
                return false;
            }

            return true;
        }

        private static float GetHorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void OnDrawGizmosSelected()
        {
            if (!m_drawDebugGizmos)
            {
                return;
            }

            Transform target = null;
            if (m_controller != null && m_controller.HasTarget())
            {
                target = m_controller.GetTarget();
            }
            else if (PlayerController.Instance != null)
            {
                target = PlayerController.Instance.transform;
            }

            if (target == null)
            {
                return;
            }

            Vector3 center = target.position;
            float rangeXZ = Mathf.Max(0.1f, m_rangeXZ);
            float rangeY = Mathf.Max(0f, m_rangeY);
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
            DrawCylinderGizmo(center, rangeXZ, rangeY);

            if (m_subPhase != TeleportSubPhase.None)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawSphere(m_destination, 0.35f);
            }
        }

        private static void DrawCylinderGizmo(Vector3 center, float rangeXZ, float rangeY)
        {
            const int segments = 24;
            float yMin = center.y - rangeY;
            float yMax = center.y + rangeY;
            Vector3 prevBottom = center + new Vector3(rangeXZ, -rangeY, 0f);
            Vector3 prevTop = center + new Vector3(rangeXZ, rangeY, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * rangeXZ, 0f, Mathf.Sin(angle) * rangeXZ);
                Vector3 bottom = new Vector3(center.x + offset.x, yMin, center.z + offset.z);
                Vector3 top = new Vector3(center.x + offset.x, yMax, center.z + offset.z);
                Gizmos.DrawLine(prevBottom, bottom);
                Gizmos.DrawLine(prevTop, top);
                Gizmos.DrawLine(bottom, top);
                prevBottom = bottom;
                prevTop = top;
            }
        }
    }
}

