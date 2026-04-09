using UnityEngine;

// 피해 파이프라인: 무적·배율 적용 후 Health 에 반영.
namespace KuroAka
{
    [RequireComponent(typeof(Health))]
    public class Damageable : MonoBehaviour
    {
        [SerializeField] private bool m_invulnerable;
        [SerializeField] private float m_damageMultiplier = 1f;

        private Health m_health;

        private void Awake()
        {
            m_health = GetComponent<Health>();
        }

        public bool IsAlive => m_health.IsAlive;

        public bool TryApplyDamage(float baseDamage, GameObject _)
        {
            if (!m_health.IsAlive || m_invulnerable || baseDamage <= 0f)
            {
                return false;
            }

            float finalDamage = baseDamage * m_damageMultiplier;
            return m_health.ApplyDamage(finalDamage);
        }
    }
}