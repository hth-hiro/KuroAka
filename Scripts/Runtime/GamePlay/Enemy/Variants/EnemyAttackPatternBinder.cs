using UnityEngine;

namespace KuroAka
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyController))]
    public sealed class EnemyAttackPatternBinder : MonoBehaviour
    {
        [SerializeField] private EnemyAttackPatternBase m_pattern;

        public bool TryPerformAttackOverride(EnemyController controller)
        {
            if (m_pattern == null)
            {
                return false;
            }

            return m_pattern.TryPerformAttack(controller);
        }

        public void NotifyAttackCycleCompleted()
        {
            if (m_pattern == null)
            {
                return;
            }

            m_pattern.OnAttackCompleted();
        }
    }
}
