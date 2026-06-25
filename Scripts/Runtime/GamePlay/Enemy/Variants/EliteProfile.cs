using UnityEngine;

namespace KuroAka
{
    [CreateAssetMenu(fileName = "EliteProfile", menuName = "KuroAka/Enemy/Elite Profile")]
    public sealed class EliteProfile : ScriptableObject
    {
        [SerializeField] private float m_maxHealthMultiplier = 1.5f;
        [SerializeField] private float m_moveSpeedMultiplier = 1.1f;
        [SerializeField] private float m_attackCooldownMultiplier = 0.85f;

        public float MaxHealthMultiplier => m_maxHealthMultiplier;
        public float MoveSpeedMultiplier => m_moveSpeedMultiplier;
        public float AttackCooldownMultiplier => m_attackCooldownMultiplier;
    }
}
