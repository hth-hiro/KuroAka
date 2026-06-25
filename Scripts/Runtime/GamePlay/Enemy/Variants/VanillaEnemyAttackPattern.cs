using UnityEngine;

namespace KuroAka
{
    public sealed class VanillaEnemyAttackPattern : EnemyAttackPatternBase
    {
        public override void OnActivated(EnemyVariantContext context)
        {
        }

        public override bool TryPerformAttack(EnemyController controller)
        {
            if (controller.Config.Type == EnemyType.Ranged)
            {
                return controller.TryPerformVanillaRangedAttack();
            }

            return controller.TryPerformVanillaMeleeAttack();
        }
    }
}
