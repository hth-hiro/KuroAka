using UnityEngine;

namespace KuroAka
{
    public abstract class EnemyAttackPatternBase : MonoBehaviour, IEnemyAttackPattern
    {
        public abstract void OnActivated(EnemyVariantContext context);

        public abstract bool TryPerformAttack(EnemyController controller);

        public virtual void OnAttackCompleted()
        {
        }
    }
}
