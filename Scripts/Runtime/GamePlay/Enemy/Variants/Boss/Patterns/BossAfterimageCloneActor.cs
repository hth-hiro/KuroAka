using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public sealed class BossAfterimageCloneActor : MonoBehaviour, IPoolable
    {
        private const int k_overlapMax = 8;

        [SerializeField] private string m_attackAnimatorTrigger;
        [SerializeField] private float m_attackDamageDelaySeconds;

        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        private EnemyController m_owner;
        private Animator m_animator;
        private float m_remainingLifetime;
        private float m_attackRadius;
        private float m_damage;
        private BossPlayerHitReactionKind m_hitReaction;
        private LayerMask m_targetMask;
        private GameObject m_attacker;
        private bool m_hasAttacked;
        private bool m_isAttackPending;
        private bool m_isReleasingToPool;
        private bool m_isInitialized;
        private float m_attackDamageTime;

        public void Initialize(
            EnemyController owner,
            float damage,
            float lifetime,
            float attackRadius,
            BossPlayerHitReactionKind hitReaction,
            Quaternion spawnRotation)
        {
            m_owner = owner;
            m_damage = Mathf.Max(0f, damage);
            m_remainingLifetime = Mathf.Max(0.05f, lifetime);
            m_attackRadius = Mathf.Max(0.1f, attackRadius);
            m_hitReaction = hitReaction;
            m_attacker = owner != null ? owner.gameObject : null;
            m_targetMask = owner != null ? owner.Config.TargetMask : default;
            m_hasAttacked = false;
            m_isAttackPending = false;
            m_isReleasingToPool = false;
            m_isInitialized = true;
            m_attackDamageTime = -1f;

            transform.SetPositionAndRotation(transform.position, spawnRotation);
            DisableConflictingComponents();
            CacheAnimator();
            SyncAnimatorFromOwner(owner);
        }

        public void ForceExpire()
        {
            if (!m_isInitialized || m_isReleasingToPool)
            {
                return;
            }

            ReleaseToPool();
        }

        public void OnPoolCreate()
        {
        }

        public void OnPoolGet()
        {
            m_isReleasingToPool = false;
            m_isInitialized = false;
        }

        public void OnPoolRelease()
        {
            m_owner = null;
            m_attacker = null;
            m_animator = null;
            m_hasAttacked = false;
            m_isAttackPending = false;
            m_isInitialized = false;
            m_attackDamageTime = -1f;
            RestoreConflictingComponents();
        }

        private void Update()
        {
            if (!m_isInitialized || m_isReleasingToPool)
            {
                return;
            }

            float deltaTime = GameplayTime.GetDeltaTime(GameplayTimeDomain.Enemy);
            m_remainingLifetime -= deltaTime;
            if (m_remainingLifetime <= 0f)
            {
                ReleaseToPool();
                return;
            }

            if (m_hasAttacked)
            {
                return;
            }

            if (m_isAttackPending)
            {
                if (GameplayTime.GetTime(GameplayTimeDomain.Enemy) >= m_attackDamageTime)
                {
                    ApplyProximityDamage();
                }

                return;
            }

            if (!IsPlayerInAttackRange())
            {
                return;
            }

            BeginProximityAttack();
        }

        private void BeginProximityAttack()
        {
            if (m_animator != null && !string.IsNullOrEmpty(m_attackAnimatorTrigger))
            {
                m_animator.SetTrigger(m_attackAnimatorTrigger);
            }

            float damageDelay = Mathf.Max(0f, m_attackDamageDelaySeconds);
            if (damageDelay > 0.0001f)
            {
                m_isAttackPending = true;
                m_attackDamageTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy) + damageDelay;
                return;
            }

            ApplyProximityDamage();
        }

        private bool IsPlayerInAttackRange()
        {
            if (m_attacker == null || m_damage <= 0f)
            {
                return false;
            }

            int count = Physics.OverlapSphereNonAlloc(
                transform.position,
                m_attackRadius,
                m_overlapBuffer,
                m_targetMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = m_overlapBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                Damageable damageable = hit.GetComponentInParent<Damageable>();
                if (damageable != null && damageable.IsAlive)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyProximityDamage()
        {
            if (m_hasAttacked || m_attacker == null)
            {
                return;
            }

            int hitCount = BossCombatRadialDamage.ApplyCircle(
                transform.position,
                m_attackRadius,
                m_overlapBuffer,
                m_targetMask,
                m_damage,
                m_attacker,
                m_hitReaction);
            m_isAttackPending = false;
            m_attackDamageTime = -1f;
            if (hitCount > 0)
            {
                m_hasAttacked = true;
            }
        }

        private void DisableConflictingComponents()
        {
            EnemyController enemyController = GetComponentInChildren<EnemyController>();
            if (enemyController != null)
            {
                enemyController.enabled = false;
            }

            NavMeshAgent navMeshAgent = GetComponentInChildren<NavMeshAgent>();
            if (navMeshAgent != null)
            {
                navMeshAgent.enabled = false;
            }

            Damageable damageable = GetComponentInChildren<Damageable>();
            if (damageable != null)
            {
                damageable.enabled = false;
            }

            BossCloneFinaleActor finaleActor = GetComponent<BossCloneFinaleActor>();
            if (finaleActor != null)
            {
                finaleActor.enabled = false;
            }
        }

        private void RestoreConflictingComponents()
        {
            EnemyController enemyController = GetComponentInChildren<EnemyController>();
            if (enemyController != null)
            {
                enemyController.enabled = true;
            }

            NavMeshAgent navMeshAgent = GetComponentInChildren<NavMeshAgent>();
            if (navMeshAgent != null)
            {
                navMeshAgent.enabled = true;
            }

            Damageable damageable = GetComponentInChildren<Damageable>();
            if (damageable != null)
            {
                damageable.enabled = true;
            }

            BossCloneFinaleActor finaleActor = GetComponent<BossCloneFinaleActor>();
            if (finaleActor != null)
            {
                finaleActor.enabled = true;
            }
        }

        private void CacheAnimator()
        {
            m_animator = GetComponentInChildren<Animator>();
        }

        private void SyncAnimatorFromOwner(EnemyController owner)
        {
            if (owner == null || m_animator == null)
            {
                return;
            }

            Animator sourceAnimator = owner.GetComponentInChildren<Animator>();
            if (sourceAnimator == null)
            {
                return;
            }

            int layerCount = Mathf.Min(sourceAnimator.layerCount, m_animator.layerCount);
            for (int layerIndex = 0; layerIndex < layerCount; layerIndex++)
            {
                AnimatorStateInfo stateInfo = sourceAnimator.GetCurrentAnimatorStateInfo(layerIndex);
                m_animator.Play(stateInfo.fullPathHash, layerIndex, stateInfo.normalizedTime);
            }

            m_animator.Update(0f);
        }

        private void ReleaseToPool()
        {
            if (m_isReleasingToPool)
            {
                return;
            }

            m_isReleasingToPool = true;
            App.PoolManager.Release(gameObject);
        }
    }
}

