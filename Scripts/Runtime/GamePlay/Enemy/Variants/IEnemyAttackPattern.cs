namespace KuroAka
{
    public interface IEnemyAttackPattern
    {
        void OnActivated(EnemyVariantContext context);

        bool TryPerformAttack(EnemyController controller);

        void OnAttackCompleted();
    }
}
