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
        private StateMachine<EnemyContext> m_stateMachine;
        private EnemyRuntimeState m_runtime;
        private EnemyContext m_ctx;

        private float m_deadReturnAt;
        private float m_nextTargetRefreshTime;
        private Transform m_stealthCacheOwner;
        private PlayerStealthVisibility m_playerStealthVisibility;

        public EnemyConfig Config => m_config;
        public EnemyRuntimeState Runtime => m_runtime;
        public EnemyStateId CurrentStateId => (EnemyStateId)m_stateMachine.CurrentId;
        public bool IsDead => !m_ctx.Damageable.IsAlive;

        private void Awake()
        {
            m_agent = GetComponent<NavMeshAgent>();
            Damageable damageable = GetComponent<Damageable>();
            Health health = GetComponent<Health>();
            m_runtime = new EnemyRuntimeState();
            m_ctx = new EnemyContext(this, m_agent, m_animator, damageable, health, m_config, m_runtime);
            m_stateMachine = new StateMachine<EnemyContext>(m_ctx);
            RegisterStates();
        }

        private void Start()
        {
            if (m_stateMachine.CurrentId >= 0)
            {
                return;
            }

            ResetForSpawn();
            m_stateMachine.Start(EnemyStateId.Idle);
        }

        private void OnEnable()
        {
            Damageable.OnDamageApplied += HandleDamageApplied;
            m_nextTargetRefreshTime = 0f;
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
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
            m_runtime.StateElapsed += Time.deltaTime;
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
            m_runtime.LastAttackTime = Time.time - Mathf.Max(0.01f, m_config.AttackCooldown);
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

        public void RequestState(EnemyStateId nextState)
        {
            m_stateMachine.TransitionTo(nextState);
        }

        public void ForceState(EnemyStateId nextState)
        {
            m_runtime.StateElapsed = 0f;
            m_stateMachine.ForceTransition(nextState);
        }

        public void OnStateEnter(EnemyStateId stateId)
        {
            m_runtime.StateElapsed = 0f;
            SetAnimatorState(stateId);

            if (stateId == EnemyStateId.Dead)
            {
                EnemyNavMeshGuards.SetStopped(m_agent, true);
                EnemyNavMeshGuards.ResetPath(m_agent);
                m_runtime.IsDeadHandled = true;
                m_deadReturnAt = Time.time + Mathf.Max(0.05f, m_deadReturnDelay);
                SetEnemyHitZoneCollidersEnabled(false);
                if (m_animator != null)
                {
                    m_animator.SetTrigger(AnimParams.s_dead);
                }
            }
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

        public bool IsTargetInDetectRange()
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

            float distance = GetDetectDistanceToTarget(m_runtime.Target);
            if (distance > detectRadius)
            {
                return false;
            }

            if (!IsTargetWithinDetectHorizonCone(m_runtime.Target))
            {
                return false;
            }

            if (!m_config.RequireLineOfSight)
            {
                return true;
            }

            return HasLineOfSight(m_runtime.Target);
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

        public bool IsTargetLostForChase()
        {
            if (!HasTarget())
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

            return Time.time - m_runtime.ChaseStartedTime >= duration;
        }

        public void MarkChaseStart()
        {
            m_runtime.ChaseStartedTime = Time.time;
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
            float angleDelta = Mathf.Max(0f, m_config.RotationWhenDamagedPerSecond) * Time.deltaTime;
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
            return Time.time >= m_runtime.LastAttackTime + cooldown;
        }

        public void StartAttackWindup()
        {
            m_runtime.IsAttackInProgress = true;
            m_runtime.AttackDelayEndTime = Time.time + Mathf.Max(0f, m_config.AttackDelay);
            if (m_animator != null)
            {
                m_animator.SetTrigger(AnimParams.s_attack);
            }
        }

        public bool IsAttackWindupDone()
        {
            return Time.time >= m_runtime.AttackDelayEndTime;
        }

        public void CompleteAttackCooldown()
        {
            m_runtime.LastAttackTime = Time.time;
            m_runtime.IsAttackInProgress = false;
        }

        public bool TryPerformAttack()
        {
            if (m_config.Type == EnemyType.Ranged)
            {
                return TryFireProjectile();
            }

            return TryPerformMeleeAttack(m_config.AttackDamage);
        }

        public bool TryBeginMeleeDash()
        {
            if (!HasTarget())
            {
                return false;
            }

            Vector3 toTarget = m_runtime.Target.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            float threshold = Mathf.Max(0f, m_config.MeleeDashThresholdDistance);
            if (distance < threshold || distance > threshold * 3f)
            {
                return false;
            }

            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            m_runtime.MoveDirection = toTarget.normalized;
            float duration = Mathf.Max(0.05f, m_config.MeleeDashDuration);
            m_runtime.MoveEndTime = Time.time + duration;
            m_runtime.HasPendingDashDamage = true;
            m_runtime.PendingDashDamage = Mathf.Max(0f, m_config.MeleeDashDamage);
            RequestState(EnemyStateId.Move);
            return true;
        }

        public bool TickMoveState()
        {
            float duration = Mathf.Max(0.05f, m_config.MeleeDashDuration);
            float dashSpeed = Mathf.Max(0.01f, m_config.MeleeDashDistance / duration);
            Vector3 delta = m_runtime.MoveDirection * dashSpeed * Time.deltaTime;
            Vector3 candidate = transform.position + delta;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit snapHit, 2f, NavMesh.AllAreas))
            {
                candidate.y = snapHit.position.y;
            }

            transform.position = candidate;
            if (m_agent.enabled && m_agent.isOnNavMesh)
            {
                m_agent.Warp(transform.position);
            }

            if (Time.time < m_runtime.MoveEndTime)
            {
                return false;
            }

            if (m_runtime.HasPendingDashDamage)
            {
                TryPerformMeleeAttack(m_runtime.PendingDashDamage);
                m_runtime.HasPendingDashDamage = false;
                m_runtime.PendingDashDamage = 0f;
            }

            CompleteAttackCooldown();
            return true;
        }

        public bool TryReturnToPoolIfReady()
        {
            if (!m_stateMachine.IsIn(EnemyStateId.Dead))
            {
                return false;
            }

            if (Time.time < m_deadReturnAt)
            {
                return false;
            }

            App.PoolManager.Release(gameObject);
            return true;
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

            PlayerController playerController = target.GetComponentInParent<PlayerController>();
            if (playerController != null)
            {
                return playerController.ProjectileAimTarget.position;
            }

            return target.position;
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

            if (Time.time < m_nextTargetRefreshTime)
            {
                return;
            }

            m_nextTargetRefreshTime = Time.time + 0.25f;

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

            m_runtime.IsDamagedThisFrame = true;
            RotateRightOnDamage();
            if (m_stateMachine.IsIn(EnemyStateId.Dead))
            {
                return;
            }

            if (!m_stateMachine.IsIn(EnemyStateId.Chase))
            {
                RequestState(EnemyStateId.Chase);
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
                float detectAngle = Mathf.Clamp(m_config.DetectHorizontalAngle, 1f, 360f);
                if (detectAngle < 359.5f && detectRadius > 0.001f)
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
