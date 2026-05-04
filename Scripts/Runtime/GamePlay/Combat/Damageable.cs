using System;
using UnityEngine;

// 피해 파이프라인: 무적·배율 적용 후 Health 에 반영.
namespace KuroAka
{
    [RequireComponent(typeof(Health))]
    public class Damageable : MonoBehaviour
    {
        public readonly struct DamageAppliedInfo
        {
            public DamageAppliedInfo(GameObject attacker, GameObject target, float damage, bool isHeadshot, bool killed)
            {
                Attacker = attacker;
                Target = target;
                Damage = damage;
                IsHeadshot = isHeadshot;
                Killed = killed;
            }

            public GameObject Attacker { get; }
            public GameObject Target { get; }
            public float Damage { get; }
            public bool IsHeadshot { get; }
            public bool Killed { get; }
        }

        public static event Action<DamageAppliedInfo> OnDamageApplied;

        [SerializeField] private bool m_invulnerable;
        [SerializeField] private float m_damageMultiplier = 1f;

        private Health m_health;

        private void Awake()
        {
            m_health = GetComponent<Health>();
        }

        public bool IsAlive => m_health.IsAlive;

        public bool TryApplyDamage(float baseDamage, GameObject attacker)
        {
            return TryApplyDamage(baseDamage, attacker, null, false);
        }

        public bool TryApplyDamage(float baseDamage, GameObject attacker, Collider hitCollider)
        {
            return TryApplyDamage(baseDamage, attacker, hitCollider, false);
        }

        public bool TryApplyDamage(float baseDamage, GameObject attacker, Collider hitCollider, bool isHeadshot)
        {
            if (!m_health.IsAlive || m_invulnerable || baseDamage <= 0f)
            {
                return false;
            }

            _ = hitCollider;
            float finalDamage = baseDamage * m_damageMultiplier;
            bool killed = m_health.ApplyDamage(finalDamage);
            OnDamageApplied?.Invoke(new DamageAppliedInfo(attacker, gameObject, finalDamage, isHeadshot, killed));
            return killed;
        }
    }
}