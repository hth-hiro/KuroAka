namespace KuroAka
{
    public class RankRecord
    {
        public int HeadshotKills { get; set; }
        public int SkillKills { get; set; }
        public int AerialKills { get; set; }
        public int MaxCombo { get; set; }
        public int HitCount { get; set; }
        public int DeathCount { get; set; }
        public float ClearTime { get; set; }

        public RankRecord()
        {
        }

        public RankRecord(RankRecord source)
        {
            if (source == null)
            {
                return;
            }

            HeadshotKills = source.HeadshotKills;
            SkillKills = source.SkillKills;
            AerialKills = source.AerialKills;
            MaxCombo = source.MaxCombo;
            HitCount = source.HitCount;
            DeathCount = source.DeathCount;
            ClearTime = source.ClearTime;
        }

        public void Reset()
        {
            HeadshotKills = 0;
            SkillKills = 0;
            AerialKills = 0;
            MaxCombo = 0;
            HitCount = 0;
            DeathCount = 0;
            ClearTime = 0f;
        }
    }
}