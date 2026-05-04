using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace KuroAka
{
    public class RankRecordSaveService
    {
        private const string k_unknownStageId = "UnknownStage";
        private const string k_prototypeStage1 = "PrototypeStage1";
        private const string k_testInGamePlay = "TestInGamePlay";

        private readonly string m_fileName = "rank-history.json";

        public RankSavedRecordData SaveStageResult(string stageId, RankResult result)
        {
            if (result == null)
            {
                return null;
            }

            RankHistorySaveData saveData = Load();
            string normalizedStageId = NormalizeStageId(stageId);
            RankSavedRecordData savedRecord = RankSavedRecordData.Create(normalizedStageId, result, DateTime.UtcNow);
            StageRankHistoryData stageHistory = GetOrCreateStageHistory(saveData, normalizedStageId);

            stageHistory.RecentRecord = new RankSavedRecordData(savedRecord);

            if (stageHistory.BestRecord == null || savedRecord.TotalScore > stageHistory.BestRecord.TotalScore)
            {
                stageHistory.BestRecord = new RankSavedRecordData(savedRecord);
            }

            Save(saveData);
            return new RankSavedRecordData(savedRecord);
        }

        public bool TryGetRecentRecord(string stageId, out RankSavedRecordData record)
        {
            RankHistorySaveData saveData = Load();
            string normalizedStageId = NormalizeStageId(stageId);

            if (TryGetRecentRecord(saveData, normalizedStageId, out record))
            {
                return true;
            }

            string fallbackStageId = GetFallbackStageId(normalizedStageId);
            if (string.IsNullOrEmpty(fallbackStageId))
            {
                record = null;
                return false;
            }

            return TryGetRecentRecord(saveData, fallbackStageId, out record);
        }

        public bool TryGetBestRecord(string stageId, out RankSavedRecordData record)
        {
            RankHistorySaveData saveData = Load();
            string normalizedStageId = NormalizeStageId(stageId);

            if (TryGetBestRecord(saveData, normalizedStageId, out record))
            {
                return true;
            }

            string fallbackStageId = GetFallbackStageId(normalizedStageId);
            if (string.IsNullOrEmpty(fallbackStageId))
            {
                record = null;
                return false;
            }

            return TryGetBestRecord(saveData, fallbackStageId, out record);
        }

        public RankHistorySaveData Load()
        {
            if (!Exists())
            {
                return CreateDefaultData();
            }

            try
            {
                string json = File.ReadAllText(GetFilePath());
                if (string.IsNullOrWhiteSpace(json))
                {
                    return CreateDefaultData();
                }

                RankHistorySaveData saveData = JsonUtility.FromJson<RankHistorySaveData>(json);
                if (saveData == null)
                {
                    return CreateDefaultData();
                }

                if (saveData.StageHistories == null)
                {
                    saveData.StageHistories = new List<StageRankHistoryData>();
                }

                return saveData;
            }
            catch (Exception exception)
            {
                KuLogger.LogWarning(string.Format("RankRecordSaveService: Failed to load rank history. {0}", exception.Message));
                return CreateDefaultData();
            }
        }

        public void Save(RankHistorySaveData saveData)
        {
            RankHistorySaveData targetData = saveData ?? new RankHistorySaveData();
            if (targetData.StageHistories == null)
            {
                targetData.StageHistories = new List<StageRankHistoryData>();
            }

            try
            {
                string json = JsonUtility.ToJson(targetData, true);
                if (string.IsNullOrWhiteSpace(json))
                {
                    KuLogger.LogWarning("RankRecordSaveService: Generated json is empty.");
                    return;
                }

                File.WriteAllText(GetFilePath(), json);
            }
            catch (Exception exception)
            {
                KuLogger.LogError(string.Format("RankRecordSaveService: Failed to save rank history. {0}", exception.Message));
            }
        }

        public bool Exists()
        {
            return File.Exists(GetFilePath());
        }

        private StageRankHistoryData GetOrCreateStageHistory(RankHistorySaveData saveData, string stageId)
        {
            StageRankHistoryData stageHistory = FindStageHistory(saveData, stageId);
            if (stageHistory != null)
            {
                return stageHistory;
            }

            stageHistory = new StageRankHistoryData
            {
                StageId = stageId
            };
            saveData.StageHistories.Add(stageHistory);
            return stageHistory;
        }

        private StageRankHistoryData FindStageHistory(RankHistorySaveData saveData, string stageId)
        {
            List<StageRankHistoryData> stageHistories = saveData.StageHistories;
            for (int i = 0; i < stageHistories.Count; i++)
            {
                StageRankHistoryData stageHistory = stageHistories[i];
                if (string.Equals(stageHistory.StageId, stageId, StringComparison.Ordinal))
                {
                    return stageHistory;
                }
            }

            return null;
        }

        private bool TryGetRecentRecord(RankHistorySaveData saveData, string stageId, out RankSavedRecordData record)
        {
            StageRankHistoryData stageHistory = FindStageHistory(saveData, stageId);
            if (stageHistory == null || stageHistory.RecentRecord == null)
            {
                record = null;
                return false;
            }

            record = new RankSavedRecordData(stageHistory.RecentRecord);
            return true;
        }

        private bool TryGetBestRecord(RankHistorySaveData saveData, string stageId, out RankSavedRecordData record)
        {
            StageRankHistoryData stageHistory = FindStageHistory(saveData, stageId);
            if (stageHistory == null || stageHistory.BestRecord == null)
            {
                record = null;
                return false;
            }

            record = new RankSavedRecordData(stageHistory.BestRecord);
            return true;
        }

        private string GetFilePath()
        {
            return Path.Combine(Application.persistentDataPath, m_fileName);
        }

        private RankHistorySaveData CreateDefaultData()
        {
            return new RankHistorySaveData();
        }

        private string NormalizeStageId(string stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId))
            {
                return k_unknownStageId;
            }

            return stageId.Trim();
        }

        private string GetFallbackStageId(string stageId)
        {
            if (string.Equals(stageId, k_prototypeStage1, StringComparison.Ordinal))
            {
                return k_testInGamePlay;
            }

            return string.Empty;
        }
    }
}