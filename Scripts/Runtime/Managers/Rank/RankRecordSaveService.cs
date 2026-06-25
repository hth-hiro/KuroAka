using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public class RankRecordSaveService
    {
        private const string k_unknownStageId = "UnknownStage";
        private const int k_maxRecentRecordCapacity = 20;
        private const int k_firstSlotIndex = 1;
        private const string k_legacyFileName = "rank-history.json";

        private readonly JsonSaveFileService<RankHistorySaveData> m_legacySaveFileService;
        private readonly JsonSaveFileService<RankHistorySaveData>[] m_slotSaveFileServices = new JsonSaveFileService<RankHistorySaveData>[SaveSlotSaveService.SlotCount];

        public RankRecordSaveService()
        {
            m_legacySaveFileService = new JsonSaveFileService<RankHistorySaveData>(
                k_legacyFileName,
                "RankRecordSaveService",
                CreateDefaultData,
                Sanitize);

            for (int i = 0; i < SaveSlotSaveService.SlotCount; i++)
            {
                int slotIndex = i + k_firstSlotIndex;
                m_slotSaveFileServices[i] = new JsonSaveFileService<RankHistorySaveData>(
                    CreateSlotFileName(slotIndex),
                    string.Format("RankRecordSaveService[{0}]", slotIndex),
                    CreateDefaultData,
                    Sanitize);
            }
        }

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

            EnsureRecentRecords(stageHistory);
            stageHistory.RecentRecords.Insert(0, new RankSavedRecordData(savedRecord));
            TrimRecentRecords(stageHistory.RecentRecords, k_maxRecentRecordCapacity);
            SynchronizeLegacyRecentRecord(stageHistory);

            if (stageHistory.BestRecord == null || savedRecord.TotalScore > stageHistory.BestRecord.TotalScore)
            {
                stageHistory.BestRecord = new RankSavedRecordData(savedRecord);
            }

            EnsureBestMetrics(stageHistory);
            UpdateBestMetrics(stageHistory.BestMetrics, savedRecord);

            Save(saveData);
            return new RankSavedRecordData(savedRecord);
        }

        public bool TryGetRecentRecord(string stageId, out RankSavedRecordData record)
        {
            if (!TryGetRecentRecords(stageId, out List<RankSavedRecordData> records, 1) || records.Count == 0)
            {
                record = null;
                return false;
            }

            record = records[0];
            return true;
        }

        public bool TryGetRecentRecords(string stageId, out List<RankSavedRecordData> records, int maxCount)
        {
            RankHistorySaveData saveData = Load();
            string normalizedStageId = NormalizeStageId(stageId);
            return TryGetRecentRecords(saveData, normalizedStageId, maxCount, out records);
        }

        public bool TryGetBestRecord(string stageId, out RankSavedRecordData record)
        {
            RankHistorySaveData saveData = Load();
            string normalizedStageId = NormalizeStageId(stageId);
            return TryGetBestRecord(saveData, normalizedStageId, out record);
        }

        public bool TryGetBestMetrics(string stageId, out BestMetricSummaryData bestMetrics)
        {
            RankHistorySaveData saveData = Load();
            string normalizedStageId = NormalizeStageId(stageId);
            return TryGetBestMetrics(saveData, normalizedStageId, out bestMetrics);
        }

        public RankHistorySaveData Load()
        {
            return GetActiveSaveFileService().Load();
        }

        public void Save(RankHistorySaveData saveData)
        {
            RankHistorySaveData targetData = saveData ?? new RankHistorySaveData();
            if (targetData.StageHistories == null)
            {
                targetData.StageHistories = new List<StageRankHistoryData>();
            }

            GetActiveSaveFileService().Save(targetData);
        }

        public bool Exists()
        {
            return GetActiveSaveFileService().Exists();
        }

        public bool Exists(int slotIndex)
        {
            return GetSlotSaveFileService(slotIndex).Exists();
        }

        public void Delete()
        {
            GetActiveSaveFileService().Delete();
        }

        public void Delete(int slotIndex)
        {
            GetSlotSaveFileService(slotIndex).Delete();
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

        private bool TryGetRecentRecords(RankHistorySaveData saveData, string stageId, int maxCount, out List<RankSavedRecordData> records)
        {
            StageRankHistoryData stageHistory = FindStageHistory(saveData, stageId);
            if (stageHistory == null)
            {
                records = new List<RankSavedRecordData>();
                return false;
            }

            EnsureRecentRecords(stageHistory);
            if (stageHistory.RecentRecords.Count == 0)
            {
                records = new List<RankSavedRecordData>();
                return false;
            }

            int clampedMaxCount = Mathf.Max(0, maxCount);
            int recordCount = clampedMaxCount > 0 ? Mathf.Min(clampedMaxCount, stageHistory.RecentRecords.Count) : stageHistory.RecentRecords.Count;
            records = new List<RankSavedRecordData>(recordCount);
            for (int i = 0; i < recordCount; i++)
            {
                records.Add(new RankSavedRecordData(stageHistory.RecentRecords[i]));
            }

            return records.Count > 0;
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

        private bool TryGetBestMetrics(RankHistorySaveData saveData, string stageId, out BestMetricSummaryData bestMetrics)
        {
            StageRankHistoryData stageHistory = FindStageHistory(saveData, stageId);
            if (stageHistory == null)
            {
                bestMetrics = null;
                return false;
            }

            EnsureBestMetrics(stageHistory);
            bestMetrics = new BestMetricSummaryData(stageHistory.BestMetrics);
            return HasAnyBestMetric(bestMetrics);
        }

        private RankHistorySaveData CreateDefaultData()
        {
            return new RankHistorySaveData();
        }

        private JsonSaveFileService<RankHistorySaveData> GetActiveSaveFileService()
        {
            if (!SaveSlotSelectionState.HasActiveSlot)
            {
                return m_legacySaveFileService;
            }

            return GetSlotSaveFileService(SaveSlotSelectionState.ActiveSlotIndex);
        }

        private JsonSaveFileService<RankHistorySaveData> GetSlotSaveFileService(int slotIndex)
        {
            ValidateSlotIndex(slotIndex);
            return m_slotSaveFileServices[slotIndex - k_firstSlotIndex];
        }

        private void Sanitize(RankHistorySaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            saveData.StageHistories = saveData.StageHistories ?? new List<StageRankHistoryData>();
            for (int i = 0; i < saveData.StageHistories.Count; i++)
            {
                StageRankHistoryData stageHistory = saveData.StageHistories[i];
                if (stageHistory == null)
                {
                    continue;
                }

                stageHistory.StageId = NormalizeStageId(stageHistory.StageId);
                EnsureRecentRecords(stageHistory);
                TrimRecentRecords(stageHistory.RecentRecords, k_maxRecentRecordCapacity);
                SynchronizeLegacyRecentRecord(stageHistory);
                EnsureBestMetrics(stageHistory);
            }
        }

        private void EnsureRecentRecords(StageRankHistoryData stageHistory)
        {
            if (stageHistory.RecentRecords == null)
            {
                stageHistory.RecentRecords = new List<RankSavedRecordData>();
            }

            if (stageHistory.RecentRecords.Count == 0 && stageHistory.RecentRecord != null)
            {
                stageHistory.RecentRecords.Add(new RankSavedRecordData(stageHistory.RecentRecord));
            }
        }

        private void EnsureBestMetrics(StageRankHistoryData stageHistory)
        {
            if (stageHistory.BestMetrics == null)
            {
                stageHistory.BestMetrics = new BestMetricSummaryData();
            }

            if (stageHistory.BestRecord != null)
            {
                UpdateBestMetrics(stageHistory.BestMetrics, stageHistory.BestRecord);
            }

            if (stageHistory.RecentRecords == null)
            {
                return;
            }

            for (int i = 0; i < stageHistory.RecentRecords.Count; i++)
            {
                RankSavedRecordData recentRecord = stageHistory.RecentRecords[i];
                if (recentRecord == null)
                {
                    continue;
                }

                UpdateBestMetrics(stageHistory.BestMetrics, recentRecord);
            }
        }

        private void SynchronizeLegacyRecentRecord(StageRankHistoryData stageHistory)
        {
            if (stageHistory.RecentRecords != null && stageHistory.RecentRecords.Count > 0)
            {
                stageHistory.RecentRecord = new RankSavedRecordData(stageHistory.RecentRecords[0]);
                return;
            }

            stageHistory.RecentRecord = null;
        }

        private void TrimRecentRecords(List<RankSavedRecordData> recentRecords, int maxCount)
        {
            if (recentRecords == null)
            {
                return;
            }

            int clampedMaxCount = Mathf.Max(0, maxCount);
            if (clampedMaxCount == 0)
            {
                recentRecords.Clear();
                return;
            }

            while (recentRecords.Count > clampedMaxCount)
            {
                recentRecords.RemoveAt(recentRecords.Count - 1);
            }
        }

        private void UpdateBestMetrics(BestMetricSummaryData bestMetrics, RankSavedRecordData record)
        {
            if (bestMetrics == null || record == null)
            {
                return;
            }

            if (record.TotalScore > bestMetrics.BestTotalScore)
            {
                bestMetrics.BestTotalScore = record.TotalScore;
                bestMetrics.BestTotalGrade = record.Grade;
            }

            bestMetrics.BestHeadshotKills = Mathf.Max(bestMetrics.BestHeadshotKills, record.HeadshotKills);
            bestMetrics.BestSkillKills = Mathf.Max(bestMetrics.BestSkillKills, record.SkillKills);
            bestMetrics.BestMaxCombo = Mathf.Max(bestMetrics.BestMaxCombo, record.MaxCombo);
            bestMetrics.BestAerialKills = Mathf.Max(bestMetrics.BestAerialKills, record.AerialKills);

            if (record.ClearTime > 0f && (bestMetrics.BestClearTime <= 0f || record.ClearTime < bestMetrics.BestClearTime))
            {
                bestMetrics.BestClearTime = record.ClearTime;
            }
        }

        private bool HasAnyBestMetric(BestMetricSummaryData bestMetrics)
        {
            if (bestMetrics == null)
            {
                return false;
            }

            return bestMetrics.BestTotalScore > 0
                || !string.IsNullOrWhiteSpace(bestMetrics.BestTotalGrade)
                || bestMetrics.BestHeadshotKills > 0
                || bestMetrics.BestSkillKills > 0
                || bestMetrics.BestMaxCombo > 0
                || bestMetrics.BestAerialKills > 0
                || bestMetrics.BestClearTime > 0f;
        }

        private string NormalizeStageId(string stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId))
            {
                return k_unknownStageId;
            }

            return stageId.Trim();
        }

        private static string CreateSlotFileName(int slotIndex)
        {
            return string.Format("rank-history-slot-{0:00}.json", slotIndex);
        }

        private static void ValidateSlotIndex(int slotIndex)
        {
            if (slotIndex < k_firstSlotIndex || slotIndex > SaveSlotSaveService.SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex), slotIndex, "Slot index must be between 1 and 3.");
            }
        }
    }
}
