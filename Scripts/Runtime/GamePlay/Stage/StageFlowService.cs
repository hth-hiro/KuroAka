using UnityEngine;
using UnityEngine.SceneManagement;

namespace KuroAka
{
    public sealed class StageFlowService
    {
        private StageFlowContext m_currentContext;

        public bool HasActiveFlow
        {
            get { return m_currentContext != null && m_currentContext.HasScenes; }
        }

        public StageFlowContext CurrentContext
        {
            get { return m_currentContext; }
        }

        public bool StartStage(StageDefinition stageDefinition)
        {
            if (stageDefinition == null)
            {
                m_currentContext = null;
                return false;
            }

            string firstSceneName = stageDefinition.GetFirstSceneName();
            if (string.IsNullOrWhiteSpace(firstSceneName))
            {
                KuLogger.LogError("StageFlowService: StageDefinition is missing a valid first scene.");
                m_currentContext = null;
                return false;
            }

            StageFlowContext context = CreateContext(stageDefinition);
            if (!context.HasScenes)
            {
                m_currentContext = null;
                return false;
            }

            if (App.SceneLoader == null)
            {
                KuLogger.LogError("StageFlowService: SceneLoader is missing.");
                m_currentContext = null;
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(firstSceneName))
            {
                KuLogger.LogError(string.Format("StageFlowService: Scene '{0}' is not available in Build Settings.", firstSceneName));
                m_currentContext = null;
                return false;
            }

            m_currentContext = context;
            App.SceneLoader.Load(firstSceneName, context.LoadingSceneName);
            return true;
        }

        public void ClearCurrentFlow()
        {
            m_currentContext = null;
        }

        public bool TrySynchronizeActiveScene()
        {
            if (!HasActiveFlow)
            {
                return false;
            }

            string activeSceneName = SceneManager.GetActiveScene().name;
            return m_currentContext.TrySetCurrentScene(activeSceneName);
        }

        public bool HasNextSceneForActiveScene()
        {
            if (!TrySynchronizeActiveScene())
            {
                return false;
            }

            return m_currentContext.HasNextScene;
        }

        public bool CanLoadNextSceneForActiveScene()
        {
            if (!TrySynchronizeActiveScene())
            {
                return false;
            }

            if (!m_currentContext.HasNextScene)
            {
                return false;
            }

            if (App.SceneLoader == null)
            {
                KuLogger.LogError("StageFlowService: SceneLoader is missing.");
                return false;
            }

            string nextSceneName = m_currentContext.NextSceneName;
            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                return true;
            }

            KuLogger.LogError(string.Format("StageFlowService: Scene '{0}' is not available in Build Settings.", nextSceneName));
            return false;
        }

        public bool TryGetActiveStageId(out string stageId)
        {
            if (!TrySynchronizeActiveScene())
            {
                stageId = string.Empty;
                return false;
            }

            stageId = m_currentContext.StageId;
            return !string.IsNullOrWhiteSpace(stageId);
        }

        public RankRecord GetAccumulatedRecord()
        {
            if (!HasActiveFlow)
            {
                return null;
            }

            return m_currentContext.AccumulatedRecord;
        }

        public void UpdateAccumulatedRecord(RankRecord record)
        {
            if (!HasActiveFlow)
            {
                return;
            }

            m_currentContext.SetAccumulatedRecord(record);
        }

        public bool TryLoadNextScene()
        {
            if (!CanLoadNextSceneForActiveScene())
            {
                return false;
            }

            string nextSceneName = m_currentContext.NextSceneName;
            if (!m_currentContext.TryAdvanceToNextScene())
            {
                return false;
            }

            App.GameStateManager?.SetInputLock(true);

            if (App.GameStateManager != null && App.GameStateManager.CurrentState == GameState.Gameplay)
            {
                App.GameStateManager.TrySetState(GameState.Clear, this);
            }

            App.SceneLoader.Load(nextSceneName, m_currentContext.LoadingSceneName);
            return true;
        }

        private StageFlowContext CreateContext(StageDefinition stageDefinition)
        {
            return new StageFlowContext(
                GetStageId(stageDefinition),
                GetLoadingSceneName(stageDefinition),
                stageDefinition.SceneSequence);
        }

        private string GetStageId(StageDefinition stageDefinition)
        {
            if (!string.IsNullOrWhiteSpace(stageDefinition.StageId))
            {
                return stageDefinition.StageId.Trim();
            }

            return stageDefinition.GetFirstSceneName();
        }

        private string GetLoadingSceneName(StageDefinition stageDefinition)
        {
            if (!string.IsNullOrWhiteSpace(stageDefinition.LoadingSceneName))
            {
                return stageDefinition.LoadingSceneName.Trim();
            }

            return string.Empty;
        }
    }
}