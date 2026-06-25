namespace KuroAka
{
    public readonly struct EnemyVariantContext
    {
        public EnemyVariantContext(EnemyVariantKind kind, int phaseIndex)
        {
            Kind = kind;
            PhaseIndex = phaseIndex;
        }

        public EnemyVariantKind Kind { get; }
        public int PhaseIndex { get; }
    }

    public enum EnemyVariantKind
    {
        Boss = 0,
        Elite = 1,
        Grunt = 2,
    }
}
