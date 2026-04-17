using UnityEngine;
using UnityEngine.Events;

// 체력 수치·사망 처리. 외부 피해는 Damageable 을 통해 들어오는 것을 권장.
namespace KuroAka
{
    public class Health : MonoBehaviour
    {
        [SerializeField] private float m_maxHealth = 100f;
        [SerializeField] private UnityEvent m_onDeath;

        private float m_currentHealth;
        private bool m_isAlive = true;

        public bool IsAlive => m_isAlive;
        public float CurrentHealth => m_currentHealth;
        public float MaxHealth => m_maxHealth;

        private void Awake()
        {
            m_currentHealth = m_maxHealth;
        }

        // 피해를 적용한다. 이번 적용으로 사망했으면 true.
        public bool ApplyDamage(float damage)
        {
            if (!m_isAlive || damage <= 0f)
            {
                return false;
            }

            m_currentHealth -= damage;
            if (m_currentHealth > 0f)
            {
                return false;
            }

            m_currentHealth = 0f;
            m_isAlive = false;
            m_onDeath?.Invoke();
            return true;
        }

        public void ApplyHeal(float amount)
        {
            if (!m_isAlive || amount <= 0f)
            {
                return;
            }

            m_currentHealth = Mathf.Min(m_maxHealth, m_currentHealth + amount);
        }

        public void ResetHealth()
        {
            m_currentHealth = m_maxHealth;
            m_isAlive = true;
        }
    }
}