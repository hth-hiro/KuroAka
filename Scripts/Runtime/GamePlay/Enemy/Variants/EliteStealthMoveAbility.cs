using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    [RequireComponent(typeof(EnemyController))]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Damageable))]
    public sealed class EliteStealthMoveAbility : MonoBehaviour
    {
        private enum StealthSubPhase
        {
            None = 0,
            Stealth = 1,
            Exposed = 2,
            Charge = 3,
        }

        private const GameplayTimeDomain k_gameplayTimeDomain = GameplayTimeDomain.Enemy;

        [Header("Timing")]
        [SerializeField] private float m_stealthDurationSeconds = 2f;
        [SerializeField] private float m_exposeDurationSeconds = 0.5f;
        [SerializeField] private int m_totalExposeCount = 4;
        [SerializeField] private float m_sequenceCooldownSeconds = 10f;

        [Header("Trigger")]
        [SerializeField] private float m_triggerDistanceXZ = 5f;

        [Header("Stealth Move")]
        [Tooltip("플레이어 기준 좌우(X) 이동 반경. 타겟 없으면 적 forward/right 폴백.")]
        [SerializeField] private float m_localMoveRangeX = 4f;
        [Tooltip("플레이어 방향 기준 앞뒤(Z) 이동 반경. +Z는 플레이어 쪽.")]
        [SerializeField] private float m_localMoveRangeZ = 1f;
        [SerializeField] private float m_moveRetargetMinSeconds = 0.5f;
        [SerializeField] private float m_moveRetargetMaxSeconds = 1f;
        [SerializeField] private float m_stealthMoveSpeedMultiplier = 1.2f;
        [SerializeField] private float m_navMeshSampleDistance = 2f;
        [SerializeField] private int m_maxSampleAttempts = 8;

        [Header("Charge")]
        [SerializeField] private float m_chargeMaxDistance = 15f;
        [SerializeField] private float m_chargeSpeedMultiplier = 1.2f;
        [SerializeField] private float m_chargeDamage = 150f;

        [Header("Presentation")]
        [SerializeField] private GameObject m_bodyVisualRoot;
        [SerializeField] private GameObject m_stealthSoulVisual;
        [SerializeField] private ParticleSystem m_stealthSmokeVfx;
        [SerializeField] private string m_stealthAnimTrigger = string.Empty;
        [SerializeField] private string m_exposeAnimTrigger = string.Empty;
        [SerializeField] private string m_chargeAnimTrigger = string.Empty;

        [Header("Debug")]
        [SerializeField] private bool m_drawDebugGizmos;

        private EnemyController m_controller;
        private NavMeshAgent m_agent;
        private Damageable m_damageable;

        private int m_stealthAnimTriggerHash;
        private int m_exposeAnimTriggerHash;
        private int m_chargeAnimTriggerHash;

        private StealthSubPhase m_subPhase;
        private int m_completedExposeCount;
        private float m_phaseEndTime;
        private float m_nextRetargetTime;
        private float m_lastSequenceEndTime;
        private float m_baseAgentSpeed;
        private bool m_hasCachedAgentSpeed;
        private bool m_exposeAttackPerformed;

        public bool IsStealthSequenceActive
        {
            get
            {
                return m_subPhase != StealthSubPhase.None;
            }
        }

        private void Awake()
        {
            m_controller = GetComponent<EnemyController>();
            m_agent = GetComponent<NavMeshAgent>();
            m_damageable = GetComponent<Damageable>();
            m_stealthAnimTriggerHash = Animator.StringToHash(m_stealthAnimTrigger);
            m_exposeAnimTriggerHash = Animator.StringToHash(m_exposeAnimTrigger);
            m_chargeAnimTriggerHash = Animator.StringToHash(m_chargeAnimTrigger);
        }

        private void OnDisable()
        {
            ForceCleanup();
        }

        public void ResetForSpawn()
        {
            ForceCleanup();
            m_completedExposeCount = 0;
            m_exposeAttackPerformed = false;
            float spawnTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            m_lastSequenceEndTime = spawnTime - Mathf.Max(0.01f, m_sequenceCooldownSeconds);
        }

        public void ForceCleanup()
        {
            m_subPhase = StealthSubPhase.None;
            m_exposeAttackPerformed = false;
            if (m_controller != null && m_controller.Runtime != null)
            {
                m_controller.Runtime.IsStealthMovePhase = false;
            }

            SetInvulnerable(false);
            ApplyStealthPresentation(false);
            RestoreAgentSpeed();
            RestoreStealthNavigation();
        }

        public void TickChase(EnemyController controller)
        {
            if (m_subPhase != StealthSubPhase.None)
            {
                return;
            }

            if (!CanBeginSequence(controller))
            {
                return;
            }

            if (!IsTriggerConditionMet(controller))
            {
                return;
            }
        }

        public bool TryBeginSequence(EnemyController controller)
        {
            if (m_subPhase != StealthSubPhase.None)
            {
                return false;
            }

            if (!CanBeginSequence(controller))
            {
                return false;
            }

            if (!IsTriggerConditionMet(controller))
            {
                return false;
            }

            BeginSequence(controller);
            return true;
        }

        public bool TickStealthMove(EnemyController controller)
        {
            if (m_subPhase == StealthSubPhase.None)
            {
                return true;
            }

            if (m_subPhase == StealthSubPhase.Charge)
            {
                if (controller.Runtime.IsEliteChargeDashPhase)
                {
                    return false;
                }

                CompleteSequence(controller);
                return true;
            }

            float now = GameplayTime.GetTime(k_gameplayTimeDomain);
            if (m_subPhase == StealthSubPhase.Stealth)
            {
                TickStealthMovement(now);
                if (now < m_phaseEndTime)
                {
                    return false;
                }

                EnterExposed(controller);
                return false;
            }

            if (m_subPhase == StealthSubPhase.Exposed)
            {
                if (!m_exposeAttackPerformed)
                {
                    PerformExposeAction(controller);
                    m_exposeAttackPerformed = true;
                }

                if (now < m_phaseEndTime)
                {
                    return false;
                }

                m_completedExposeCount++;
                if (m_completedExposeCount >= Mathf.Max(1, m_totalExposeCount))
                {
                    BeginCharge(controller);
                    return false;
                }

                EnterStealth(controller);
                return false;
            }

            return false;
        }

        public void NotifyEliteChargeDashCompleted(EnemyController controller)
        {
            if (m_subPhase != StealthSubPhase.Charge)
            {
                return;
            }

            CompleteSequence(controller);
        }

        private bool CanBeginSequence(EnemyController controller)
        {
            if (!isActiveAndEnabled)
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

            float cooldown = Mathf.Max(0.01f, m_sequenceCooldownSeconds);
            return GameplayTime.GetTime(k_gameplayTimeDomain) >= m_lastSequenceEndTime + cooldown;
        }

        private bool IsTriggerConditionMet(EnemyController controller)
        {
            if (controller.IsDamagedThisFrame())
            {
                return true;
            }

            float triggerDistance = Mathf.Max(0.1f, m_triggerDistanceXZ);
            return GetHorizontalDistanceToTarget(controller) <= triggerDistance;
        }

        private void BeginSequence(EnemyController controller)
        {
            m_completedExposeCount = 0;
            m_exposeAttackPerformed = false;
            controller.Runtime.IsStealthMovePhase = true;
            controller.RequestState(EnemyStateId.Move);
            EnterStealth(controller);
        }

        private void EnterStealth(EnemyController controller)
        {
            m_subPhase = StealthSubPhase.Stealth;
            m_exposeAttackPerformed = false;
            float duration = Mathf.Max(0f, m_stealthDurationSeconds);
            m_phaseEndTime = GameplayTime.GetTime(k_gameplayTimeDomain) + duration;
            ScheduleNextRetarget();
            SetInvulnerable(true);
            ApplyStealthPresentation(true);
            BeginStealthNavigation(controller);
            PlayAnimTrigger(m_stealthAnimTriggerHash, m_stealthAnimTrigger);
        }

        private void EnterExposed(EnemyController controller)
        {
            m_subPhase = StealthSubPhase.Exposed;
            m_exposeAttackPerformed = false;
            float duration = Mathf.Max(0f, m_exposeDurationSeconds);
            m_phaseEndTime = GameplayTime.GetTime(k_gameplayTimeDomain) + duration;
            SetInvulnerable(false);
            ApplyStealthPresentation(false);
            RestoreStealthNavigation();
            FaceTargetFlat(controller);
            PlayAnimTrigger(m_exposeAnimTriggerHash, m_exposeAnimTrigger);
        }

        private void PerformExposeAction(EnemyController controller)
        {
            int finalExposeIndex = Mathf.Max(1, m_totalExposeCount) - 1;
            if (m_completedExposeCount < finalExposeIndex)
            {
                controller.TryPerformVanillaMeleeAttack();
                return;
            }

            FaceTargetFlat(controller);
        }

        private void BeginCharge(EnemyController controller)
        {
            m_subPhase = StealthSubPhase.Charge;
            SetInvulnerable(false);
            ApplyStealthPresentation(false);
            RestoreStealthNavigation();
            FaceTargetFlat(controller);
            PlayAnimTrigger(m_chargeAnimTriggerHash, m_chargeAnimTrigger);

            if (!controller.HasTarget())
            {
                CompleteSequence(controller);
                return;
            }

            Vector3 toTarget = controller.GetTarget().position - controller.transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                CompleteSequence(controller);
                return;
            }

            float baseDashSpeed = GetBaseMeleeDashSpeed(controller);
            float chargeSpeed = baseDashSpeed * Mathf.Max(0.01f, m_chargeSpeedMultiplier);
            controller.Runtime.IsStealthMovePhase = false;
            bool chargeStarted = controller.TryBeginEliteChargeDash(
                toTarget.normalized,
                Mathf.Max(0.1f, m_chargeMaxDistance),
                chargeSpeed,
                Mathf.Max(0f, m_chargeDamage));
            if (!chargeStarted)
            {
                CompleteSequence(controller);
            }
        }

        private void CompleteSequence(EnemyController controller)
        {
            m_subPhase = StealthSubPhase.None;
            m_completedExposeCount = 0;
            m_exposeAttackPerformed = false;
            controller.Runtime.IsStealthMovePhase = false;
            m_lastSequenceEndTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            SetInvulnerable(false);
            ApplyStealthPresentation(false);
            RestoreAgentSpeed();
            RestoreStealthNavigation();
        }

        private void TickStealthMovement(float now)
        {
            if (now < m_nextRetargetTime)
            {
                return;
            }

            if (!TryPickStealthDestination(out Vector3 destination))
            {
                ScheduleNextRetarget();
                return;
            }

            m_agent.SetDestination(destination);
            ScheduleNextRetarget();
        }

        private void ScheduleNextRetarget()
        {
            float minSeconds = Mathf.Max(0.05f, m_moveRetargetMinSeconds);
            float maxSeconds = Mathf.Max(minSeconds, m_moveRetargetMaxSeconds);
            float wait = Random.Range(minSeconds, maxSeconds);
            m_nextRetargetTime = GameplayTime.GetTime(k_gameplayTimeDomain) + wait;
        }

        private bool TryGetPlayerRelativeMoveBasis(out Vector3 rightX, out Vector3 forwardZ)
        {
            const float kMinFlatDistanceSqr = 0.0001f;
            Vector3 origin = transform.position;

            if (m_controller != null && m_controller.HasTarget())
            {
                Vector3 toPlayer = m_controller.GetTarget().position - origin;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > kMinFlatDistanceSqr)
                {
                    forwardZ = toPlayer.normalized;
                    rightX = Vector3.Cross(Vector3.up, forwardZ).normalized;
                    if (rightX.sqrMagnitude > kMinFlatDistanceSqr)
                    {
                        return true;
                    }
                }
            }

            Vector3 fallbackForward = transform.forward;
            fallbackForward.y = 0f;
            if (fallbackForward.sqrMagnitude <= kMinFlatDistanceSqr)
            {
                fallbackForward = Vector3.forward;
            }
            else
            {
                fallbackForward.Normalize();
            }

            forwardZ = fallbackForward;
            rightX = Vector3.Cross(Vector3.up, forwardZ).normalized;
            return true;
        }

        private bool TryPickStealthDestination(out Vector3 destination)
        {
            destination = Vector3.zero;
            float rangeX = Mathf.Max(0.1f, m_localMoveRangeX);
            float rangeZ = Mathf.Max(0.1f, m_localMoveRangeZ);
            float sampleDistance = Mathf.Max(0.2f, m_navMeshSampleDistance);
            int attempts = Mathf.Max(1, m_maxSampleAttempts);
            Vector3 origin = transform.position;
            const float kRangeEpsilon = 0.05f;

            if (!TryGetPlayerRelativeMoveBasis(out Vector3 rightX, out Vector3 forwardZ))
            {
                return false;
            }

            for (int i = 0; i < attempts; i++)
            {
                float localX = Random.Range(-rangeX, rangeX);
                float localZ = Random.Range(-rangeZ, rangeZ);
                Vector3 worldCandidate = origin + rightX * localX + forwardZ * localZ;
                if (!NavMesh.SamplePosition(worldCandidate, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
                {
                    continue;
                }

                Vector3 sampled = hit.position;
                Vector3 offset = sampled - origin;
                float sampledX = Vector3.Dot(offset, rightX);
                float sampledZ = Vector3.Dot(offset, forwardZ);
                if (Mathf.Abs(sampledX) > rangeX + kRangeEpsilon || Mathf.Abs(sampledZ) > rangeZ + kRangeEpsilon)
                {
                    continue;
                }

                destination = sampled;
                return true;
            }

            return false;
        }

        private void BeginStealthNavigation(EnemyController controller)
        {
            if (m_agent == null)
            {
                return;
            }

            CacheAgentSpeedIfNeeded();
            m_agent.updatePosition = true;
            m_agent.updateRotation = true;
            EnemyNavMeshGuards.SetStopped(m_agent, false);
            float chaseMultiplier = Mathf.Max(0.01f, controller.Config.ChaseSpeedMultiplier);
            m_agent.speed = Mathf.Max(0.01f, m_baseAgentSpeed * chaseMultiplier * Mathf.Max(0.01f, m_stealthMoveSpeedMultiplier));
        }

        private void RestoreStealthNavigation()
        {
            if (m_agent == null)
            {
                return;
            }

            EnemyNavMeshGuards.SetStopped(m_agent, true);
            EnemyNavMeshGuards.ResetPath(m_agent);
        }

        private void CacheAgentSpeedIfNeeded()
        {
            if (m_hasCachedAgentSpeed)
            {
                return;
            }

            m_baseAgentSpeed = Mathf.Max(0.01f, m_controller.Config.MoveSpeed);
            m_hasCachedAgentSpeed = true;
        }

        private void RestoreAgentSpeed()
        {
            if (m_agent == null || !m_hasCachedAgentSpeed)
            {
                return;
            }

            m_agent.speed = m_baseAgentSpeed;
        }

        private void SetInvulnerable(bool invulnerable)
        {
            if (m_damageable == null)
            {
                return;
            }

            m_damageable.SetInvulnerable(invulnerable);
        }

        private void ApplyStealthPresentation(bool isStealth)
        {
            if (m_bodyVisualRoot != null)
            {
                m_bodyVisualRoot.SetActive(!isStealth);
            }

            if (m_stealthSoulVisual != null)
            {
                m_stealthSoulVisual.SetActive(isStealth);
            }

            if (m_stealthSmokeVfx == null)
            {
                return;
            }

            if (isStealth)
            {
                m_stealthSmokeVfx.Play();
            }
            else
            {
                m_stealthSmokeVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void FaceTargetFlat(EnemyController controller)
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

        private static float GetBaseMeleeDashSpeed(EnemyController controller)
        {
            float duration = Mathf.Max(0.05f, controller.Config.MeleeDashDuration);
            return Mathf.Max(0.01f, controller.Config.MeleeDashDistance / duration);
        }

        private float GetHorizontalDistanceToTarget(EnemyController controller)
        {
            if (!controller.HasTarget())
            {
                return float.PositiveInfinity;
            }

            Transform target = controller.GetTarget();
            float dx = target.position.x - controller.transform.position.x;
            float dz = target.position.z - controller.transform.position.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void PlayAnimTrigger(int triggerHash, string triggerName)
        {
            if (m_controller == null || string.IsNullOrEmpty(triggerName))
            {
                return;
            }

            Animator animator = m_controller.GetComponent<Animator>();
            if (animator == null)
            {
                return;
            }

            animator.SetTrigger(triggerHash);
        }

        private void OnDrawGizmosSelected()
        {
            if (!m_drawDebugGizmos)
            {
                return;
            }

            if (m_controller == null)
            {
                m_controller = GetComponent<EnemyController>();
            }

            float rangeX = Mathf.Max(0.1f, m_localMoveRangeX);
            float rangeZ = Mathf.Max(0.1f, m_localMoveRangeZ);
            Vector3 center = transform.position;

            if (!TryGetPlayerRelativeMoveBasis(out Vector3 rightX, out Vector3 forwardZ))
            {
                return;
            }

            Vector3 right = rightX * rangeX;
            Vector3 forward = forwardZ * rangeZ;

            Gizmos.color = new Color(0.9f, 0.5f, 0.1f, 0.35f);
            Vector3 cornerA = center - right - forward;
            Vector3 cornerB = center + right - forward;
            Vector3 cornerC = center + right + forward;
            Vector3 cornerD = center - right + forward;
            Gizmos.DrawLine(cornerA, cornerB);
            Gizmos.DrawLine(cornerB, cornerC);
            Gizmos.DrawLine(cornerC, cornerD);
            Gizmos.DrawLine(cornerD, cornerA);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(center, center + forwardZ * Mathf.Max(rangeZ, 0.5f));
        }
    }
}

