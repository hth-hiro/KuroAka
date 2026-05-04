using System;
using System.Collections.Generic;

namespace KuroAka
{
    [Serializable]
    public class RankHistorySaveData
    {
        public List<StageRankHistoryData> StageHistories = new List<StageRankHistoryData>();
    }

    [Serializable]
    public class StageRankHistoryData
    {
        public string StageId;
        public RankSavedRecordData RecentRecord;
        public RankSavedRecordData BestRecord;
    }

    [Serializable]
    public class RankSavedRecordData
    {
        public string StageId;
        public int TotalScore;
        public string Grade;
        public int RewardCurrency;
        public int HeadshotKills;
        public int SkillKills;
        public int AerialKills;
        public int MaxCombo;
        public int HitCount;
        public int DeathCount;
        public float ClearTime;
        public string PlayedAtUtc;

        public RankSavedRecordData()
        {
        }

        public RankSavedRecordData(RankSavedRecordData source)
        {
            if (source == null)
            {
                return;
            }

            StageId = source.StageId;
            TotalScore = source.TotalScore;
            Grade = source.Grade;
            RewardCurrency = source.RewardCurrency;
            HeadshotKills = source.HeadshotKills;
            SkillKills = source.SkillKills;
            AerialKills = source.AerialKills;
            MaxCombo = source.MaxCombo;
            HitCount = source.HitCount;
            DeathCount = source.DeathCount;
            ClearTime = source.ClearTime;
            PlayedAtUtc = source.PlayedAtUtc;
        }

        public static RankSavedRecordData Create(string stageId, RankResult result, DateTime playedAtUtc)
        {
            RankRecord record = result.OriginalRecord;
            return new RankSavedRecordData
            {
                StageId = stageId,
                TotalScore = result.TotalScore,
                Grade = result.Grade.ToString(),
                RewardCurrency = result.RewardCurrency,
                HeadshotKills = record != null ? record.HeadshotKills : 0,
                SkillKills = record != null ? record.SkillKills : 0,
                AerialKills = record != null ? record.AerialKills : 0,
                MaxCombo = record != null ? record.MaxCombo : 0,
                HitCount = record != null ? record.HitCount : 0,
                DeathCount = record != null ? record.DeathCount : 0,
                ClearTime = record != null ? record.ClearTime : 0f,
                PlayedAtUtc = playedAtUtc.ToString("O")
            };
        }
    }
}