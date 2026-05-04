using UnityEngine;

namespace KuroAka
{
    public class EnemyProjectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private Collider m_collider;
        [SerializeField] private float m_radius = 0.05f;

        private GameObject m_owner;
        private Vector3 m_direction;
        private float m_speed;
        private float m_damage;
        private float m_expireTime;
        private LayerMask m_targetMask;
        private bool m_isFlying;
        private Vector3 m_lastPosition;

        private void Awake()
        {
            if (m_collider == null)
            {
                TryGetComponent(out m_collider);
            }
        }

        private void Update()
        {
            if (!m_isFlying)
            {
                return;
            }

            if (Time.time >= m_expireTime)
            {
                ReturnToPool();
                return;
            }

            Vector3 current = transform.position;
            Vector3 next = current + (m_direction * (m_speed * Time.deltaTime));
            Vector3 move = next - m_lastPosition;
            float distance = move.magnitude;

            if (distance > 0.0001f)
            {
                Vector3 direction = move / distance;
                if (Physics.SphereCast(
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

        private void OnTriggerEnter(Collider other)
        {
            if (!m_isFlying || other == null)
            {
                return;
            }

            if (TryApplyHit(other))
            {
                ReturnToPool();
            }
        }

        public void Launch(GameObject owner, Vector3 direction, float speed, float damage, float lifeTime, LayerMask targetMask)
        {
            m_owner = owner;
            m_direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            m_speed = Mathf.Max(0.01f, speed);
            m_damage = Mathf.Max(0f, damage);
            m_expireTime = Time.time + Mathf.Max(0.05f, lifeTime);
            m_targetMask = targetMask;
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

            damageable.TryApplyDamage(m_damage, m_owner);
            return true;
        }

        private void ReturnToPool()
        {
            App.PoolManager.Release(gameObject);
        }
    }
}
