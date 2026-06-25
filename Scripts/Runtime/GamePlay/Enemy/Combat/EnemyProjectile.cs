using UnityEngine;

namespace KuroAka
{
    public class EnemyProjectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private float m_radius = 0.05f;
        private GameObject m_owner;
        private Vector3 m_direction;
        private float m_speed;
        private float m_damage;
        private float m_expireTime;
        private LayerMask m_targetMask;
        private BossPlayerHitReactionKind m_hitReaction;
        private Vector3 m_hitHalfExtents;
        private bool m_isFlying;
        private Vector3 m_lastPosition;
        private GameplayTimeHandle m_timeHandle;
        private void OnEnable()
        {
            m_timeHandle = GameplayTime.Subscribe(GameplayTimeDomain.Projectile);
        }

        private void OnDisable()
        {
            m_timeHandle?.Dispose();
            m_timeHandle = null;
        }

        private void Update()
        {
            if (!m_isFlying)
            {
                return;
            }
            float time = GetDomainTime();
            float dt = GetDomainDeltaTime();
            if (time >= m_expireTime)
            {
                ReturnToPool();
                return;
            }
            Vector3 current = transform.position;
            Vector3 next = current + (m_direction * (m_speed * dt));
            Vector3 move = next - m_lastPosition;
            float distance = move.magnitude;
            if (distance > 0.0001f)
            {
                Vector3 direction = move / distance;
                Quaternion castRotation = Quaternion.LookRotation(direction, Vector3.up);
                if (UsesBoxHitDetection())
                {
                    if (Physics.BoxCast(
                            m_lastPosition,
                            m_hitHalfExtents,
                            direction,
                            out RaycastHit hit,
                            castRotation,
                            distance,
                            m_targetMask,
                            QueryTriggerInteraction.Collide))
                    {
                        if (TryApplyHit(hit.collider))
                        {
                            ReturnToPool();
                            return;
                        }
                    }
                }
                else if (Physics.SphereCast(
                        m_lastPosition,
                        Mathf.Max(0f, m_radius),
                        direction,
                        out RaycastHit hit,
                        distance,
                        m_targetMask,
                        QueryTriggerInteraction.Collide))
                {
                    if (TryApplyHit(hit.collider))
                    {
                        ReturnToPool();
                        return;
                    }
                }
            }
            transform.position = next;
            m_lastPosition = next;
        }

        public void Launch(
            GameObject owner,
            Vector3 direction,
            float speed,
            float damage,
            float lifeTime,
            LayerMask targetMask,
            BossPlayerHitReactionKind hitReaction = BossPlayerHitReactionKind.None,
            Vector3 hitHalfExtents = default)
        {
            m_owner = owner;
            m_direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            m_speed = Mathf.Max(0.01f, speed);
            m_damage = Mathf.Max(0f, damage);
            m_expireTime = GetDomainTime() + Mathf.Max(0.05f, lifeTime);
            m_targetMask = targetMask;
            m_hitReaction = hitReaction;
            m_hitHalfExtents = hitHalfExtents;
            m_isFlying = true;
            m_lastPosition = transform.position;
            transform.rotation = Quaternion.LookRotation(m_direction, Vector3.up);
        }

        public void OnPoolCreate()
        {
            m_isFlying = false;
        }

        public void OnPoolGet()
        {
            m_isFlying = false;
            m_owner = null;
            m_direction = transform.forward;
            m_lastPosition = transform.position;
            m_hitHalfExtents = Vector3.zero;
        }

        public void OnPoolRelease()
        {
            m_isFlying = false;
            m_owner = null;
        }

        private bool TryApplyHit(Collider hitCollider)
        {
            if (hitCollider == null)
            {
                return false;
            }
            if (m_owner != null && hitCollider.transform.IsChildOf(m_owner.transform))
            {
                return false;
            }
            Damageable damageable = hitCollider.GetComponentInParent<Damageable>();
            if (damageable == null || !damageable.IsAlive)
            {
                return false;
            }
            if (!damageable.TryApplyDamage(m_damage, m_owner))
            {
                return false;
            }
            if (m_hitReaction != BossPlayerHitReactionKind.None && m_owner != null)
            {
                BossPlayerHitReaction.Apply(hitCollider.transform, m_hitReaction, m_owner.transform.position);
            }
            return true;
        }

        private bool UsesBoxHitDetection()
        {
            return m_hitHalfExtents.sqrMagnitude > 0.0001f;
        }

        private void ReturnToPool()
        {
            App.PoolManager.Release(gameObject);
        }

        private float GetDomainDeltaTime()
        {
            return m_timeHandle != null
                ? m_timeHandle.DeltaTime
                : GameplayTime.GetDeltaTime(GameplayTimeDomain.Projectile);
        }

        private float GetDomainTime()
        {
            return m_timeHandle != null
                ? m_timeHandle.Time
                : GameplayTime.GetTime(GameplayTimeDomain.Projectile);
        }
    }
}
