using System;
using UnityEngine;

namespace KuroAka
{
    public class StageTransitionManager : MonoBehaviour
    {
        [Header("Stage Data")]
        [SerializeField] private StageDatabase m_stageDatabase;
        [SerializeField] private string m_initialCurrentStageId;

        private string m_currentStageId;

        public string CurrentStageId
        {
            get { return m_currentStageId; }
        }

        public event Action<string> OnStageMoveStarted;
        public event Action<string> OnStageMoveFailed;
        public event Action<string> OnStageMoved;

        private void Awake()
        {
            m_currentStageId = NormalizeStageId(m_initialCurrentStageId);
            TryRestoreSavedCurrentStage();
        }

        public void Initialize(StageDatabase stageDatabase)
        {
            if (stageDatabase != null)
            {
                m_stageDatabase = stageDatabase;
            }

            TryRestoreSavedCurrentStage();
        }

        public bool CanMoveTo(string targetStageId)
        {
            TryRestoreSavedCurrentStage();

            string normalizedTargetStageId = NormalizeStageId(targetStageId);
            if (string.IsNullOrWhiteSpace(normalizedTargetStageId))
            {
                return false;
            }

            if (!TryGetStageDefinition(normalizedTargetStageId, out StageDefinition targetStageDefinition))
            {
                return false;
            }

            return IsStageUnlocked(targetStageDefinition);
        }

        public bool RequestMove(string targetStageId)
        {
            string normalizedTargetStageId = NormalizeStageId(targetStageId);
            if (!CanMoveTo(normalizedTargetStageId))
            {
                FailMove(normalizedTargetStageId);
                return false;
            }

            if (!TryGetStageDefinition(normalizedTargetStageId, out StageDefinition targetStageDefinition))
            {
                FailMove(normalizedTargetStageId);
                return false;
            }

            if (App.StageFlowService == null)
            {
                KuLogger.LogError("StageTransitionManager: StageFlowService is missing.");
                FailMove(normalizedTargetStageId);
                return false;
            }

            OnStageMoveStarted?.Invoke(normalizedTargetStageId);

            if (!App.StageFlowService.StartStage(targetStageDefinition))
            {
                FailMove(normalizedTargetStageId);
                return false;
            }

            m_currentStageId = normalizedTargetStageId;
            PersistStageState();
            OnStageMoved?.Invoke(normalizedTargetStageId);
            return true;
        }

        public void SetCurrentStage(string stageId)
        {
            m_currentStageId = NormalizeStageId(stageId);
            PersistStageState();
        }

        private bool TryGetStageDefinition(string stageId, out StageDefinition stageDefinition)
        {
            stageDefinition = null;
            if (m_stageDatabase == null)
            {
                return false;
            }

            return m_stageDatabase.TryGetStageDefinition(stageId, out stageDefinition);
        }

        private bool IsStageUnlocked(StageDefinition stageDefinition)
        {
            if (stageDefinition == null)
            {
                return false;
            }

            if (stageDefinition.IsUnlockedByDefault)
            {
                return true;
            }

            SaveDataManager saveDataManager = App.SaveDataManager;
            if (saveDataManager == null)
            {
                return false;
            }

            return saveDataManager.CurrentData.StageProgress.IsStageUnlocked(stageDefinition.GetResolvedStageId());
        }

        private void TryRestoreSavedCurrentStage()
        {
            if (!string.IsNullOrWhiteSpace(m_currentStageId) || App.SaveDataManager == null)
            {
                return;
            }

            m_currentStageId = App.SaveDataManager.CurrentData.StageProgress.CurrentStageId;
        }

        private void PersistStageState()
        {
            SaveDataManager saveDataManager = App.SaveDataManager;
            if (saveDataManager == null)
            {
                return;
            }

            StageProgressSaveData stageProgress = saveDataManager.CurrentData.StageProgress;
            stageProgress.CurrentStageId = m_currentStageId;
            stageProgress.UnlockStage(m_currentStageId);
            saveDataManager.Save();
        }

        private void FailMove(string targetStageId)
        {
            OnStageMoveFailed?.Invoke(targetStageId);
        }

        private string NormalizeStageId(string stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId))
            {
                return string.Empty;
            }

            return stageId.Trim();
        }
    }
}
