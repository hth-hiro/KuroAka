using System;

namespace KuroAka
{
    [Flags]
    public enum PassiveTargetTier
    {
        None = 0,
        Grunt = 1,
        Elite = 2,
        Boss = 4,
        All = Grunt | Elite | Boss,
    }
}
