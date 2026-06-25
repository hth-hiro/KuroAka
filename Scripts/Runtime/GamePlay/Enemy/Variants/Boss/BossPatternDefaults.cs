using UnityEngine;

namespace KuroAka
{
    public static class BossPatternDefaults
    {
        private const int k_phase0Mask = 1;
        private const int k_phase1Mask = 2;
        private const int k_allPhasesMask = 3;

        public static BossGlobalRuleData CreateGlobalRules()
        {
            BossGlobalRuleData data = new BossGlobalRuleData();
            data.MoveGroupCooldownSeconds = 2f;
            data.FinaleHealthThreshold01 = 0.05f;
            data.RuleCWeightMultiplier = 0.3f;
            data.RuleCBoostTieBreakOffset = 8;
            data.ChaseCombatIdleIntervalSeconds = 0.25f;
            return data;
        }

        public static BossFsmTierGateData[] CreateGongsanFsmTierGates()
        {
            return new BossFsmTierGateData[]
            {
                new BossFsmTierGateData
                {
                    Tier = 0,
                    RequiredChecks = BossFsmTierGateCheck.PhaseAtLeast | BossFsmTierGateCheck.HealthAtMost,
                    MinPhaseIndex = 1,
                    MaxHealthRatio01 = 0.05f,
                },
                new BossFsmTierGateData
                {
                    Tier = 1,
                    RequiredChecks = BossFsmTierGateCheck.PlayerThreat,
                    ThreatMaxAgeSeconds = 0.35f,
                },
                new BossFsmTierGateData
                {
                    Tier = 2,
                    RequiredChecks = BossFsmTierGateCheck.MinDistance,
                    MinDistance = 7f,
                },
                new BossFsmTierGateData
                {
                    Tier = 3,
                    RequiredChecks = BossFsmTierGateCheck.InCastRange,
                },
            };
        }

        public static BossPatternActivationData[] CreateGongsanActivationTable()
        {
            return new BossPatternActivationData[]
            {
                CreateActivation(BossPatternIds.CloneFinale, 0, 1, 0f, false, k_phase1Mask),
                CreateActivation(BossPatternIds.Evade, 1, 2, 8f, true, k_allPhasesMask, 5f, -1f),
                CreateActivation(BossPatternIds.Stealth, 2, 3, 4f, true, k_allPhasesMask, 7f, -1f, requirePlayerAbove: true),
                CreateActivation(BossPatternIds.DiveSlam, 2, 4, 8f, false, k_allPhasesMask, 7f, -1f, requirePlayerBelow: true),
                // Rule B: 이동그룹 = 1001, 1003, 1004, 1010 only (1005 제외)
                CreateActivation(BossPatternIds.Charge, 2, 5, 7f, true, k_phase0Mask, 7f, 15f, requireSameFloor: true),
                CreateActivation(BossPatternIds.Afterimage, 2, 6, 14f, true, k_phase1Mask, 7f, -1f, requireSameFloor: true),
                CreateActivation(BossPatternIds.Charging, 3, 7, 30f, false, k_allPhasesMask),
                CreateActivation(BossPatternIds.Combo, 3, 8, 8f, false, k_allPhasesMask, -1f, 3.5f),
                CreateActivation(
                    BossPatternIds.JumpShockwave,
                    3,
                    9,
                    12f,
                    false,
                    k_phase1Mask,
                    10f,
                    -1f,
                    requirePlayerAboveOrMinDistance: true),
                CreateActivation(BossPatternIds.Projectile, 3, 10, 4f, false, k_phase0Mask, 4f, 12f, requireAllMoveOnCooldown: true),
                CreateActivation(BossPatternIds.TripleProjectile, 3, 11, 6f, false, k_phase1Mask, 4f, 20f),
                CreateActivation(BossPatternIds.Summon, 3, 12, 45f, false, k_allPhasesMask, requireNoAdds: true),
                CreateActivation(BossPatternIds.MeleeAttack, 3, 13, 1.5f, false, k_allPhasesMask, -1f, 2.5f),
            };
        }

        public static void MergeFsmTierGateFromDefaults(
            ref BossFsmTierGateData entry,
            BossFsmTierGateData defaults)
        {
            entry.RequiredChecks = defaults.RequiredChecks;

            if (defaults.ThreatMaxAgeSeconds > 0f)
            {
                entry.ThreatMaxAgeSeconds = defaults.ThreatMaxAgeSeconds;
            }

            if (defaults.MinDistance >= 0f)
            {
                entry.MinDistance = defaults.MinDistance;
            }

            if (defaults.MinPhaseIndex > 0)
            {
                entry.MinPhaseIndex = defaults.MinPhaseIndex;
            }

            if (defaults.MaxHealthRatio01 > 0f)
            {
                entry.MaxHealthRatio01 = defaults.MaxHealthRatio01;
            }
        }

        public static void MergeActivationEntryFromDefaults(
            ref BossPatternActivationData entry,
            BossPatternActivationData defaults)
        {
            entry.IsMoveGroup = defaults.IsMoveGroup;
            entry.RequirePlayerAbove = defaults.RequirePlayerAbove;
            entry.RequirePlayerBelow = defaults.RequirePlayerBelow;
            entry.RequireSameFloor = defaults.RequireSameFloor;
            entry.FloorHeightTolerance = defaults.FloorHeightTolerance;
            entry.RequireAllMovePatternsOnCooldown = defaults.RequireAllMovePatternsOnCooldown;
            entry.RequireNoSummonedAdds = defaults.RequireNoSummonedAdds;
            entry.RequirePlayerAboveOrMinDistance = defaults.RequirePlayerAboveOrMinDistance;

            if (defaults.MinDistance >= 0f)
            {
                entry.MinDistance = defaults.MinDistance;
            }

            if (defaults.MaxDistance >= 0f)
            {
                entry.MaxDistance = defaults.MaxDistance;
            }
        }

        private static BossPatternActivationData CreateActivation(
            int patternId,
            int priorityTier,
            int tieBreakOrder,
            float cooldown,
            bool isMoveGroup,
            int phaseMask,
            float minDistance = -1f,
            float maxDistance = -1f,
            bool requirePlayerAbove = false,
            bool requirePlayerBelow = false,
            bool requireSameFloor = false,
            bool requireAllMoveOnCooldown = false,
            bool requireNoAdds = false,
            bool requirePlayerAboveOrMinDistance = false)
        {
            BossPatternActivationData data = new BossPatternActivationData();
            data.PatternId = patternId;
            data.PriorityTier = priorityTier;
            data.TieBreakOrder = tieBreakOrder;
            data.CooldownSeconds = cooldown;
            data.IsMoveGroup = isMoveGroup;
            data.AllowedPhaseMask = phaseMask;
            data.MinDistance = minDistance;
            data.MaxDistance = maxDistance;
            data.RequirePlayerAbove = requirePlayerAbove;
            data.RequirePlayerBelow = requirePlayerBelow;
            data.RequireSameFloor = requireSameFloor;
            data.FloorHeightTolerance = 0.5f;
            data.RequireAllMovePatternsOnCooldown = requireAllMoveOnCooldown;
            data.RequireNoSummonedAdds = requireNoAdds;
            data.RequirePlayerAboveOrMinDistance = requirePlayerAboveOrMinDistance;
            return data;
        }
    }
}
