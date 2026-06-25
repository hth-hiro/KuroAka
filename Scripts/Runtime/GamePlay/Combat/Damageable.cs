using System;
using System.Collections.Generic;
using UnityEngine;

// 피해 파이프라인: 무적·배율 적용 후 Health 에 반영.
namespace KuroAka
{
    [RequireComponent(typeof(Health))]
    public class Damageable : MonoBehaviour
    {
        public readonly struct DamageAttemptInfo
        {
            public DamageAttemptInfo(GameObject attacker, GameObject target, float baseDamage, Collider hitCollider, bool isHeadshot)
            {
                Attacker = attacker;
                Target = target;
                BaseDamage = baseDamage;
                HitCollider = hitCollider;
                IsHeadshot = isHeadshot;
            }

            public GameObject Attacker { get; }
            public GameObject Target { get; }
            public float BaseDamage { get; }
            public Collider HitCollider { get; }
            public bool IsHeadshot { get; }
        }

        public readonly struct DamageAppliedInfo
        {
            public DamageAppliedInfo(
                GameObject attacker,
                GameObject target,
                float damage,
                bool isHeadshot,
                bool isExecution,
                bool killed)
            {
                Attacker = attacker;
                Target = target;
                Damage = damage;
                IsHeadshot = isHeadshot;
                IsExecution = isExecution;
                Killed = killed;
            }

            public GameObject Attacker { get; }
            public GameObject Target { get; }
            public float Damage { get; }
            public bool IsHeadshot { get; }
            public bool IsExecution { get; }
            public bool Killed { get; }
        }

        public interface IDamageInterceptor
        {
            bool TryIntercept(DamageAttemptInfo info);
        }

        public static event Action<DamageAppliedInfo> OnDamageApplied;
        private static readonly List<IDamageInterceptor> s_interceptors = new();
        private static bool s_isGlobalDamageBlocked;

        [SerializeField] private bool m_invulnerable;
        [SerializeField] private float m_damageMultiplier = 1f;

        private Health m_health;

        private void Awake()
        {
            m_health = GetComponent<Health>();
        }

        public bool IsAlive => m_health.IsAlive;

        public bool IsInvulnerable => m_invulnerable;

        public void SetInvulnerable(bool invulnerable)
        {
            m_invulnerable = invulnerable;
        }

        public static void RegisterInterceptor(IDamageInterceptor interceptor)
        {
            if (interceptor == null || s_interceptors.Contains(interceptor))
            {
                return;
            }

            s_interceptors.Add(interceptor);
        }

        public static void UnregisterInterceptor(IDamageInterceptor interceptor)
        {
            if (interceptor == null)
            {
                return;
            }

            s_interceptors.Remove(interceptor);
        }

        public static void SetGlobalDamageBlocked(bool isBlocked)
        {
            s_isGlobalDamageBlocked = isBlocked;
        }

        public bool TryApplyDamage(float baseDamage, GameObject attacker)
        {
            return TryApplyDamage(baseDamage, attacker, null, false, false, out _);
        }

        public bool TryApplyDamage(float baseDamage, GameObject attacker, Collider hitCollider)
        {
            return TryApplyDamage(baseDamage, attacker, hitCollider, false, false, out _);
        }

        public bool TryApplyDamage(float baseDamage, GameObject attacker, Collider hitCollider, bool isHeadshot)
        {
            return TryApplyDamage(baseDamage, attacker, hitCollider, isHeadshot, false, out _);
        }

        public bool TryApplyDamage(
            float baseDamage,
            GameObject attacker,
            Collider hitCollider,
            bool isHeadshot,
            out bool killed)
        {
            return TryApplyDamage(baseDamage, attacker, hitCollider, isHeadshot, false, out killed);
        }

        public bool TryApplyDamage(
            float baseDamage,
            GameObject attacker,
            Collider hitCollider,
            bool isHeadshot,
            bool isExecution,
            out bool killed)
        {
            killed = false;
            if (!m_health.IsAlive || baseDamage <= 0f)
            {
                return false;
            }

            DamageAttemptInfo attemptInfo = new DamageAttemptInfo(attacker, gameObject, baseDamage, hitCollider, isHeadshot);
            for (int i = 0; i < s_interceptors.Count; i++)
            {
                if (s_interceptors[i] != null && s_interceptors[i].TryIntercept(attemptInfo))
                {
                    return false;
                }
            }

            EnemyController bossController = GetComponentInParent<EnemyController>();
            if (bossController != null && bossController.IsBossFinaleExecutionReady())
            {
                return false;
            }

            if (s_isGlobalDamageBlocked || m_invulnerable)
            {
                return false;
            }

            _ = hitCollider;
            float finalDamage = baseDamage * m_damageMultiplier;
            killed = m_health.ApplyDamage(finalDamage);
            OnDamageApplied?.Invoke(new DamageAppliedInfo(attacker, gameObject, finalDamage, isHeadshot, isExecution, killed));
            return true;
        }
    }
}