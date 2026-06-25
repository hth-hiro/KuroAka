namespace KuroAka
{
    public static class BossPatternTimingDefaults
    {
        public static BossPatternTimingData Melee0002()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.4f;
            data.ActiveSeconds = 0.2f;
            data.RecoverySeconds = 0.6f;
            data.DamageMultiplier = 1f;
            return data;
        }

        public static BossPatternTimingData Projectile1002()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.6f;
            data.ActiveSeconds = 0.05f;
            data.RecoverySeconds = 0.5f;
            data.DamageMultiplier = 1.2f;
            return data;
        }

        public static BossPatternTimingData Stealth1003()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.5f;
            data.ActiveSeconds = 1.5f;
            data.RecoverySeconds = 0.4f;
            data.DamageMultiplier = 0f;
            return data;
        }

        public static BossPatternTimingData Charge1004()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.7f;
            data.ActiveSeconds = 0.4f;
            data.RecoverySeconds = 0.8f;
            data.DamageMultiplier = 1.5f;
            return data;
        }

        public static BossPatternTimingData DiveSlam1005()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.7f;
            data.ActiveSeconds = 0.3f;
            data.RecoverySeconds = 1f;
            data.DamageMultiplier = 1.8f;
            return data;
        }

        public static BossPatternTimingData TripleProjectile1008()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.5f;
            data.ActiveSeconds = 0.05f;
            data.RecoverySeconds = 1f;
            data.DamageMultiplier = 1.2f;
            return data;
        }

        public static BossPatternTimingData JumpShockwave1009()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.6f;
            data.ActiveSeconds = 0.8f;
            data.RecoverySeconds = 0.5f;
            data.DamageMultiplier = 2f;
            return data;
        }

        public static BossPatternTimingData Afterimage1010()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.4f;
            data.ActiveSeconds = 1.4f;
            data.RecoverySeconds = 0.5f;
            data.DamageMultiplier = 1.8f;
            return data;
        }

        public static BossPatternTimingData Summon0001()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 1.5f;
            data.ActiveSeconds = 0.5f;
            data.RecoverySeconds = 1f;
            data.DamageMultiplier = 0f;
            return data;
        }

        public static BossPatternTimingData Evade1001()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.1f;
            data.ActiveSeconds = 0.3f;
            data.RecoverySeconds = 0.4f;
            data.DamageMultiplier = 0f;
            return data;
        }

        public static BossPatternTimingData Charging1006()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 3f;
            data.ActiveSeconds = 0.5f;
            data.RecoverySeconds = 1.5f;
            data.DamageMultiplier = 2.3f;
            return data;
        }

        public static BossPatternTimingData Combo1007()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0.5f;
            data.ActiveSeconds = 0.5f;
            data.RecoverySeconds = 0.7f;
            data.DamageMultiplier = 1f;
            return data;
        }

        public static BossPatternTimingData CloneFinale1011()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 3.5f;
            data.ActiveSeconds = 12f;
            data.RecoverySeconds = 0f;
            data.DamageMultiplier = 1.2f;
            return data;
        }

        public static BossPatternTimingData CloneFinale1011FailureRecovery()
        {
            BossPatternTimingData data = new BossPatternTimingData();
            data.WindupSeconds = 0f;
            data.ActiveSeconds = 0f;
            data.RecoverySeconds = 2f;
            data.DamageMultiplier = 0f;
            return data;
        }
    }
}
