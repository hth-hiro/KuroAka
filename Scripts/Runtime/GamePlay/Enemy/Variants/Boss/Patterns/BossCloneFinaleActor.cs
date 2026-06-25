using UnityEngine;

namespace KuroAka
{
    public enum BossCloneFinaleActorState
    {
        None = 0,
        Waiting = 1,
        Rushing = 2,
        Resolved = 3,
    }

    [RequireComponent(typeof(Damageable))]
    public sealed class BossCloneFinaleActor : MonoBehaviour
    {
        private const int k_overlapMax = 8;
        [SerializeField] private float m_rushHitRadius = 1.25f;
        [SerializeField] private BossPlayerHitReactionKind m_rushHitReaction = BossPlayerHitReactionKind.StaggerWeak;
        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        private BossCloneFinalePattern m_ownerPattern;
        private Transform m_playerTarget;
        private Damageable m_damageable;
        private GameObject m_attacker;
        private LayerMask m_targetMask;
        private float m_rushDamage;
        private float m_waitSeconds;
        private float m_rushSeconds;
        private float m_stateStartTime;
        private Vector3 m_rushStartPosition;
        private Vector3 m_rushTargetPosition;
        private bool m_isReleasingToPool;
        private BossCloneFinaleActorState m_state = BossCloneFinaleActorState.None;
        public BossCloneFinaleActorState State => m_state;
        public void Initialize(
            BossCloneFinalePattern ownerPattern,
            Transform playerTarget,
            GameObject attacker,
            float waitSeconds,
            float rushSeconds,
            float rushDamage,
            LayerMask targetMask)
        {
            m_ownerPattern = ownerPattern;
            m_playerTarget = playerTarget;
            m_attacker = attacker;
            m_targetMask = targetMask;
            m_waitSeconds = Mathf.Max(0.05f, waitSeconds);
            m_rushSeconds = Mathf.Max(0.05f, rushSeconds);
            m_rushDamage = Mathf.Max(0f, rushDamage);
            m_isReleasingToPool = false;
            m_state = BossCloneFinaleActorState.Waiting;
            m_stateStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
            m_damageable = GetComponent<Damageable>();
            if (m_damageable != null)
            {
                Health health = m_damageable.GetComponent<Health>();
                if (health != null)
                {
                    health.ConfigureMaxHealth(1f, true);
                }
            }
        }

        private void OnEnable()
        {
            Damageable.OnDamageApplied += HandleDamageApplied;
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
            if (!m_isReleasingToPool && m_ownerPattern != null && m_state != BossCloneFinaleActorState.Resolved)
            {
                m_ownerPattern.NotifyCloneResolved(this, wasDestroyedByPlayer: false);
            }
        }

        private void Update()
        {
            if (m_state == BossCloneFinaleActorState.Resolved)
            {
                return;
            }
            float now = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
            if (m_state == BossCloneFinaleActorState.Waiting)
            {
                if (now - m_stateStartTime >= m_waitSeconds)
                {
                    BeginRush();
                }
                return;
            }
            if (m_state == BossCloneFinaleActorState.Rushing)
            {
                TickRush(now);
            }
        }

        private void BeginRush()
        {
            m_state = BossCloneFinaleActorState.Rushing;
            m_stateStartTime = GameplayTime.GetTime(GameplayTimeDomain.Enemy);
            m_rushStartPosition = transform.position;
            m_rushTargetPosition = ResolveRushTargetPosition();
            Vector3 flatDirection = m_rushTargetPosition - m_rushStartPosition;
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(flatDirection.normalized, Vector3.up);
            }
        }

        private void TickRush(float now)
        {
            float t = Mathf.Clamp01((now - m_stateStartTime) / m_rushSeconds);
            Vector3 position = Vector3.Lerp(m_rushStartPosition, m_rushTargetPosition, t);
            transform.position = position;
            TryApplyRushDamage();
            if (t < 1f)
            {
                return;
            }
            ResolveAsMissed();
        }

        private Vector3 ResolveRushTargetPosition()
        {
            if (m_playerTarget == null)
            {
                return transform.position + transform.forward * 3f;
            }
            Vector3 target = m_playerTarget.position;
            target.y = transform.position.y;
            return target;
        }

        private void TryApplyRushDamage()
        {
            if (m_attacker == null || m_rushDamage <= 0f)
            {
                return;
            }
            float radius = Mathf.Max(0.1f, m_rushHitRadius);
            int count = Physics.OverlapSphereNonAlloc(
                transform.position,
                radius,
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
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }
                if (damageable.TryApplyDamage(m_rushDamage, m_attacker, hit))
                {
                    BossPlayerHitReaction.Apply(hit.transform, m_rushHitReaction, transform.position);
                }
            }
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)
        {
            if (m_damageable == null || info.Target != m_damageable.gameObject || !info.Killed)
            {
                return;
            }
            ResolveAsDestroyed();
        }

        private void ResolveAsDestroyed()
        {
            if (m_state == BossCloneFinaleActorState.Resolved)
            {
                return;
            }
            m_state = BossCloneFinaleActorState.Resolved;
            if (m_ownerPattern != null)
            {
                m_ownerPattern.NotifyCloneResolved(this, wasDestroyedByPlayer: true);
            }
            ReleaseToPool();
        }

        private void ResolveAsMissed()
        {
            if (m_state == BossCloneFinaleActorState.Resolved)
            {
                return;
            }
            m_state = BossCloneFinaleActorState.Resolved;
            if (m_ownerPattern != null)
            {
                m_ownerPattern.NotifyCloneResolved(this, wasDestroyedByPlayer: false);
            }
            ReleaseToPool();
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

        public void ForceDestroyClone()
        {
            if (m_damageable != null && m_damageable.IsAlive)
            {
                m_damageable.TryApplyDamage(99999f, null);
                return;
            }
            ResolveAsMissed();
        }
    }
}
