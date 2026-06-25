using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Damageable))]
    [RequireComponent(typeof(Health))]
    public class EnemyController : MonoBehaviour
    {
        private static class AnimParams
        {
            public static readonly int s_state = Animator.StringToHash("State");
            public static readonly int s_speed = Animator.StringToHash("Speed");
            public static readonly int s_attack = Animator.StringToHash("Attack");
            public static readonly int s_dead = Animator.StringToHash("Dead");
            public static readonly int s_enemyType = Animator.StringToHash("EnemyType");
        }

        private const int k_attackOverlapMax = 24;
        private const float k_bossChargePlayerStandoff = 1.25f;
        private const GameplayTimeDomain k_gameplayTimeDomain = GameplayTimeDomain.Enemy;
        private static readonly List<EnemyController> s_activeEnemies = new List<EnemyController>(64);
        [SerializeField] private EnemyConfig m_config = new();
        [SerializeField] private NavMeshAgent m_agent;
        [SerializeField] private Animator m_animator;
        [SerializeField] private Transform m_patrolAnchorOverride;
        [SerializeField] private Transform m_targetOverride;
        [SerializeField] private Transform m_attackHitOrigin;
        [SerializeField] private Vector3 m_attackHitHalfExtents = new Vector3(0.7f, 0.6f, 0.8f);
        [SerializeField] private float m_deadReturnDelay = 1.25f;
        [SerializeField] private bool m_drawDebugGizmos;
        [SerializeField] private bool m_drawVisionCones = true;
        [SerializeField] [Range(8, 64)] private int m_visionArcSegments = 24;
        private readonly Collider[] m_attackOverlapBuffer = new Collider[k_attackOverlapMax];
        private readonly RaycastHit[] m_dashObstacleSweepHits = new RaycastHit[12];
        private readonly RaycastHit[] m_dashTargetSweepHits = new RaycastHit[12];
        private StateMachine<EnemyContext> m_stateMachine;
        private EnemyRuntimeState m_runtime;
        private EnemyContext m_ctx;
        private float m_deadReturnAt;
        private float m_nextTargetRefreshTime;
        private Transform m_stealthCacheOwner;
        private PlayerStealthVisibility m_playerStealthVisibility;
        private BossOrchestrator m_bossOrchestrator;
        private BossPatternSelector m_bossPatternSelector;
        private BossSummonPattern m_bossSummonPattern;
        private EliteEnemyModifier m_eliteModifier;
        private EnemyAttackPatternBinder m_attackPatternBinder;
        private PassiveStackReceiver m_passiveStackReceiver;
        public EnemyConfig Config => m_config;
        public bool IsPassiveNeutralized => m_passiveStackReceiver != null && m_passiveStackReceiver.IsNeutralized;
        public EnemyRuntimeState Runtime => m_runtime;
        public EnemyStateId CurrentStateId => (EnemyStateId)m_stateMachine.CurrentId;
        public bool IsDead => !m_ctx.Damageable.IsAlive;
        public event System.Action<float> OnBossFinaleShieldChanged;
        private void Awake()
        {
            m_agent = GetComponent<NavMeshAgent>();
            Damageable damageable = GetComponent<Damageable>();
            Health health = GetComponent<Health>();
            m_runtime = new EnemyRuntimeState();
            m_ctx = new EnemyContext(this, m_agent, m_animator, damageable, health, m_config, m_runtime);
            m_stateMachine = new StateMachine<EnemyContext>(m_ctx);
            RegisterStates();
            m_bossOrchestrator = GetComponent<BossOrchestrator>();
            m_bossPatternSelector = GetComponent<BossPatternSelector>();
            m_eliteModifier = GetComponent<EliteEnemyModifier>();
            m_attackPatternBinder = GetComponent<EnemyAttackPatternBinder>();
            m_passiveStackReceiver = GetComponent<PassiveStackReceiver>();
        }

        private void Start()
        {
            if (m_stateMachine.CurrentId >= 0)
            {
                return;
            }
            ResetForSpawn();
            m_stateMachine.Start(GetSpawnStateId());
        }

        private void OnEnable()
        {
            Damageable.OnDamageApplied += HandleDamageApplied;
            m_nextTargetRefreshTime = 0f;
            RegisterActiveEnemy();
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
            UnregisterActiveEnemy();
        }

        private void Update()
        {
            if (!m_ctx.Damageable.IsAlive)
            {
                if (!m_stateMachine.IsIn(EnemyStateId.Dead))
                {
                    ForceState(EnemyStateId.Dead);
                }
                m_stateMachine.Update();
                return;
            }
            TryRefreshAutoTarget();
            if (IsPassiveNeutralized)
            {
                EnemyNavMeshGuards.SetStopped(m_agent, true);
                EnemyNavMeshGuards.ResetPath(m_agent);
            }
            m_runtime.StateElapsed += GameplayTime.GetDeltaTime(k_gameplayTimeDomain);
            m_stateMachine.Update();
            m_runtime.IsDamagedThisFrame = false;
            UpdateAnimatorSpeed();
        }

        public void ResetForSpawn()
        {
            Vector3 anchor = m_patrolAnchorOverride != null ? m_patrolAnchorOverride.position : transform.position;
            m_runtime.ResetForSpawn(anchor);
            m_stealthCacheOwner = null;
            m_playerStealthVisibility = null;
            float spawnTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            m_runtime.LastAttackTime = spawnTime - Mathf.Max(0.01f, m_config.AttackCooldown);
            m_runtime.LastDashTime = spawnTime - Mathf.Max(0.01f, m_config.MeleeDashCooldown);
            m_deadReturnAt = 0f;
            m_agent.enabled = true;
            float search = Mathf.Max(0.5f, m_config.NavMeshSnapSearchDistance);
            bool placed = TryPlaceAgentOnNavMesh(search);
            if (placed)
            {
                EnemyNavMeshGuards.SetStopped(m_agent, false);
                m_agent.speed = Mathf.Max(0.01f, m_config.MoveSpeed);
                m_agent.stoppingDistance = Mathf.Max(0f, m_config.StoppingDistance);
            }
            else
            {
                m_agent.enabled = false;
                KuLogger.LogWarning($"[Enemy] NavMesh not found near '{name}' at {transform.position}. NavMeshAgent disabled.");
            }
            ApplyAnimatorIdentityParameters();
            SetEnemyHitZoneCollidersEnabled(true);
            if (m_bossOrchestrator != null)
            {
                m_bossOrchestrator.ResetForSpawn();
            }
            if (m_bossPatternSelector != null)
            {
                m_bossPatternSelector.ResetForSpawn();
            }
            if (m_eliteModifier != null)
            {
                m_eliteModifier.ResetForSpawn();
            }
            if (m_passiveStackReceiver != null)
            {
                m_passiveStackReceiver.ResetForSpawn();
            }
        }

        private bool TryPlaceAgentOnNavMesh(float searchRadius)
        {
            Vector3 origin = transform.position;
            if (!NavMesh.SamplePosition(origin, out NavMeshHit hit, searchRadius, NavMesh.AllAreas))
            {
                return false;
            }
            transform.position = hit.position;
            m_agent.Warp(hit.position);
            return m_agent.isOnNavMesh;
        }

        public EnemyStateId GetSpawnStateId()
        {
            if (m_bossOrchestrator != null)
            {
                return EnemyStateId.Idle;
            }
            if (m_eliteModifier != null)
            {
                return m_eliteModifier.GetSpawnStateId();
            }
            return EnemyStateId.Idle;
        }

        public bool BlocksComeback()
        {
            if (m_bossOrchestrator != null)
            {
                return true;
            }
            return m_eliteModifier != null && m_eliteModifier.BlocksComeback();
        }

        public bool ShouldSkipRangedChaseDuration()
        {
            return m_eliteModifier != null && m_eliteModifier.ShouldSkipRangedChaseDuration();
        }

        public bool ShouldForceEliteChase()
        {
            if (m_eliteModifier == null)
            {
                return false;
            }
            return m_eliteModifier.ShouldForceEliteChase(this);
        }

        public void RequestState(EnemyStateId nextState)
        {
            nextState = ResolveBlockedComebackState(nextState);
            m_stateMachine.TransitionTo(nextState);
        }

        public void ForceState(EnemyStateId nextState)
        {
            m_runtime.StateElapsed = 0f;
            nextState = ResolveBlockedComebackState(nextState);
            m_stateMachine.ForceTransition(nextState);
        }

        private EnemyStateId ResolveBlockedComebackState(EnemyStateId nextState)
        {
            if (nextState == EnemyStateId.Comeback && BlocksComeback())
            {
                return EnemyStateId.Chase;
            }
            return nextState;
        }

        public void OnStateEnter(EnemyStateId stateId)
        {
            m_runtime.StateElapsed = 0f;
            SetAnimatorState(stateId);
            if (stateId == EnemyStateId.Dead)
            {
                m_runtime.IsMeleeDashMovingPhase = false;
                m_runtime.IsTeleportPhase = false;
                m_runtime.IsStealthMovePhase = false;
                m_runtime.IsEliteChargeDashPhase = false;
                m_runtime.IsBossMovePhase = false;
                m_runtime.IsBossOffNavMeshMovePhase = false;
                m_runtime.IsPostDashFalling = false;
                if (m_bossPatternSelector != null)
                {
                    m_bossPatternSelector.CancelActivePattern();
                }
                if (m_eliteModifier != null)
                {
                    m_eliteModifier.ForceCleanupTeleport();
                    m_eliteModifier.ForceCleanupStealthMove();
                }
                RestoreNavMeshAgentDrivingDefaults();
                EnemyNavMeshGuards.SetStopped(m_agent, true);
                EnemyNavMeshGuards.ResetPath(m_agent);
                m_runtime.IsDeadHandled = true;
                m_deadReturnAt = GameplayTime.GetTime(k_gameplayTimeDomain) + Mathf.Max(0.05f, m_deadReturnDelay);
                SetEnemyHitZoneCollidersEnabled(false);
                if (m_animator != null)
                {
                    m_animator.SetTrigger(AnimParams.s_dead);
                }
            }
            else if (stateId == EnemyStateId.Chase || stateId == EnemyStateId.Attack)
            {
                TryBroadcastCombatAlertOnEngage();
            }
            else if (stateId == EnemyStateId.Groggy)
            {
                m_runtime.IsAttackInProgress = false;
                m_runtime.IsBossMovePhase = false;
                EnemyNavMeshGuards.SetStopped(m_agent, true);
                EnemyNavMeshGuards.ResetPath(m_agent);
            }
            else if (stateId == EnemyStateId.Idle
                || stateId == EnemyStateId.Patrol
                || stateId == EnemyStateId.Comeback)
            {
                m_runtime.HasBroadcastCombatAlert = false;
            }
            LogBossFsmStateEnter(stateId);
        }

        public bool CanTransitionTo(EnemyStateId nextState)
        {
            if (m_stateMachine.IsIn(EnemyStateId.Dead))
            {
                return false;
            }
            return true;
        }

        public bool HasTarget()
        {
            return m_runtime.Target != null && m_runtime.Target.gameObject.activeInHierarchy;
        }

        public Vector3 GetPatrolAnchor()
        {
            return m_runtime.PatrolAnchor;
        }

        public Transform GetTarget()
        {
            return m_runtime.Target;
        }

        public bool IsBossMode()
        {
            return m_bossOrchestrator != null && m_bossPatternSelector != null;
        }

        public float GetHorizontalDistanceToTarget()
        {
            return GetHorizontalDistanceToTarget(m_runtime.Target);
        }

        public float GetHealthRatio01()
        {
            Health health = GetComponent<Health>();
            if (health == null || health.MaxHealth <= 0f)
            {
                return 1f;
            }
            return Mathf.Clamp01(health.CurrentHealth / health.MaxHealth);
        }

        public Vector3 GetBossChargeStopPositionNearTarget(float standoffDistance)
        {
            if (!HasTarget())
            {
                return transform.position;
            }
            float standoff = Mathf.Max(0.1f, standoffDistance);
            Vector3 targetPosition = m_runtime.Target.position;
            Vector3 awayFromTarget = transform.position - targetPosition;
            awayFromTarget.y = 0f;
            if (awayFromTarget.sqrMagnitude <= 0.0001f)
            {
                awayFromTarget = -GetFlatDirectionToTarget();
            }
            awayFromTarget.Normalize();
            return targetPosition + awayFromTarget * standoff;
        }

        public bool IsPlayerAboveBoss(float minHeightDelta = 0f)
        {
            if (!HasTarget())
            {
                return false;
            }
            float playerFloorY = GetNavMeshFloorHeightY(m_runtime.Target.position);
            float bossFloorY = GetNavMeshFloorHeightY(transform.position);
            return (playerFloorY - bossFloorY) > Mathf.Max(0f, minHeightDelta);
        }

        public bool IsPlayerBelowBoss(float minHeightDelta = 0f)
        {
            if (!HasTarget())
            {
                return false;
            }
            float bossFloorY = GetNavMeshFloorHeightY(transform.position);
            float playerFloorY = GetNavMeshFloorHeightY(m_runtime.Target.position);
            return (bossFloorY - playerFloorY) > Mathf.Max(0f, minHeightDelta);
        }

        public bool IsSameFloorAsTarget(float heightTolerance)
        {
            if (!HasTarget())
            {
                return false;
            }
            float bossFloorY = GetNavMeshFloorHeightY(transform.position);
            float playerFloorY = GetNavMeshFloorHeightY(m_runtime.Target.position);
            return Mathf.Abs(bossFloorY - playerFloorY) <= Mathf.Max(0f, heightTolerance);
        }

        public bool IsPlayerInCrowdControl()
        {
            if (!HasTarget())
            {
                return false;
            }
            PlayerController playerController = m_runtime.Target.GetComponentInParent<PlayerController>();
            if (playerController == null)
            {
                return false;
            }
            return playerController.IsInBossHitReact();
        }

        public bool IsBossGroggy()
        {
            return GameplayTime.GetTime(k_gameplayTimeDomain) < m_runtime.BossGroggyEndTime;
        }

        public bool IsInBossGroggyState()
        {
            return m_stateMachine.IsIn(EnemyStateId.Groggy);
        }

        public bool ShouldBlockBossCombatLogic()
        {
            if (!IsBossMode())
            {
                return false;
            }
            if (IsBossCloneFinalePatternActive())
            {
                return false;
            }
            return IsInBossGroggyState() || IsBossGroggy();
        }

        public bool ShouldBlockBossPatternSelection()
        {
            if (!IsBossMode())
            {
                return false;
            }
            if (IsBossCloneFinalePatternActive())
            {
                return true;
            }
            return IsInBossGroggyState()
                || IsBossGroggy()
                || IsBossFinaleUntargetable()
                || IsBossFinaleExecutionReady();
        }

        public bool IsBossCloneFinalePatternActive()
        {
            return IsBossMode()
                && m_bossPatternSelector != null
                && m_bossPatternSelector.IsActiveCloneFinalePattern;
        }

        public bool TryEnterBossGroggyStateIfNeeded()
        {
            if (!IsBossMode() || !IsBossGroggy())
            {
                return false;
            }
            if (IsInBossGroggyState())
            {
                return true;
            }
            ForceState(EnemyStateId.Groggy);
            return true;
        }

        public void ApplyBossGroggy(float durationSeconds)
        {
            float duration = Mathf.Max(0f, durationSeconds);
            float endTime = GameplayTime.GetTime(k_gameplayTimeDomain) + duration;
            if (endTime > m_runtime.BossGroggyEndTime)
            {
                m_runtime.BossGroggyEndTime = endTime;
            }
            if (!IsBossMode())
            {
                return;
            }
            if (m_bossPatternSelector != null && !m_bossPatternSelector.IsActiveCloneFinalePattern)
            {
                m_bossPatternSelector.CancelActivePatternWithCooldown();
            }
            KuLogger.Log($"[Boss] ApplyGroggy | duration={duration:F2}s");
            ForceState(EnemyStateId.Groggy);
        }

        public void RequestBossCombatIdle()
        {
            if (IsBossMode())
            {
                RequestState(EnemyStateId.Idle);
                return;
            }
            RequestState(EnemyStateId.Chase);
        }

        public bool ShouldBossLeaveChaseForCombatIdle()
        {
            if (!IsBossMode() || !HasTarget())
            {
                return false;
            }
            float interval = 0.25f;
            if (m_bossPatternSelector != null)
            {
                interval = m_bossPatternSelector.ChaseCombatIdleIntervalSeconds;
            }
            return m_runtime.StateElapsed >= interval;
        }

        public bool IsBossFinaleUntargetable()
        {
            return m_runtime.IsBossFinaleUntargetable;
        }

        public bool IsBossFinaleExecutionReady()
        {
            return m_runtime.IsBossFinaleExecutionReady;
        }

        public void SetBossFinaleUntargetable(bool isUntargetable)
        {
            m_runtime.IsBossFinaleUntargetable = isUntargetable;
        }

        public void SetBossFinaleExecutionReady(bool isExecutionReady)
        {
            m_runtime.IsBossFinaleExecutionReady = isExecutionReady;
        }

        public bool TryConsumeBossFinaleExecution()
        {
            if (!m_runtime.IsBossFinaleExecutionReady)
            {
                return false;
            }
            m_runtime.IsBossFinaleExecutionReady = false;
            m_runtime.IsBossFinaleUntargetable = false;
            Health health = GetComponent<Health>();
            if (health == null || !health.IsAlive)
            {
                return false;
            }
            bool killed = health.ApplyDamage(health.CurrentHealth);
            if (killed)
            {
                StageStateService.TryNotifyBossDefeated(gameObject);
            }
            return killed;
        }

        public bool IsBossEnraged()
        {
            return m_runtime.IsBossEnraged;
        }

        public void SetBossEnraged(bool isEnraged)
        {
            m_runtime.IsBossEnraged = isEnraged;
        }

        public float BossFinaleAccumulatedShield => m_runtime.BossFinaleAccumulatedShield;
        public void AddBossFinaleShield(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }
            m_runtime.BossFinaleAccumulatedShield += amount;
            OnBossFinaleShieldChanged?.Invoke(m_runtime.BossFinaleAccumulatedShield);
        }

        public void ClearBossFinaleShield()
        {
            m_runtime.BossFinaleAccumulatedShield = 0f;
            OnBossFinaleShieldChanged?.Invoke(0f);
        }

        public void ApplyBossFinaleShieldAsHeal()
        {
            float shield = m_runtime.BossFinaleAccumulatedShield;
            if (shield <= 0f)
            {
                return;
            }
            Health health = GetComponent<Health>();
            if (health != null && health.IsAlive)
            {
                health.ApplyHeal(shield);
            }
            ClearBossFinaleShield();
        }

        public BossPatternSelector GetBossPatternSelector()
        {
            return m_bossPatternSelector;
        }

        public BossOrchestrator GetBossOrchestrator()
        {
            return m_bossOrchestrator;
        }

        public bool HasBossSummonedAddsAlive()
        {
            BossSummonPattern summonPattern = GetBossSummonPattern();
            if (summonPattern == null)
            {
                return false;
            }
            return summonPattern.HasAliveAdds();
        }

        public BossSummonPattern GetBossSummonPattern()
        {
            if (m_bossSummonPattern == null && m_bossPatternSelector != null)
            {
                m_bossSummonPattern = GetComponentInChildren<BossSummonPattern>(true);
            }
            return m_bossSummonPattern;
        }

        public bool TrySpawnBossAdd(GameObject prefab, Vector3 position, Quaternion rotation, out EnemyController spawnedEnemy)
        {
            spawnedEnemy = null;
            if (prefab == null)
            {
                return false;
            }
            GameObject instance = App.PoolManager.Get(prefab, position, rotation);
            if (instance == null)
            {
                return false;
            }
            spawnedEnemy = instance.GetComponentInChildren<EnemyController>();
            if (spawnedEnemy == null)
            {
                return false;
            }
            spawnedEnemy.ResetForSpawn();
            return true;
        }

        public bool TryBeginBossPatternFromChase()
        {
            if (!IsBossMode() || m_bossPatternSelector.HasActivePattern)
            {
                return false;
            }
            return m_bossPatternSelector.TrySelectAndBegin(this);
        }

        public bool IsBossPatternAttackActive()
        {
            return IsBossMode()
                && m_bossPatternSelector.HasActivePattern
                && !m_bossPatternSelector.IsActiveMovePattern;
        }

        public bool TickBossAttackPattern()
        {
            if (!IsBossPatternAttackActive())
            {
                return true;
            }
            return m_bossPatternSelector.TickBossAttackPattern(this);
        }

        public bool IsBossMovePatternActive()
        {
            return IsBossMode() && m_bossPatternSelector.IsActiveMovePattern;
        }

        public bool TickBossMovePattern()
        {
            if (!IsBossMovePatternActive())
            {
                return true;
            }
            return m_bossPatternSelector.TickBossMovePattern(this);
        }

        public void RequestBossAttackState()
        {
            ForceState(EnemyStateId.Attack);
        }

        public void RequestBossMoveState()
        {
            ForceState(EnemyStateId.Move);
        }

        public void SetBossInvulnerable(bool invulnerable)
        {
            m_ctx.Damageable.SetInvulnerable(invulnerable);
        }

        public bool TryWarpBossToPosition(Vector3 position)
        {
            if (m_runtime.IsBossOffNavMeshMovePhase)
            {
                SetBossOffNavMeshPosition(position);
                return true;
            }
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
                if (m_agent != null && m_agent.enabled && m_agent.isOnNavMesh)
                {
                    m_agent.Warp(hit.position);
                }
                return true;
            }
            transform.position = position;
            return true;
        }

        public void BeginBossOffNavMeshMove()
        {
            if (m_runtime.IsBossOffNavMeshMovePhase)
            {
                return;
            }
            m_runtime.IsBossOffNavMeshMovePhase = true;
            EnemyNavMeshGuards.SetStopped(m_agent, true);
            EnemyNavMeshGuards.ResetPath(m_agent);
            BeginMeleeDashNavigationLock();
        }

        public void SetBossOffNavMeshPosition(Vector3 worldPosition)
        {
            if (!m_runtime.IsBossOffNavMeshMovePhase)
            {
                return;
            }
            transform.position = worldPosition;
        }

        public void EndBossOffNavMeshMove()
        {
            if (!m_runtime.IsBossOffNavMeshMovePhase)
            {
                return;
            }
            m_runtime.IsBossOffNavMeshMovePhase = false;
            Vector3 current = transform.position;
            if (NavMesh.SamplePosition(current, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            {
                current = hit.position;
                transform.position = current;
                if (m_agent != null && m_agent.enabled)
                {
                    m_agent.Warp(current);
                }
            }
            RestoreNavMeshAgentDrivingDefaults();
            EnemyNavMeshGuards.SetStopped(m_agent, true);
            EnemyNavMeshGuards.ResetPath(m_agent);
        }

        public void EndBossOffNavMeshMoveIfActive()
        {
            if (m_runtime.IsBossOffNavMeshMovePhase)
            {
                EndBossOffNavMeshMove();
            }
        }

        public void FaceTargetFlat()
        {
            if (!HasTarget())
            {
                return;
            }
            FacePointFlat(m_runtime.Target.position);
        }

        public void FacePointFlat(Vector3 worldPosition)
        {
            Vector3 toPoint = worldPosition - transform.position;
            toPoint.y = 0f;
            if (toPoint.sqrMagnitude <= 0.0001f)
            {
                return;
            }
            transform.rotation = Quaternion.LookRotation(toPoint.normalized, Vector3.up);
        }

        public Vector3 GetFlatDirectionToTarget()
        {
            if (!HasTarget())
            {
                return transform.forward;
            }
            Vector3 toTarget = m_runtime.Target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                return transform.forward;
            }
            return toTarget.normalized;
        }

        public bool TryFireBossProjectile(
            float speed,
            float damage,
            float maxRange,
            Vector3 hitHalfExtents = default)
        {
            if (m_config.ProjectilePrefab == null || !HasTarget())
            {
                return false;
            }
            Transform spawnPoint = m_config.ProjectileSpawnPoint != null ? m_config.ProjectileSpawnPoint : transform;
            Vector3 spawnPosition = spawnPoint.position;
            Vector3 aimPosition = GetProjectileAimPosition();
            Vector3 toTarget = aimPosition - spawnPosition;
            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                toTarget = transform.forward;
            }
            float projectileSpeed = Mathf.Max(0.01f, speed);
            float lifetime = maxRange > 0f ? maxRange / projectileSpeed : m_config.ProjectileLifetime;
            Quaternion rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            GameObject projectileObject = App.PoolManager.Get(m_config.ProjectilePrefab, spawnPosition, rotation);
            EnemyProjectile projectile = projectileObject.GetComponent<EnemyProjectile>();
            if (projectile == null)
            {
                KuLogger.LogWarning("[Enemy] Projectile prefab requires EnemyProjectile component.");
                return false;
            }
            projectile.Launch(
                owner: gameObject,
                direction: toTarget.normalized,
                speed: projectileSpeed,
                damage: Mathf.Max(0f, damage),
                lifeTime: Mathf.Max(0.05f, lifetime),
                targetMask: m_config.TargetMask,
                hitHalfExtents: hitHalfExtents);
            return true;
        }

        public bool TryFireBossProjectileVolley(
            float speed,
            float damage,
            float maxRange,
            float spreadAngleDegrees,
            int projectileCount,
            BossPlayerHitReactionKind hitReaction = BossPlayerHitReactionKind.None,
            Vector3 hitHalfExtents = default)
        {
            if (m_config.ProjectilePrefab == null || !HasTarget() || projectileCount <= 0)
            {
                return false;
            }
            Transform spawnPoint = m_config.ProjectileSpawnPoint != null ? m_config.ProjectileSpawnPoint : transform;
            Vector3 spawnPosition = spawnPoint.position;
            Vector3 aimPosition = GetProjectileAimPosition();
            Vector3 toTarget = aimPosition - spawnPosition;
            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                toTarget = transform.forward;
            }
            Vector3 forward = toTarget.normalized;
            float projectileSpeed = Mathf.Max(0.01f, speed);
            float lifetime = maxRange > 0f ? maxRange / projectileSpeed : m_config.ProjectileLifetime;
            bool firedAny = false;
            for (int i = 0; i < projectileCount; i++)
            {
                float angle = GetVolleySpreadAngle(i, projectileCount, spreadAngleDegrees);
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * forward;
                Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
                GameObject projectileObject = App.PoolManager.Get(m_config.ProjectilePrefab, spawnPosition, rotation);
                EnemyProjectile projectile = projectileObject.GetComponent<EnemyProjectile>();
                if (projectile == null)
                {
                    KuLogger.LogWarning("[Enemy] Projectile prefab requires EnemyProjectile component.");
                    continue;
                }
                projectile.Launch(
                    owner: gameObject,
                    direction: direction,
                    speed: projectileSpeed,
                    damage: Mathf.Max(0f, damage),
                    lifeTime: Mathf.Max(0.05f, lifetime),
                    targetMask: m_config.TargetMask,
                    hitReaction: hitReaction,
                    hitHalfExtents: hitHalfExtents);
                firedAny = true;
            }
            return firedAny;
        }

        private static float GetVolleySpreadAngle(int index, int projectileCount, float spreadAngleDegrees)
        {
            if (projectileCount <= 1)
            {
                return 0f;
            }
            if (projectileCount == 3)
            {
                return (index - 1) * spreadAngleDegrees;
            }
            float halfSpan = spreadAngleDegrees * (projectileCount - 1) * 0.5f;
            float step = projectileCount > 1 ? spreadAngleDegrees : 0f;
            return -halfSpan + step * index;
        }

        public bool TryBeginBossChargeDash(
            Vector3 direction,
            float maxDistance,
            float speed,
            float damage,
            BossPlayerHitReactionKind hitReaction,
            Vector3 hitHalfExtents,
            float hitCenterHeight)
        {
            m_runtime.BossChargeHitReaction = hitReaction;
            m_runtime.BossChargeHitHalfExtents = hitHalfExtents;
            m_runtime.BossChargeHitCenterHeight = hitCenterHeight;
            bool started = TryBeginEliteChargeDash(direction, maxDistance, speed, damage);
            if (started)
            {
                RequestState(EnemyStateId.Move);
            }
            return started;
        }

        public bool TickBossChargeDashMovement()
        {
            if (!m_runtime.IsEliteChargeDashPhase)
            {
                return true;
            }
            return TickEliteChargeDashState();
        }

        public bool IsTargetInDetectRange()
        {
            return IsTargetInDetectRange(DetectVolumeMode.Default);
        }

        public bool IsTargetInDetectRange(DetectVolumeMode volumeMode)
        {
            if (!HasTarget())
            {
                return false;
            }
            RefreshStealthCacheIfNeeded();
            float detectRadius = Mathf.Max(0f, m_config.DetectRadius);
            if (IsPlayerPassivelyStealthed())
            {
                detectRadius *= Mathf.Clamp01(m_config.StealthPassiveDetectMultiplier);
                if (detectRadius <= 0.0001f)
                {
                    return false;
                }
            }
            float distance = volumeMode == DetectVolumeMode.Sphere
                ? Vector3.Distance(transform.position, m_runtime.Target.position)
                : GetDetectDistanceToTarget(m_runtime.Target);
            if (distance > detectRadius)
            {
                return false;
            }
            if (volumeMode == DetectVolumeMode.Default
                && !IsTargetWithinDetectHorizonCone(m_runtime.Target))
            {
                return false;
            }
            if (!m_config.RequireLineOfSight)
            {
                return true;
            }
            return HasLineOfSight(m_runtime.Target);
        }

        public bool ShouldUseIdleSphereDetect()
        {
            if (!m_config.EnableIdleSphereDetectWhenOnScreen)
            {
                return false;
            }
            if (!m_stateMachine.IsIn(EnemyStateId.Idle))
            {
                return false;
            }
            return IsSelfVisibleOnPlayerViewport();
        }

        public bool HasNearbyEngagedAlly()
        {
            if (!m_config.EnableAllyCombatAlert)
            {
                return false;
            }
            float radiusSqr = Mathf.Max(0f, m_config.AllyAlertRadius);
            radiusSqr *= radiusSqr;
            if (radiusSqr <= 0.0001f)
            {
                return false;
            }
            Vector3 position = transform.position;
            for (int i = 0; i < s_activeEnemies.Count; i++)
            {
                EnemyController ally = s_activeEnemies[i];
                if (!IsValidNearbyAlly(ally, position, radiusSqr))
                {
                    continue;
                }
                if (!ally.IsEngagedWithPlayer())
                {
                    continue;
                }
                if (m_config.AllyAlertRequiresLineOfSight && !HasLineOfSight(ally.transform))
                {
                    continue;
                }
                return true;
            }
            return false;
        }

        public bool IsEngagedWithPlayer()
        {
            if (IsDead)
            {
                return false;
            }
            if (m_stateMachine.IsIn(EnemyStateId.Chase))
            {
                return true;
            }
            if (m_stateMachine.IsIn(EnemyStateId.Attack))
            {
                return true;
            }
            if (m_stateMachine.IsIn(EnemyStateId.Move) && m_runtime.IsMeleeDashMovingPhase)
            {
                return true;
            }
            if (m_stateMachine.IsIn(EnemyStateId.Move) && m_runtime.IsTeleportPhase)
            {
                return true;
            }
            if (m_stateMachine.IsIn(EnemyStateId.Move) && m_runtime.IsStealthMovePhase)
            {
                return true;
            }
            if (m_stateMachine.IsIn(EnemyStateId.Move) && m_runtime.IsEliteChargeDashPhase)
            {
                return true;
            }
            return false;
        }

        public void EnterCombatFromAllyAlert()
        {
            if (!m_ctx.Damageable.IsAlive || m_stateMachine.IsIn(EnemyStateId.Dead))
            {
                return;
            }
            ForceAssignPlayerTarget();
            if (!HasTarget())
            {
                return;
            }
            if (!m_stateMachine.IsIn(EnemyStateId.Chase)
                && !m_stateMachine.IsIn(EnemyStateId.Idle)
                && !m_runtime.IsMeleeDashMovingPhase)
            {
                if (IsBossMode())
                {
                    RequestBossCombatIdle();
                }
                else
                {
                    RequestState(EnemyStateId.Chase);
                }
            }
        }

        public bool IsTargetInAttackRange()
        {
            if (!HasTarget())
            {
                return false;
            }
            Vector3 myPos = transform.position;
            Vector3 targetPos = m_runtime.Target.position;
            float maxAttackDistance = GetEffectiveAttackRange();
            Vector3 toTarget3D = targetPos - myPos;
            Vector3 toTargetFlat = toTarget3D;
            toTargetFlat.y = 0f;
            float distance = m_config.Type == EnemyType.Ranged ? toTarget3D.magnitude : toTargetFlat.magnitude;
            if (distance > maxAttackDistance)
            {
                return false;
            }
            if (m_config.Type != EnemyType.Ranged)
            {
                float heightDiff = Mathf.Abs(targetPos.y - myPos.y);
                if (heightDiff > Mathf.Max(0f, m_config.SameHeightTolerance))
                {
                    return false;
                }
            }
            if (distance <= 0.001f)
            {
                return true;
            }
            Vector3 forwardFlat = transform.forward;
            forwardFlat.y = 0f;
            if (forwardFlat.sqrMagnitude <= 0.0001f)
            {
                forwardFlat = Vector3.forward;
            }
            else
            {
                forwardFlat.Normalize();
            }
            Vector3 toTargetFlatNormalized = toTargetFlat;
            if (toTargetFlatNormalized.sqrMagnitude <= 0.0001f)
            {
                toTargetFlatNormalized = forwardFlat;
            }
            else
            {
                toTargetFlatNormalized.Normalize();
            }
            float angle = Vector3.Angle(forwardFlat, toTargetFlatNormalized);
            if (angle > Mathf.Max(0f, m_config.AttackForwardAngle * 0.5f))
            {
                return false;
            }
            // Ranged attack must have clear line of sight regardless of same-height constraint.
            if (m_config.Type == EnemyType.Ranged && !HasLineOfSight(m_runtime.Target))
            {
                return false;
            }
            return true;
        }

        public float GetEffectiveAttackRange()
        {
            if (m_config.Type == EnemyType.Ranged)
            {
                float ranged = m_config.RangedAttackRange;
                if (ranged <= 0.001f)
                {
                    ranged = m_config.AttackRange;
                }
                return Mathf.Max(0f, ranged);
            }
            return Mathf.Max(0f, m_config.AttackRange);
        }

        public bool HasActiveBossPattern()
        {
            return IsBossMode() && m_bossPatternSelector.HasActivePattern;
        }

        public bool TryEnsureBossPatternExecution()
        {
            if (!HasActiveBossPattern())
            {
                return false;
            }
            if (m_bossPatternSelector.IsActiveMovePattern)
            {
                if (!m_stateMachine.IsIn(EnemyStateId.Move))
                {
                    ForceState(EnemyStateId.Move);
                }
                return true;
            }
            if (!m_stateMachine.IsIn(EnemyStateId.Attack))
            {
                ForceState(EnemyStateId.Attack);
            }
            return true;
        }

        public bool IsTargetLostForChase()
        {
            if (!HasTarget())
            {
                return true;
            }
            if (HasActiveBossPattern())
            {
                return false;
            }
            if (m_eliteModifier != null && m_eliteModifier.IsTargetLostForChaseOverride(this))
            {
                return false;
            }
            RefreshStealthCacheIfNeeded();
            if (IsPlayerPassivelyStealthed())
            {
                return true;
            }
            float distance = Vector3.Distance(transform.position, m_runtime.Target.position);
            return distance > Mathf.Max(m_config.DetectRadius, m_config.LoseTargetRadius);
        }

        public bool IsChaseDurationExpired()
        {
            float duration = Mathf.Max(0f, m_config.ChaseDuration);
            if (duration <= 0f)
            {
                return false;
            }
            return GameplayTime.GetTime(k_gameplayTimeDomain) - m_runtime.ChaseStartedTime >= duration;
        }

        public void MarkChaseStart()
        {
            m_runtime.ChaseStartedTime = GameplayTime.GetTime(k_gameplayTimeDomain);
        }

        public bool IsDamagedThisFrame()
        {
            return m_runtime.IsDamagedThisFrame;
        }

        public bool IsIdleDurationElapsed()
        {
            return m_runtime.StateElapsed >= Mathf.Max(0f, m_config.IdleDuration);
        }

        public float GetDistanceToTarget()
        {
            if (!HasTarget())
            {
                return float.PositiveInfinity;
            }
            return Vector3.Distance(transform.position, m_runtime.Target.position);
        }

        public void RotateRightOnDamage()
        {
            float angleDelta = Mathf.Max(0f, m_config.RotationWhenDamagedPerSecond)
                * GameplayTime.GetDeltaTime(k_gameplayTimeDomain);
            transform.Rotate(0f, angleDelta, 0f, Space.World);
        }

        public void SetAgentSpeed(float multiplier)
        {
            if (!EnemyNavMeshGuards.CanControl(m_agent))
            {
                return;
            }
            m_agent.speed = Mathf.Max(0.01f, m_config.MoveSpeed * Mathf.Max(0f, multiplier));
        }

        public bool TrySetDestination(Vector3 destination)
        {
            if (!m_agent.enabled || !m_agent.isOnNavMesh)
            {
                return false;
            }
            return m_agent.SetDestination(destination);
        }

        public bool IsAgentReachedDestination()
        {
            if (!m_agent.enabled || !m_agent.isOnNavMesh)
            {
                return true;
            }
            if (m_agent.pathPending)
            {
                return false;
            }
            if (m_agent.remainingDistance > Mathf.Max(m_agent.stoppingDistance, 0.1f))
            {
                return false;
            }
            return !m_agent.hasPath || m_agent.velocity.sqrMagnitude < 0.01f;
        }

        public bool TryPickRandomPatrolPoint(out Vector3 patrolPoint)
        {
            Vector3 anchor = m_runtime.PatrolAnchor;
            float radius = Mathf.Max(0.1f, m_config.PatrolRadius);
            float sampleDistance = Mathf.Max(0.2f, m_config.RandomPointSampleDistance);
            for (int i = 0; i < 8; i++)
            {
                Vector2 offset2D = Random.insideUnitCircle * radius;
                Vector3 candidate = anchor + new Vector3(offset2D.x, 0f, offset2D.y);
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
                {
                    patrolPoint = hit.position;
                    m_runtime.PatrolSampleFailCount = 0;
                    return true;
                }
            }
            m_runtime.PatrolSampleFailCount++;
            patrolPoint = anchor;
            if (!NavMesh.SamplePosition(anchor, out NavMeshHit anchorHit, sampleDistance, NavMesh.AllAreas))
            {
                return false;
            }
            patrolPoint = anchorHit.position;
            return true;
        }

        public bool CanAttackNow()
        {
            float cooldown = Mathf.Max(0.01f, m_config.AttackCooldown);
            return GameplayTime.GetTime(k_gameplayTimeDomain) >= m_runtime.LastAttackTime + cooldown;
        }

        public void StartAttackWindup()
        {
            m_runtime.IsAttackInProgress = true;
            m_runtime.AttackDelayEndTime = GameplayTime.GetTime(k_gameplayTimeDomain)
                + Mathf.Max(0f, m_config.AttackDelay);
            if (m_animator != null)
            {
                m_animator.SetTrigger(AnimParams.s_attack);
            }
        }

        public bool IsAttackWindupDone()
        {
            return GameplayTime.GetTime(k_gameplayTimeDomain) >= m_runtime.AttackDelayEndTime;
        }

        public void CompleteAttackCooldown()
        {
            m_runtime.LastAttackTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            m_runtime.IsAttackInProgress = false;
            NotifyAttackCycleCompleted();
        }

        private void NotifyAttackCycleCompleted()
        {
            if (m_bossOrchestrator != null)
            {
                m_bossOrchestrator.NotifyAttackCycleCompleted();
            }
            if (m_eliteModifier != null)
            {
                m_eliteModifier.NotifyAttackCycleCompleted();
            }
            if (m_attackPatternBinder != null)
            {
                m_attackPatternBinder.NotifyAttackCycleCompleted();
            }
        }

        public bool CanDashNow()
        {
            float cooldown = Mathf.Max(0.01f, m_config.MeleeDashCooldown);
            return GameplayTime.GetTime(k_gameplayTimeDomain) >= m_runtime.LastDashTime + cooldown;
        }

        public bool CanMeleeDashFromChase()
        {
            if (IsPassiveNeutralized)
            {
                return false;
            }
            if (m_config.Type != EnemyType.Melee)
            {
                return false;
            }
            return EnemyNavMeshGuards.CanControl(m_agent)
                && CanDashNow()
                && IsTargetInMeleeDashEngageRange();
        }

        public bool IsTargetInMeleeDashEngageRange()
        {
            if (!HasTarget() || m_config.Type != EnemyType.Melee)
            {
                return false;
            }
            if (IsTargetInAttackRange())
            {
                return false;
            }
            float dist = GetHorizontalDistanceToTarget(m_runtime.Target);
            float minD = Mathf.Max(0f, m_config.MeleeDashMinDistanceXZ);
            float maxD = Mathf.Max(minD + 0.01f, m_config.MeleeDashMaxDistanceXZ);
            if (dist < minD || dist >= maxD)
            {
                return false;
            }
            if (!IsTargetWithinDetectHorizonCone(m_runtime.Target))
            {
                return false;
            }
            if (!HasLineOfSight(m_runtime.Target))
            {
                return false;
            }
            if (!IsTargetWithinMeleeAttackForwardXZ(m_runtime.Target))
            {
                return false;
            }
            float heightDiff = Mathf.Abs(m_runtime.Target.position.y - transform.position.y);
            if (heightDiff > Mathf.Max(0f, m_config.SameHeightTolerance))
            {
                return false;
            }
            return true;
        }

        public void NotifyMoveStateExited()
        {
            RestoreNavMeshAgentDrivingDefaults();
        }

        public void CompleteDashCooldown()
        {
            m_runtime.LastDashTime = GameplayTime.GetTime(k_gameplayTimeDomain);
        }

        public bool TryPerformAttack()
        {
            if (IsPassiveNeutralized)
            {
                return false;
            }
            if (m_bossOrchestrator != null && m_bossOrchestrator.TryPerformAttackOverride(this))
            {
                return true;
            }
            if (m_eliteModifier != null && m_eliteModifier.TryPerformAttackOverride(this))
            {
                return true;
            }
            if (m_attackPatternBinder != null && m_attackPatternBinder.TryPerformAttackOverride(this))
            {
                return true;
            }
            return TryPerformVanillaAttack();
        }

        public bool TryPerformVanillaRangedAttack()
        {
            return TryFireProjectile();
        }

        public bool TryPerformVanillaMeleeAttack()
        {
            return TryPerformMeleeAttack(m_config.AttackDamage);
        }

        private bool TryPerformVanillaAttack()
        {
            if (m_config.Type == EnemyType.Ranged)
            {
                return TryPerformVanillaRangedAttack();
            }
            return TryPerformVanillaMeleeAttack();
        }

        public bool TryBeginMeleeDash()
        {
            if (IsPassiveNeutralized)
            {
                return false;
            }
            if (m_config.Type != EnemyType.Melee)
            {
                return false;
            }
            if (!HasTarget())
            {
                return false;
            }
            if (!EnemyNavMeshGuards.CanControl(m_agent))
            {
                return false;
            }
            if (!IsTargetInMeleeDashEngageRange())
            {
                return false;
            }
            if (!CanDashNow())
            {
                return false;
            }
            Vector3 toTargetFlat = m_runtime.Target.position - transform.position;
            toTargetFlat.y = 0f;
            if (toTargetFlat.sqrMagnitude <= 0.0001f)
            {
                return false;
            }
            m_runtime.MoveDirection = toTargetFlat.normalized;
            float duration = Mathf.Max(0.05f, m_config.MeleeDashDuration);
            m_runtime.MoveEndTime = GameplayTime.GetTime(k_gameplayTimeDomain) + duration;
            m_runtime.IsMeleeDashMovingPhase = true;
            m_runtime.IsPostDashFalling = false;
            BeginMeleeDashNavigationLock();
            PlayMeleeDashAttackAnimTrigger();
            RequestState(EnemyStateId.Move);
            return true;
        }

        public void TickEliteTeleportChase()
        {
            if (m_eliteModifier == null)
            {
                return;
            }
            m_eliteModifier.TickTeleportChase(this);
        }

        public bool TryBeginEliteTeleport()
        {
            if (m_eliteModifier == null)
            {
                return false;
            }
            return m_eliteModifier.TryBeginTeleport(this);
        }

        public void TickEliteStealthMoveChase()
        {
            if (m_eliteModifier == null)
            {
                return;
            }
            m_eliteModifier.TickStealthMoveChase(this);
        }

        public bool TryBeginEliteStealthMove()
        {
            if (m_eliteModifier == null)
            {
                return false;
            }
            return m_eliteModifier.TryBeginStealthMove(this);
        }

        public bool IsEliteStealthSequenceActive()
        {
            if (m_eliteModifier == null)
            {
                return false;
            }
            return m_eliteModifier.IsStealthSequenceActive;
        }

        public bool TryBeginEliteChargeDash(Vector3 direction, float maxDistance, float speed, float damage)
        {
            if (IsPassiveNeutralized)
            {
                return false;
            }
            if (!EnemyNavMeshGuards.CanControl(m_agent))
            {
                return false;
            }
            Vector3 dir = direction;
            dir.y = 0f;
            if (dir.sqrMagnitude <= 0.0001f)
            {
                return false;
            }
            m_runtime.MoveDirection = dir.normalized;
            m_runtime.EliteChargeDashMaxDistance = Mathf.Max(0.1f, maxDistance);
            m_runtime.EliteChargeDashSpeed = Mathf.Max(0.01f, speed);
            m_runtime.EliteChargeDashDamage = Mathf.Max(0f, damage);
            m_runtime.EliteChargeDashTraveled = 0f;
            m_runtime.EliteChargeDashDamageApplied = false;
            m_runtime.IsEliteChargeDashPhase = true;
            m_runtime.IsMeleeDashMovingPhase = false;
            m_runtime.IsPostDashFalling = false;
            BeginMeleeDashNavigationLock();
            PlayMeleeDashAttackAnimTrigger();
            return true;
        }

        public bool TickMoveState()
        {
            if (m_runtime.IsBossMovePhase)
            {
                return TickBossMovePattern();
            }
            if (m_runtime.IsStealthMovePhase)
            {
                if (m_eliteModifier != null)
                {
                    return m_eliteModifier.TickStealthMove(this);
                }
                m_runtime.IsStealthMovePhase = false;
                return true;
            }
            if (m_runtime.IsTeleportPhase)
            {
                if (m_eliteModifier != null)
                {
                    return m_eliteModifier.TickTeleportMove(this);
                }
                m_runtime.IsTeleportPhase = false;
                return true;
            }
            if (m_runtime.IsEliteChargeDashPhase)
            {
                bool chargeFinished = TickEliteChargeDashState();
                if (!chargeFinished)
                {
                    return false;
                }
                if (m_eliteModifier != null)
                {
                    m_eliteModifier.NotifyEliteChargeDashCompleted(this);
                }
                return true;
            }
            if (m_runtime.IsPostDashFalling)
            {
                return TickPostDashFallState();
            }
            if (!m_runtime.IsMeleeDashMovingPhase)
            {
                return true;
            }
            float now = GameplayTime.GetTime(k_gameplayTimeDomain);
            if (now >= m_runtime.MoveEndTime)
            {
                return FinishMeleeDashMovementPhase();
            }
            if (!TryAdvanceMeleeDashStep())
            {
                return FinishMeleeDashMovementPhase();
            }
            return false;
        }

        private void PlayMeleeDashAttackAnimTrigger()
        {
            if (m_animator == null)
            {
                return;
            }
            m_animator.SetTrigger(AnimParams.s_attack);
        }

        private void BeginMeleeDashNavigationLock()
        {
            m_runtime.StoredNavMeshAgentUpdatePosition = m_agent.updatePosition;
            m_runtime.StoredNavMeshAgentUpdateRotation = m_agent.updateRotation;
            m_agent.updatePosition = false;
            m_agent.updateRotation = false;
        }

        private void RestoreNavMeshAgentDrivingDefaults()
        {
            if (m_agent == null)
            {
                return;
            }
            m_agent.updatePosition = m_runtime.StoredNavMeshAgentUpdatePosition;
            m_agent.updateRotation = m_runtime.StoredNavMeshAgentUpdateRotation;
        }

        private float GetHorizontalDistanceToTarget(Transform target)
        {
            if (target == null)
            {
                return float.PositiveInfinity;
            }
            float dx = target.position.x - transform.position.x;
            float dz = target.position.z - transform.position.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private float GetNavMeshFloorHeightY(Vector3 worldPosition)
        {
            const float sampleDistance = 3f;
            Vector3 sampleOrigin = worldPosition + Vector3.up * 0.25f;
            if (NavMesh.SamplePosition(sampleOrigin, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
            {
                return hit.position.y;
            }
            return worldPosition.y;
        }

        private bool IsTargetWithinMeleeAttackForwardXZ(Transform target)
        {
            Vector3 myPos = transform.position;
            Vector3 targetPos = target.position;
            Vector3 toTargetFlat = targetPos - myPos;
            toTargetFlat.y = 0f;
            float distance = toTargetFlat.magnitude;
            if (distance <= 0.001f)
            {
                return true;
            }
            Vector3 forwardFlat = transform.forward;
            forwardFlat.y = 0f;
            if (forwardFlat.sqrMagnitude <= 0.0001f)
            {
                forwardFlat = Vector3.forward;
            }
            else
            {
                forwardFlat.Normalize();
            }
            Vector3 toTargetFlatNormalized = toTargetFlat / distance;
            float angle = Vector3.Angle(forwardFlat, toTargetFlatNormalized);
            return angle <= Mathf.Max(0f, m_config.AttackForwardAngle) * 0.5f + 0.01f;
        }

        private bool TickPostDashFallState()
        {
            float dt = GameplayTime.GetDeltaTime(k_gameplayTimeDomain);
            float gravity = Mathf.Max(0.1f, m_config.PostDashFallGravity);
            m_runtime.PostDashFallVerticalSpeed += -gravity * dt;
            Vector3 pos = transform.position;
            pos.y += m_runtime.PostDashFallVerticalSpeed * dt;
            transform.position = pos;
            float now = GameplayTime.GetTime(k_gameplayTimeDomain);
            float elapsed = now - m_runtime.PostDashFallStartedTime;
            if (elapsed > Mathf.Max(0.5f, m_config.PostDashMaxFallRecoverTime)
                || pos.y < m_config.PostDashKillHeightY)
            {
                TryReleaseEnemyAfterFailedFallRecovery();
                return true;
            }
            if (TrySnapGroundDuringFall(out Vector3 groundPoint))
            {
                pos.y = groundPoint.y;
                transform.position = pos;
                m_runtime.IsPostDashFalling = false;
                m_runtime.PostDashFallVerticalSpeed = 0f;
                RestoreNavMeshAgentDrivingDefaults();
                if (m_agent.enabled
                    && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                {
                    transform.position = hit.position;
                    m_agent.Warp(hit.position);
                }
                return true;
            }
            return false;
        }

        private bool FinishMeleeDashMovementPhase()
        {
            m_runtime.IsMeleeDashMovingPhase = false;
            CompleteDashCooldown();
            if (HasStableGroundBelowFeet())
            {
                RestoreNavMeshAgentDrivingDefaults();
                if (m_agent.enabled
                    && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                {
                    transform.position = hit.position;
                    m_agent.Warp(hit.position);
                }
                return true;
            }
            m_runtime.IsPostDashFalling = true;
            m_runtime.PostDashFallStartedTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            m_runtime.PostDashFallVerticalSpeed = 0f;
            return false;
        }

        private bool TickEliteChargeDashState()
        {
            const float kEpsilon = 0.0009f;
            float maxDistance = Mathf.Max(0.1f, m_runtime.EliteChargeDashMaxDistance);
            if (m_runtime.EliteChargeDashTraveled >= maxDistance - kEpsilon)
            {
                return FinishEliteChargeDashMovementPhase();
            }
            if (!TryAdvanceEliteChargeDashStep())
            {
                return FinishEliteChargeDashMovementPhase();
            }
            return false;
        }

        private bool FinishEliteChargeDashMovementPhase()
        {
            m_runtime.IsEliteChargeDashPhase = false;
            m_runtime.BossChargeHitHalfExtents = Vector3.zero;
            m_runtime.BossChargeHitCenterHeight = 0f;
            if (HasStableGroundBelowFeet())
            {
                RestoreNavMeshAgentDrivingDefaults();
                if (m_agent.enabled
                    && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                {
                    transform.position = hit.position;
                    m_agent.Warp(hit.position);
                }
                return true;
            }
            m_runtime.IsPostDashFalling = true;
            m_runtime.PostDashFallStartedTime = GameplayTime.GetTime(k_gameplayTimeDomain);
            m_runtime.PostDashFallVerticalSpeed = 0f;
            return true;
        }

        private bool TryAdvanceEliteChargeDashStep()
        {
            const float kEpsilon = 0.0009f;
            const float kSkin = 0.06f;
            float dashSpeed = Mathf.Max(0.01f, m_runtime.EliteChargeDashSpeed);
            float stepDistance = dashSpeed * GameplayTime.GetDeltaTime(k_gameplayTimeDomain);
            if (stepDistance <= kEpsilon)
            {
                return false;
            }
            float remaining = Mathf.Max(0f, m_runtime.EliteChargeDashMaxDistance - m_runtime.EliteChargeDashTraveled);
            stepDistance = Mathf.Min(stepDistance, remaining);
            if (stepDistance <= kEpsilon)
            {
                return false;
            }
            Vector3 dir = m_runtime.MoveDirection;
            Vector3 origin = transform.position;
            float allowed = ComputeMaxMeleeDashDistance(
                origin,
                dir,
                stepDistance,
                kSkin,
                k_bossChargePlayerStandoff,
                out bool blockedCloserThanStep);
            if (allowed <= kEpsilon)
            {
                if (blockedCloserThanStep)
                {
                    TryApplyChargeDashDamage();
                }
                return false;
            }
            float move = Mathf.Min(stepDistance, allowed);
            Vector3 delta = new Vector3(dir.x * move, 0f, dir.z * move);
            transform.position = origin + delta;
            m_runtime.EliteChargeDashTraveled += move;
            TryApplyChargeDashDamage();
            if (blockedCloserThanStep)
            {
                return false;
            }
            return true;
        }

        private void TryApplyChargeDashDamage()
        {
            if (UsesBossChargeBoxDamage())
            {
                TryApplyBossChargeBoxDamage();
                return;
            }
            TryApplyEliteChargeDashDamage();
        }

        private bool UsesBossChargeBoxDamage()
        {
            return m_runtime.BossChargeHitHalfExtents.sqrMagnitude > 0.0001f;
        }

        private void TryApplyBossChargeBoxDamage()
        {
            if (m_runtime.EliteChargeDashDamageApplied)
            {
                return;
            }
            int hitCount = BossCombatBoxDamage.ApplyForwardBoxFromFeet(
                transform.position,
                m_runtime.MoveDirection,
                m_runtime.BossChargeHitCenterHeight,
                m_runtime.BossChargeHitHalfExtents,
                m_attackOverlapBuffer,
                m_config.TargetMask,
                m_runtime.EliteChargeDashDamage,
                gameObject,
                m_runtime.BossChargeHitReaction);
            if (hitCount > 0)
            {
                m_runtime.EliteChargeDashDamageApplied = true;
            }
        }

        private void TryApplyEliteChargeDashDamage()
        {
            if (m_runtime.EliteChargeDashDamageApplied)
            {
                return;
            }
            if (!HasTarget())
            {
                return;
            }
            Damageable damageable = m_runtime.Target.GetComponentInParent<Damageable>();
            if (damageable == null || damageable == m_ctx.Damageable || !damageable.IsAlive)
            {
                return;
            }
            if (damageable.TryApplyDamage(m_runtime.EliteChargeDashDamage, gameObject)
                && m_runtime.BossChargeHitReaction != BossPlayerHitReactionKind.None)
            {
                BossPlayerHitReaction.Apply(
                    m_runtime.Target,
                    m_runtime.BossChargeHitReaction,
                    transform.position);
            }
            m_runtime.EliteChargeDashDamageApplied = true;
        }

        private bool TryAdvanceMeleeDashStep()
        {
            const float kEpsilon = 0.0009f;
            const float kSkin = 0.06f;
            float duration = Mathf.Max(0.05f, m_config.MeleeDashDuration);
            float dashSpeed = Mathf.Max(0.01f, m_config.MeleeDashDistance / duration);
            float stepDistance = dashSpeed * GameplayTime.GetDeltaTime(k_gameplayTimeDomain);
            if (stepDistance <= kEpsilon)
            {
                return false;
            }
            Vector3 dir = m_runtime.MoveDirection;
            Vector3 origin = transform.position;
            float allowed = ComputeMaxMeleeDashDistance(
                origin,
                dir,
                stepDistance,
                kSkin,
                kSkin,
                out bool blockedCloserThanStep);
            if (allowed <= kEpsilon)
            {
                return false;
            }
            float move = Mathf.Min(stepDistance, allowed);
            Vector3 delta = new Vector3(dir.x * move, 0f, dir.z * move);
            transform.position = origin + delta;
            if (blockedCloserThanStep)
            {
                return false;
            }
            return true;
        }

        private float ComputeMaxMeleeDashDistance(
            Vector3 origin,
            Vector3 directionXZ,
            float stepDistance,
            float skin,
            float targetStandoff,
            out bool blockedCloserThanStep)
        {
            blockedCloserThanStep = false;
            float obstacleLimit = stepDistance;
            Vector3 p0 = origin + Vector3.up * 0.35f;
            Vector3 p1 = origin + Vector3.up * 1.25f;
            float r = Mathf.Max(0.05f, m_config.DashSweepRadius);
            int obstacleHits = Physics.CapsuleCastNonAlloc(
                p0,
                p1,
                r,
                directionXZ,
                m_dashObstacleSweepHits,
                stepDistance,
                m_config.ObstacleMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < obstacleHits; i++)
            {
                RaycastHit hit = m_dashObstacleSweepHits[i];
                if (hit.distance <= 0f)
                {
                    continue;
                }
                obstacleLimit = Mathf.Min(obstacleLimit, Mathf.Max(0f, hit.distance - skin));
            }
            float playerLimit = stepDistance;
            int targetHits = Physics.CapsuleCastNonAlloc(
                p0,
                p1,
                r,
                directionXZ,
                m_dashTargetSweepHits,
                stepDistance,
                m_config.TargetMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < targetHits; i++)
            {
                RaycastHit hit = m_dashTargetSweepHits[i];
                if (hit.distance <= 0f)
                {
                    continue;
                }
                if (m_runtime.Target == null)
                {
                    continue;
                }
                if (hit.transform != m_runtime.Target && !hit.transform.IsChildOf(m_runtime.Target))
                {
                    continue;
                }
                float clamped = Mathf.Max(0f, hit.distance - Mathf.Max(skin, targetStandoff));
                playerLimit = Mathf.Min(playerLimit, clamped);
            }
            float allowed = Mathf.Min(stepDistance, obstacleLimit, playerLimit);
            const float kEps = 0.02f;
            blockedCloserThanStep = allowed + kEps < stepDistance;
            return allowed;
        }

        private bool HasStableGroundBelowFeet()
        {
            float probe = Mathf.Max(0.25f, m_config.GroundProbeDistance);
            Vector3 origin = transform.position + Vector3.up * 0.2f;
            LayerMask mask = GetGroundProbeMask();
            return Physics.Raycast(origin, Vector3.down, probe, mask, QueryTriggerInteraction.Ignore);
        }

        private LayerMask GetGroundProbeMask()
        {
            if (m_config.GroundMask.value != 0)
            {
                return m_config.GroundMask;
            }
            return m_config.ObstacleMask;
        }

        private bool TrySnapGroundDuringFall(out Vector3 groundPoint)
        {
            groundPoint = default;
            float probe = Mathf.Max(0.35f, m_config.GroundProbeDistance);
            Vector3 origin = transform.position + Vector3.up * 0.35f;
            LayerMask mask = GetGroundProbeMask();
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, probe, mask, QueryTriggerInteraction.Ignore))
            {
                groundPoint = hit.point;
                return true;
            }
            return false;
        }

        private void TryReleaseEnemyAfterFailedFallRecovery()
        {
            RestoreNavMeshAgentDrivingDefaults();
            App.PoolManager.Release(gameObject);
        }

        public bool TryReturnToPoolIfReady()
        {
            if (!m_stateMachine.IsIn(EnemyStateId.Dead))
            {
                return false;
            }
            if (GameplayTime.GetTime(k_gameplayTimeDomain) < m_deadReturnAt)
            {
                return false;
            }
            App.PoolManager.Release(gameObject);
            return true;
        }

        private void LogBossFsmStateEnter(EnemyStateId stateId)
        {
            if (!IsBossMode())
            {
                return;
            }
            int phaseIndex = m_bossOrchestrator != null ? m_bossOrchestrator.CurrentPhaseIndex : 0;
            string phaseLabel = $"phase={phaseIndex}";
            switch (stateId)
            {
                case EnemyStateId.Idle:
                    KuLogger.Log($"[Boss] FSM -> CombatIdle | {phaseLabel}");
                    break;
                case EnemyStateId.Chase:
                {
                    float distance = HasTarget() ? GetHorizontalDistanceToTarget() : -1f;
                    KuLogger.Log($"[Boss] FSM -> Chase | {phaseLabel} dist={distance:F1}m");
                    break;
                }
                case EnemyStateId.Attack:
                    KuLogger.Log(
                        $"[Boss] FSM -> CastingAttack | {phaseLabel} pattern={GetActiveBossPatternLabelForLog()}");
                    break;
                case EnemyStateId.Move:
                    KuLogger.Log(
                        $"[Boss] FSM -> CastingMove | {phaseLabel} pattern={GetActiveBossPatternLabelForLog()}");
                    break;
                case EnemyStateId.Groggy:
                {
                    float remaining = Mathf.Max(
                        0f,
                        m_runtime.BossGroggyEndTime - GameplayTime.GetTime(k_gameplayTimeDomain));
                    KuLogger.Log($"[Boss] FSM -> Groggy | {phaseLabel} remaining={remaining:F2}s");
                    break;
                }
            }
        }

        private string GetActiveBossPatternLabelForLog()
        {
            if (m_bossPatternSelector == null)
            {
                return "none";
            }
            return m_bossPatternSelector.GetActivePatternLabelForLog();
        }

        private void RegisterStates()
        {
            m_stateMachine.Register(EnemyStateId.Idle, new EnemyIdleState());
            m_stateMachine.Register(EnemyStateId.Patrol, new EnemyPatrolState());
            m_stateMachine.Register(EnemyStateId.Chase, new EnemyChaseState());
            m_stateMachine.Register(EnemyStateId.Attack, new EnemyAttackState());
            m_stateMachine.Register(EnemyStateId.Move, new EnemyMoveState());
            m_stateMachine.Register(EnemyStateId.Comeback, new EnemyComebackState());
            m_stateMachine.Register(EnemyStateId.Dead, new EnemyDeadState());
            m_stateMachine.Register(EnemyStateId.Groggy, new EnemyGroggyState());
        }

        private void SetAnimatorState(EnemyStateId stateId)
        {
            if (m_animator == null)
            {
                return;
            }
            m_animator.SetInteger(AnimParams.s_state, (int)stateId);
        }

        private void ApplyAnimatorIdentityParameters()
        {
            if (m_animator == null)
            {
                return;
            }
            m_animator.SetInteger(AnimParams.s_enemyType, (int)m_config.Type);
        }

        private void UpdateAnimatorSpeed()
        {
            if (m_animator == null)
            {
                return;
            }
            if (m_runtime.IsMeleeDashMovingPhase)
            {
                m_animator.SetFloat(AnimParams.s_speed, 1f);
                return;
            }
            if (m_runtime.IsTeleportPhase)
            {
                m_animator.SetFloat(AnimParams.s_speed, 0f);
                return;
            }
            if (m_runtime.IsStealthMovePhase)
            {
                if (!EnemyNavMeshGuards.CanControl(m_agent))
                {
                    m_animator.SetFloat(AnimParams.s_speed, 0f);
                    return;
                }
                float stealthMaxSpeed = Mathf.Max(0.01f, m_config.MoveSpeed * Mathf.Max(1f, m_config.ChaseSpeedMultiplier));
                float stealthNormalizedSpeed = Mathf.Clamp01(m_agent.velocity.magnitude / stealthMaxSpeed);
                m_animator.SetFloat(AnimParams.s_speed, stealthNormalizedSpeed);
                return;
            }
            if (m_runtime.IsEliteChargeDashPhase)
            {
                m_animator.SetFloat(AnimParams.s_speed, 1f);
                return;
            }
            if (m_runtime.IsBossOffNavMeshMovePhase)
            {
                m_animator.SetFloat(AnimParams.s_speed, 0f);
                return;
            }
            if (!EnemyNavMeshGuards.CanControl(m_agent))
            {
                m_animator.SetFloat(AnimParams.s_speed, 0f);
                return;
            }
            float maxSpeed = Mathf.Max(0.01f, m_config.MoveSpeed * Mathf.Max(1f, m_config.ChaseSpeedMultiplier));
            float normalizedSpeed = Mathf.Clamp01(m_agent.velocity.magnitude / maxSpeed);
            m_animator.SetFloat(AnimParams.s_speed, normalizedSpeed);
        }

        private bool TryPerformMeleeAttack(float damage)
        {
            if (!HasTarget())
            {
                return false;
            }
            Vector3 origin = m_attackHitOrigin != null ? m_attackHitOrigin.position : transform.position + transform.forward;
            Quaternion rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
            int count = Physics.OverlapBoxNonAlloc(
                origin,
                m_attackHitHalfExtents,
                m_attackOverlapBuffer,
                rotation,
                m_config.TargetMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = m_attackOverlapBuffer[i];
                if (hit == null)
                {
                    continue;
                }
                Damageable damageable = hit.GetComponentInParent<Damageable>();
                if (damageable == null || damageable == m_ctx.Damageable || !damageable.IsAlive)
                {
                    continue;
                }
                damageable.TryApplyDamage(Mathf.Max(0f, damage), gameObject);
                return true;
            }
            return false;
        }

        private bool TryFireProjectile()
        {
            if (m_config.ProjectilePrefab == null || !HasTarget())
            {
                return false;
            }
            Transform spawnPoint = m_config.ProjectileSpawnPoint != null ? m_config.ProjectileSpawnPoint : transform;
            Vector3 spawnPosition = spawnPoint.position;
            Vector3 aimPosition = GetProjectileAimPosition();
            Vector3 toTarget = aimPosition - spawnPosition;
            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                toTarget = transform.forward;
            }
            Quaternion rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            GameObject projectileObject = App.PoolManager.Get(m_config.ProjectilePrefab, spawnPosition, rotation);
            EnemyProjectile projectile = projectileObject.GetComponent<EnemyProjectile>();
            if (projectile == null)
            {
                KuLogger.LogWarning("[Enemy] Projectile prefab requires EnemyProjectile component.");
                return false;
            }
            projectile.Launch(
                owner: gameObject,
                direction: toTarget.normalized,
                speed: m_config.ProjectileSpeed,
                damage: m_config.AttackDamage,
                lifeTime: m_config.ProjectileLifetime,
                targetMask: m_config.TargetMask);
            return true;
        }

        private Vector3 GetProjectileAimPosition()
        {
            Transform target = m_runtime.Target;
            if (target == null)
            {
                return transform.position + transform.forward;
            }
            Vector3 baseAim;
            PlayerController playerController = target.GetComponentInParent<PlayerController>();
            if (playerController != null)
            {
                baseAim = playerController.ProjectileAimTarget.position;
            }
            else
            {
                baseAim = target.position;
            }
            if (!ShouldApplyRangedAccuracySpread())
            {
                return baseAim;
            }
            int missThreshold = Mathf.Max(1, m_config.RangedGuaranteedHitAfterMisses);
            if (m_runtime.RangedMissStreak >= missThreshold)
            {
                m_runtime.RangedMissStreak = 0;
                return baseAim;
            }
            float spreadRadius = Mathf.Max(0f, m_config.RangedAimSpreadRadius);
            if (spreadRadius <= 0.0001f)
            {
                return baseAim;
            }
            float randomAngle = Random.value * Mathf.PI * 2f;
            float randomRadius = Random.value * spreadRadius;
            Vector3 offset = new Vector3(
                Mathf.Cos(randomAngle) * randomRadius,
                0f,
                Mathf.Sin(randomAngle) * randomRadius);
            float guaranteedRadius = Mathf.Max(0f, m_config.RangedGuaranteedHitRadius);
            if (offset.magnitude > guaranteedRadius)
            {
                m_runtime.RangedMissStreak++;
            }
            else
            {
                m_runtime.RangedMissStreak = 0;
            }
            return baseAim + offset;
        }

        private bool ShouldApplyRangedAccuracySpread()
        {
            if (!m_config.EnableRangedAccuracy)
            {
                return false;
            }
            if (m_config.Type != EnemyType.Ranged)
            {
                return false;
            }
            return true;
        }

        private void TryBroadcastCombatAlertOnEngage()
        {
            if (!m_config.EnableAllyCombatAlert)
            {
                return;
            }
            if (m_runtime.HasBroadcastCombatAlert)
            {
                return;
            }
            m_runtime.HasBroadcastCombatAlert = true;
            AlertNearbyAllies();
        }

        private void AlertNearbyAllies()
        {
            float radiusSqr = Mathf.Max(0f, m_config.AllyAlertRadius);
            radiusSqr *= radiusSqr;
            if (radiusSqr <= 0.0001f)
            {
                return;
            }
            Vector3 position = transform.position;
            for (int i = 0; i < s_activeEnemies.Count; i++)
            {
                EnemyController ally = s_activeEnemies[i];
                if (!IsValidNearbyAlly(ally, position, radiusSqr))
                {
                    continue;
                }
                if (m_config.AllyAlertRequiresLineOfSight && !HasLineOfSight(ally.transform))
                {
                    continue;
                }
                ally.EnterCombatFromAllyAlert();
            }
        }

        private bool IsValidNearbyAlly(EnemyController ally, Vector3 origin, float radiusSqr)
        {
            if (ally == null || ally == this || ally.IsDead)
            {
                return false;
            }
            Vector3 delta = ally.transform.position - origin;
            return delta.sqrMagnitude <= radiusSqr;
        }

        private void RegisterActiveEnemy()
        {
            if (!s_activeEnemies.Contains(this))
            {
                s_activeEnemies.Add(this);
            }
        }

        private void UnregisterActiveEnemy()
        {
            s_activeEnemies.Remove(this);
        }

        private void ForceAssignPlayerTarget()
        {
            if (m_targetOverride != null)
            {
                m_runtime.Target = m_targetOverride;
                return;
            }
            if (PlayerController.Instance != null)
            {
                m_runtime.Target = PlayerController.Instance.transform;
                return;
            }
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            m_runtime.Target = playerObject != null ? playerObject.transform : null;
        }

        private bool IsSelfVisibleOnPlayerViewport()
        {
            Camera camera = ResolvePlayerAimCamera();
            if (camera == null)
            {
                return false;
            }
            Vector3 worldPosition = transform.position + Vector3.up * 1f;
            Vector3 viewport = camera.WorldToViewportPoint(worldPosition);
            if (viewport.z <= 0f)
            {
                return false;
            }
            float padding = Mathf.Clamp(m_config.IdleSphereDetectViewportPadding, 0f, 0.45f);
            float min = padding;
            float max = 1f - padding;
            return viewport.x >= min && viewport.x <= max && viewport.y >= min && viewport.y <= max;
        }

        private static Camera ResolvePlayerAimCamera()
        {
            if (PlayerController.Instance != null)
            {
                Camera aimCamera = PlayerController.Instance.AimCamera;
                if (aimCamera != null)
                {
                    return aimCamera;
                }
            }
            return Camera.main;
        }

        private bool HasLineOfSight(Transform target)
        {
            Vector3 origin = transform.position + Vector3.up * 1f;
            Vector3 toTarget = target.position + Vector3.up * 1f - origin;
            float distance = toTarget.magnitude;
            if (distance <= 0.001f)
            {
                return true;
            }
            if (Physics.Raycast(origin, toTarget / distance, out RaycastHit hit, distance, m_config.ObstacleMask, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == target || hit.transform.IsChildOf(target);
            }
            return true;
        }

        private void RefreshStealthCacheIfNeeded()
        {
            if (m_runtime.Target == m_stealthCacheOwner)
            {
                return;
            }
            m_stealthCacheOwner = m_runtime.Target;
            m_playerStealthVisibility = m_runtime.Target != null ? m_runtime.Target.GetComponent<PlayerStealthVisibility>() : null;
        }

        private bool IsPlayerPassivelyStealthed()
        {
            return m_playerStealthVisibility != null && m_playerStealthVisibility.IsStealthed;
        }

        private bool IsTargetWithinDetectHorizonCone(Transform target)
        {
            float fullAngle = Mathf.Clamp(m_config.DetectHorizontalAngle, 1f, 360f);
            if (fullAngle >= 359.5f)
            {
                return true;
            }
            Vector3 forwardFlat = transform.forward;
            forwardFlat.y = 0f;
            if (forwardFlat.sqrMagnitude <= 0.0001f)
            {
                forwardFlat = Vector3.forward;
            }
            else
            {
                forwardFlat.Normalize();
            }
            Vector3 toTargetFlat = target.position - transform.position;
            toTargetFlat.y = 0f;
            if (toTargetFlat.sqrMagnitude <= 0.0001f)
            {
                return true;
            }
            toTargetFlat.Normalize();
            float halfAngle = fullAngle * 0.5f;
            return Vector3.Angle(forwardFlat, toTargetFlat) <= halfAngle + 0.01f;
        }

        private float GetDetectDistanceToTarget(Transform target)
        {
            if (!m_config.UseHorizontalDistanceForDetect)
            {
                return Vector3.Distance(transform.position, target.position);
            }
            float dx = target.position.x - transform.position.x;
            float dz = target.position.z - transform.position.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void TryRefreshAutoTarget()
        {
            if (m_targetOverride != null)
            {
                m_runtime.Target = m_targetOverride;
                return;
            }
            if (GameplayTime.GetTime(k_gameplayTimeDomain) < m_nextTargetRefreshTime)
            {
                return;
            }
            m_nextTargetRefreshTime = GameplayTime.GetTime(k_gameplayTimeDomain) + 0.25f;
            Transform playerRoot = null;
            if (PlayerController.Instance != null)
            {
                playerRoot = PlayerController.Instance.transform;
            }
            else
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                playerRoot = playerObject != null ? playerObject.transform : null;
            }
            m_runtime.Target = playerRoot;
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)
        {
            if (info.Target != gameObject || !m_ctx.Damageable.IsAlive)
            {
                return;
            }
            if (!IsPlayerAttacker(info.Attacker))
            {
                return;
            }
            if (!m_runtime.IsMeleeDashMovingPhase)
            {
                m_runtime.IsDamagedThisFrame = true;
                RotateRightOnDamage();
            }
            else
            {
                m_runtime.IsDamagedThisFrame = true;
            }
            if (m_stateMachine.IsIn(EnemyStateId.Dead))
            {
                return;
            }
            if (IsPassiveNeutralized)
            {
                return;
            }
            if (m_stateMachine.IsIn(EnemyStateId.Groggy))
            {
                return;
            }
            if (!m_stateMachine.IsIn(EnemyStateId.Chase)
                && !m_stateMachine.IsIn(EnemyStateId.Idle)
                && !m_runtime.IsMeleeDashMovingPhase)
            {
                if (IsBossMode())
                {
                    RequestBossCombatIdle();
                }
                else
                {
                    RequestState(EnemyStateId.Chase);
                }
            }
        }

        private static bool IsPlayerAttacker(GameObject attacker)
        {
            if (attacker == null)
            {
                return false;
            }
            return attacker.CompareTag("Player");
        }

        private void SetEnemyHitZoneCollidersEnabled(bool isEnabled)
        {
            EnemyHitZone[] zones = GetComponentsInChildren<EnemyHitZone>(true);
            for (int i = 0; i < zones.Length; i++)
            {
                Collider zoneCollider = zones[i].GetComponent<Collider>();
                if (zoneCollider != null)
                {
                    zoneCollider.enabled = isEnabled;
                }
            }
        }
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!m_drawDebugGizmos)
            {
                return;
            }
            Vector3 anchor = m_patrolAnchorOverride != null ? m_patrolAnchorOverride.position : transform.position;
            Color previous = Gizmos.color;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(anchor, Mathf.Max(0f, m_config.PatrolRadius));
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, Mathf.Max(0f, m_config.DetectRadius));
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, GetEffectiveAttackRange());
            Vector3 hitOrigin = m_attackHitOrigin != null ? m_attackHitOrigin.position : transform.position + transform.forward;
            Gizmos.matrix = Matrix4x4.TRS(hitOrigin, Quaternion.LookRotation(transform.forward, Vector3.up), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, m_attackHitHalfExtents * 2f);
            Gizmos.matrix = Matrix4x4.identity;
            if (m_drawVisionCones)
            {
                Vector3 visionOrigin = transform.position + Vector3.up * 0.05f;
                Vector3 forwardFlat = transform.forward;
                forwardFlat.y = 0f;
                if (forwardFlat.sqrMagnitude < 0.0001f)
                {
                    forwardFlat = Vector3.forward;
                }
                else
                {
                    forwardFlat.Normalize();
                }
                float detectRadius = Mathf.Max(0f, m_config.DetectRadius);
                bool drawIdleSphere = Application.isPlaying
                    && m_runtime != null
                    && ShouldUseIdleSphereDetect();
                if (drawIdleSphere && detectRadius > 0.001f)
                {
                    Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.85f);
                    Gizmos.DrawWireSphere(transform.position, detectRadius);
                }
                float detectAngle = Mathf.Clamp(m_config.DetectHorizontalAngle, 1f, 360f);
                if (!drawIdleSphere && detectAngle < 359.5f && detectRadius > 0.001f)
                {
                    DrawHorizontalVisionFan(visionOrigin, forwardFlat, detectRadius, detectAngle, new Color(1f, 1f, 0f, 0.85f));
                }
                float attackRadius = GetEffectiveAttackRange();
                float attackAngle = Mathf.Max(1f, m_config.AttackForwardAngle);
                if (attackRadius > 0.001f)
                {
                    DrawHorizontalVisionFan(visionOrigin, forwardFlat, attackRadius, attackAngle, new Color(1f, 0.35f, 0.2f, 0.9f));
                }
                float tol = Mathf.Max(0f, m_config.SameHeightTolerance);
                if (tol > 0.001f)
                {
                    Gizmos.color = new Color(0.5f, 0.85f, 1f, 0.6f);
                    Vector3 low = visionOrigin + Vector3.down * tol;
                    Vector3 high = visionOrigin + Vector3.up * tol;
                    Gizmos.DrawLine(low, high);
                }
                if (Application.isPlaying && m_runtime != null && m_runtime.Target != null)
                {
                    Transform target = m_runtime.Target;
                    Vector3 eye = visionOrigin + Vector3.up * 0.95f;
                    Vector3 targetEye = target.position + Vector3.up * 0.95f;
                    bool inAttack = IsTargetInAttackRange();
                    Gizmos.color = inAttack ? Color.red : Color.cyan;
                    Gizmos.DrawLine(eye, targetEye);
                }
            }
            Gizmos.color = previous;
        }

        private void DrawHorizontalVisionFan(Vector3 origin, Vector3 forwardFlat, float radius, float fullAngleDeg, Color color)
        {
            Gizmos.color = color;
            Quaternion baseRot = Quaternion.LookRotation(forwardFlat, Vector3.up);
            float half = Mathf.Clamp(fullAngleDeg * 0.5f, 0.01f, 179.5f);
            int segments = Mathf.Clamp(m_visionArcSegments, 4, 128);
            Vector3 leftDir = baseRot * Quaternion.Euler(0f, -half, 0f) * Vector3.forward;
            Vector3 rightDir = baseRot * Quaternion.Euler(0f, half, 0f) * Vector3.forward;
            Gizmos.DrawLine(origin, origin + leftDir * radius);
            Gizmos.DrawLine(origin, origin + rightDir * radius);
            Vector3 prevPoint = origin + leftDir * radius;
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments;
                float yaw = Mathf.Lerp(-half, half, t);
                Vector3 dir = baseRot * Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Vector3 nextPoint = origin + dir * radius;
                Gizmos.DrawLine(prevPoint, nextPoint);
                prevPoint = nextPoint;
            }
        }
#endif
    }
}
