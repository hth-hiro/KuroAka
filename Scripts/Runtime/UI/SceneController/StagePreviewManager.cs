using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public enum StagePreviewBackResult
    {
        None,
        ReturnedToSelect,
        ClosedStageSelect,
    }

    public class StagePreviewManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject m_stageSelectRoot;
        [SerializeField] private GameObject m_stagePreviewRoot;
        [SerializeField] private Button[] m_stageButtons;
        [SerializeField] private Button m_closeButton;
        [SerializeField] private Button m_startButton;
        [SerializeField] private TextMeshProUGUI m_stageTitleText;
        [SerializeField] private TextMeshProUGUI m_stageDescriptionText;
        [SerializeField] private Image m_stagePreviewImage;
        [SerializeField] private LobbyRankSummaryView m_rankSummaryView;
        [SerializeField] private LobbyBestMetricSummaryView m_bestMetricSummaryView;

        [Header("Navigation Buttons")]
        [SerializeField] private Button m_prevButton;
        [SerializeField] private Button m_nextButton;

        [Header("Stage Data")]
        [SerializeField] private StageDatabase m_stageDatabase;
        [SerializeField] private StageDefinition[] m_stageDefinitions;

        private int m_selectedStageIndex;

        public int SelectedStageIndex
        {
            get { return m_selectedStageIndex; }
        }

        public GameObject StagePreviewRoot
        {
            get { return m_stagePreviewRoot; }
        }

        public event Action OnBackRequested;
        public event Action<string> OnSelectedStageChanged;
        public event Action<StageDefinition> OnStageStartRequested;

        private void OnEnable()
        {
            GameStateManager.StateChanged += HandleStateChanged;
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= HandleStateChanged;
        }

        private void Start()
        {
            CacheRankSummaryView();
            InitializeStageTransitionManager();
            BindButtons();
            ClosePreview();

            if (App.GameStateManager.IsState(GameState.StageSelect))
            {
                OpenPreview();
            }
        }

        public void OpenPreview()
        {
            ResetSelectedStage();
            ShowStageSelectOnly();
            RefreshCurrentStageView();
        }

        public void ClosePreview()
        {
            HideAllStagePreviewUi();
            ResetSelectedStage();
            RefreshCurrentStageView();
        }

        public void OnStageButtonClicked(int stageIndex)
        {
            if (!IsValidStageIndex(stageIndex))
            {
                KuLogger.LogWarning(string.Format("StagePreviewManager: Stage index {0} is not configured.", stageIndex));
                return;
            }

            m_selectedStageIndex = stageIndex;
            ShowStagePreviewOnly();
            RefreshCurrentStageView();
        }

        public void OnClickStartStage()
        {
            StageDefinition stageDefinition = GetSelectedStageDefinition();
            if (stageDefinition == null)
            {
                KuLogger.LogError("StagePreviewManager: No valid StageDefinition is configured.");
                return;
            }

            StageTransitionManager stageTransitionManager = App.StageTransitionManager;
            if (stageTransitionManager != null && m_stageDatabase != null)
            {
                stageTransitionManager.Initialize(m_stageDatabase);
                if (!stageTransitionManager.RequestMove(GetStageId(stageDefinition)))
                {
                    KuLogger.LogWarning(string.Format("StagePreviewManager: Start request for stage '{0}' was rejected.", GetStageId(stageDefinition)));
                }

                return;
            }

            OnStageStartRequested?.Invoke(stageDefinition);
        }

        public StagePreviewBackResult HandleBackNavigation()
        {
            if (m_stagePreviewRoot != null && m_stagePreviewRoot.activeSelf)
            {
                ShowStageSelectOnly();
                return StagePreviewBackResult.ReturnedToSelect;
            }

            if (m_stageSelectRoot != null && m_stageSelectRoot.activeSelf)
            {
                HideAllStagePreviewUi();
                return StagePreviewBackResult.ClosedStageSelect;
            }

            return StagePreviewBackResult.None;
        }

        public void OnClickPrevStage()
        {
            if (!HasAnyConfiguredStage())
            {
                KuLogger.LogWarning("StagePreviewManager: No stages are configured.");
                return;
            }

            if (TrySelectPreviousConfiguredStage())
            {
                RefreshCurrentStageView();
            }
        }

        public void OnClickNextStage()
        {
            if (!HasAnyConfiguredStage())
            {
                KuLogger.LogWarning("StagePreviewManager: No stages are configured.");
                return;
            }

            if (TrySelectNextConfiguredStage())
            {
                RefreshCurrentStageView();
            }
        }

        public string GetSelectedStageId()
        {
            StageDefinition stageDefinition = GetSelectedStageDefinition();
            if (stageDefinition == null)
            {
                return string.Empty;
            }

            return GetStageId(stageDefinition);
        }

        public StageDefinition GetSelectedStageDefinition()
        {
            return GetStageDefinition(m_selectedStageIndex);
        }

        private void BindButtons()
        {
            if (m_stageButtons != null)
            {
                for (int i = 0; i < m_stageButtons.Length; i++)
                {
                    if (m_stageButtons[i] == null)
                    {
                        continue;
                    }

                    int stageIndex = i;
                    m_stageButtons[i].onClick.RemoveAllListeners();
                    m_stageButtons[i].onClick.AddListener(() => OnStageButtonClicked(stageIndex));
                }
            }

            if (m_closeButton != null)
            {
                m_closeButton.onClick.RemoveAllListeners();
                m_closeButton.onClick.AddListener(NotifyBackRequested);
            }

            if (m_startButton != null)
            {
                m_startButton.onClick.RemoveAllListeners();
                m_startButton.onClick.AddListener(OnClickStartStage);
            }

            if (m_prevButton != null)
            {
                m_prevButton.onClick.RemoveAllListeners();
                m_prevButton.onClick.AddListener(OnClickPrevStage);
            }

            if (m_nextButton != null)
            {
                m_nextButton.onClick.RemoveAllListeners();
                m_nextButton.onClick.AddListener(OnClickNextStage);
            }
        }

        private void HandleStateChanged(GameState prev, GameState next)
        {
            if (next == GameState.StageSelect)
            {
                OpenPreview();
                return;
            }

            if (next == GameState.Interaction || next == GameState.Lobby)
            {
                ClosePreview();
            }
        }

        private void NotifyBackRequested()
        {
            OnBackRequested?.Invoke();
        }

        private void NotifySelectedStageChanged()
        {
            string selectedStageId = GetSelectedStageId();
            RefreshRankSummaryView(selectedStageId);
            OnSelectedStageChanged?.Invoke(selectedStageId);
        }

        private void ResetSelectedStage()
        {
            NormalizeSelectedStageIndex();
        }

        private void RefreshCurrentStageView()
        {
            NormalizeSelectedStageIndex();

            StageDefinition stageDefinition = GetSelectedStageDefinition();
            bool isConfigured = stageDefinition != null;

            if (m_stageTitleText != null)
            {
                m_stageTitleText.text = isConfigured ? stageDefinition.Title : string.Empty;
            }

            if (m_stageDescriptionText != null)
            {
                m_stageDescriptionText.text = isConfigured ? stageDefinition.Description : string.Empty;
            }

            if (m_stagePreviewImage != null)
            {
                Sprite previewSprite = isConfigured ? stageDefinition.PreviewSprite : null;
                m_stagePreviewImage.sprite = previewSprite;
                m_stagePreviewImage.enabled = previewSprite != null;
            }

            if (m_startButton != null)
            {
                m_startButton.interactable = isConfigured && CanStartStage(stageDefinition);
            }

            NotifySelectedStageChanged();
        }

        private void ShowStageSelectOnly()
        {
            if (m_stageSelectRoot != null)
            {
                m_stageSelectRoot.SetActive(true);
            }

            if (m_stagePreviewRoot != null)
            {
                m_stagePreviewRoot.SetActive(false);
            }
        }

        private void ShowStagePreviewOnly()
        {
            if (m_stageSelectRoot != null)
            {
                m_stageSelectRoot.SetActive(false);
            }

            if (m_stagePreviewRoot != null)
            {
                m_stagePreviewRoot.SetActive(true);
            }
        }

        private void HideAllStagePreviewUi()
        {
            if (m_stageSelectRoot != null)
            {
                m_stageSelectRoot.SetActive(false);
            }

            if (m_stagePreviewRoot != null)
            {
                m_stagePreviewRoot.SetActive(false);
            }
        }

        private void NormalizeSelectedStageIndex()
        {
            if (IsValidStageIndex(m_selectedStageIndex))
            {
                return;
            }

            int firstConfiguredStageIndex = FindFirstConfiguredStageIndex();
            if (firstConfiguredStageIndex >= 0)
            {
                m_selectedStageIndex = firstConfiguredStageIndex;
                return;
            }

            m_selectedStageIndex = 0;
        }

        private bool TrySelectPreviousConfiguredStage()
        {
            int stageCount = GetButtonNavigationCount();
            if (stageCount <= 0)
            {
                return false;
            }

            NormalizeSelectedStageIndex();

            for (int step = 1; step <= stageCount; step++)
            {
                int candidateIndex = m_selectedStageIndex - step;
                if (candidateIndex < 0)
                {
                    candidateIndex += stageCount;
                }

                if (!IsValidStageIndex(candidateIndex))
                {
                    continue;
                }

                m_selectedStageIndex = candidateIndex;
                return true;
            }

            return false;
        }

        private bool TrySelectNextConfiguredStage()
        {
            int stageCount = GetButtonNavigationCount();
            if (stageCount <= 0)
            {
                return false;
            }

            NormalizeSelectedStageIndex();

            for (int step = 1; step <= stageCount; step++)
            {
                int candidateIndex = (m_selectedStageIndex + step) % stageCount;
                if (!IsValidStageIndex(candidateIndex))
                {
                    continue;
                }

                m_selectedStageIndex = candidateIndex;
                return true;
            }

            return false;
        }

        private bool HasAnyConfiguredStage()
        {
            return FindFirstConfiguredStageIndex() >= 0;
        }

        private int FindFirstConfiguredStageIndex()
        {
            int stageCount = GetButtonNavigationCount();
            for (int i = 0; i < stageCount; i++)
            {
                if (IsValidStageIndex(i))
                {
                    return i;
                }
            }

            return -1;
        }

        private int GetButtonNavigationCount()
        {
            if (m_stageButtons != null && m_stageButtons.Length > 0)
            {
                return m_stageButtons.Length;
            }

            return GetStageCount();
        }

        private bool IsValidStageIndex(int stageIndex)
        {
            return GetStageDefinition(stageIndex) != null;
        }

        private int GetStageCount()
        {
            if (m_stageDatabase != null && m_stageDatabase.StageDefinitions != null)
            {
                return m_stageDatabase.StageCount;
            }

            if (m_stageDefinitions == null)
            {
                return 0;
            }

            return m_stageDefinitions.Length;
        }

        private StageDefinition GetStageDefinition(int stageIndex)
        {
            StageDefinition stageDefinition = null;
            if (m_stageDatabase != null)
            {
                stageDefinition = m_stageDatabase.GetStageDefinition(stageIndex);
            }
            else if (m_stageDefinitions != null && stageIndex >= 0 && stageIndex < m_stageDefinitions.Length)
            {
                stageDefinition = m_stageDefinitions[stageIndex];
            }

            if (stageDefinition == null)
            {
                return null;
            }

            if (!stageDefinition.HasValidSceneSequence())
            {
                return null;
            }

            return stageDefinition;
        }

        private string GetStageId(StageDefinition stageDefinition)
        {
            if (stageDefinition == null)
            {
                return string.Empty;
            }

            return stageDefinition.GetResolvedStageId();
        }

        private void InitializeStageTransitionManager()
        {
            if (m_stageDatabase == null || App.StageTransitionManager == null)
            {
                return;
            }

            App.StageTransitionManager.Initialize(m_stageDatabase);
        }

        private bool CanStartStage(StageDefinition stageDefinition)
        {
            if (stageDefinition == null)
            {
                return false;
            }

            StageTransitionManager stageTransitionManager = App.StageTransitionManager;
            if (stageTransitionManager == null || m_stageDatabase == null)
            {
                return true;
            }

            return stageTransitionManager.CanMoveTo(GetStageId(stageDefinition));
        }

        private void CacheRankSummaryView()
        {
            if (m_rankSummaryView != null)
            {
                return;
            }

            m_rankSummaryView = UnityEngine.Object.FindFirstObjectByType<LobbyRankSummaryView>(FindObjectsInactive.Include);
        }

        private void RefreshRankSummaryView(string stageId)
        {
            if (m_rankSummaryView != null)
            {
                m_rankSummaryView.SetStageId(stageId);
            }

            if (m_bestMetricSummaryView != null)
            {
                m_bestMetricSummaryView.SetStageId(stageId);
            }
        }
    }
}
