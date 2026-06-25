using UnityEngine;

namespace KuroAka
{
    public static class PassiveTargetResolver
    {
        public static PassiveTargetTier GetTier(GameObject targetRoot)
        {
            if (targetRoot == null)
            {
                return PassiveTargetTier.None;
            }

            if (targetRoot.GetComponent<BossOrchestrator>() != null)
            {
                return PassiveTargetTier.Boss;
            }

            if (targetRoot.GetComponent<EliteEnemyModifier>() != null)
            {
                return PassiveTargetTier.Elite;
            }

            return PassiveTargetTier.Grunt;
        }

        public static bool IsEligible(GameObject targetRoot, PassiveTargetTier allowedTiers)
        {
            if (targetRoot == null || allowedTiers == PassiveTargetTier.None)
            {
                return false;
            }

            PassiveTargetTier tier = GetTier(targetRoot);
            return (allowedTiers & tier) != 0;
        }
    }
}
