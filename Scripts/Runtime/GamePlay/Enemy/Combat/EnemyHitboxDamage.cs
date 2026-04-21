using UnityEngine;

namespace KuroAka
{
    public class EnemyHitboxDamage : MonoBehaviour
    {
        private const int k_overlapMax = 24;

        [SerializeField] private EnemyController m_owner;
        [SerializeField] private Vector3 m_halfExtents = new Vector3(0.7f, 0.6f, 0.8f);
        [SerializeField] private LayerMask m_targetMask = ~0;

        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];

        private void Awake()
        {
            if (m_owner == null)
            {
                m_owner = GetComponentInParent<EnemyController>();
            }
        }

        public void ApplyDamage(float damage)
        {
            if (m_owner == null)
            {
                return;
            }

            int count = Physics.OverlapBoxNonAlloc(
                transform.position,
                m_halfExtents,
                m_overlapBuffer,
                transform.rotation,
                m_targetMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = m_overlapBuffer[i];
                if (hit == null || hit.transform.IsChildOf(m_owner.transform))
                {
                    continue;
                }

                Damageable damageable = hit.GetComponentInParent<Damageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }

                damageable.TryApplyDamage(Mathf.Max(0f, damage), m_owner.gameObject);
            }
        }
    }
}
