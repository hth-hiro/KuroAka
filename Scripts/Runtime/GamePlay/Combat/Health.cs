using System;
using UnityEngine;
using UnityEngine.Events;

// 체력 수치와 사망 처리를 담당. 외부 피해는 Damageable 을 통해 들어오는 것을 권장.
namespace KuroAka
{
    public class Health : MonoBehaviour
    {
        [SerializeField] private float m_maxHealth = 100f;

        private float m_currentHealth;
        private bool m_isAlive = true;

        public event Action<float, float> OnHealthChanged;

        public bool IsAlive => m_isAlive;
        public float CurrentHealth => m_currentHealth;
        public float MaxHealth => m_maxHealth;

        private void Awake()
        {
            m_currentHealth = m_maxHealth;
            NotifyHealthChanged();
        }

        // 피해를 적용한다. 이번 적용으로 사망했으면 true.
        public bool ApplyDamage(float damage)
        {
            if (!m_isAlive || damage <= 0f)
            {
                return false;
            }

            m_currentHealth -= damage;
            NotifyHealthChanged();
            if (m_currentHealth > 0f)
            {
                return false;
            }

            m_currentHealth = 0f;
            m_isAlive = false;
            return true;
        }

        public void ApplyHeal(float amount)
        {
            if (!m_isAlive || amount <= 0f)
            {
                return;
            }

            m_currentHealth = Mathf.Min(m_maxHealth, m_currentHealth + amount);
            NotifyHealthChanged();
        }

        public void ResetHealth()
        {
            m_currentHealth = m_maxHealth;
            m_isAlive = true;
            NotifyHealthChanged();
        }

        public void ConfigureMaxHealth(float maxHealth, bool refillToFull)
        {
            m_maxHealth = Mathf.Max(1f, maxHealth);
            if (refillToFull)
            {
                m_currentHealth = m_maxHealth;
                m_isAlive = true;
            }
            else
            {
                m_currentHealth = Mathf.Min(m_currentHealth, m_maxHealth);
            }

            NotifyHealthChanged();
        }

        private void NotifyHealthChanged()
        {
            OnHealthChanged?.Invoke(m_currentHealth, m_maxHealth);
        }
    }
}