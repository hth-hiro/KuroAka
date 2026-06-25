using UnityEngine;

namespace KuroAka
{
    public sealed class BossAfterimageGhost : MonoBehaviour
    {
        private const int k_overlapMax = 8;
        private EnemyController m_owner;
        private float m_remainingLifetime;
        private float m_attackRadius;
        private float m_damage;
        private BossPlayerHitReactionKind m_hitReaction;
        private bool m_hasAttacked;
        private readonly Collider[] m_overlapBuffer = new Collider[k_overlapMax];
        public void Initialize(
            EnemyController owner,
            float damage,
            float lifetime,
            float attackRadius,
            BossPlayerHitReactionKind hitReaction)
        {
            m_owner = owner;
            m_damage = Mathf.Max(0f, damage);
            m_remainingLifetime = Mathf.Max(0.05f, lifetime);
            m_attackRadius = Mathf.Max(0.1f, attackRadius);
            m_hitReaction = hitReaction;
            m_hasAttacked = false;
        }

        private void Update()
        {
            m_remainingLifetime -= GameplayTime.GetDeltaTime(GameplayTimeDomain.Enemy);
            if (m_remainingLifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            TryProximityAttack();
        }

        private void TryProximityAttack()
        {
            if (m_hasAttacked || m_owner == null)
            {
                return;
            }
            LayerMask targetMask = m_owner.Config.TargetMask;
            int hitCount = BossCombatRadialDamage.ApplyCircle(
                transform.position,
                m_attackRadius,
                m_overlapBuffer,
                targetMask,
                m_damage,
                m_owner.gameObject,
                m_hitReaction);
            if (hitCount > 0)
            {
                m_hasAttacked = true;
            }
        }
    }
}
