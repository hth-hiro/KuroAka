using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace KuroAka
{
    public class LobbySceneController : MonoBehaviour
    {
        [SerializeField] private LobbyMenuView m_menuView;
        [SerializeField] private ConfirmPopup m_confirmPopup;
        [SerializeField] private LobbyHoverLabelView m_hoverLabelView;
        [SerializeField] private LobbyHoverLabelView m_hoverLabelPrefab;
        [SerializeField] private StagePreviewManager m_stagePreviewManager;

        [Header("Scene Settings")]
        [FormerlySerializedAs("m_gameSceneName")]
        [SerializeField] private string m_trainingSceneName = "TestInGamePlay";
        [SerializeField] private string m_loadingSceneName = "TempLoadingScene";
        [SerializeField] private bool m_useLoading = true;
        [SerializeField] private StageDatabase m_stageDatabase;
        [SerializeField] private string m_stageId = "Stage_1";

        private LobbyPanelState m_currentPanelState = LobbyPanelState.Main;
        private GameObject m_currentPanelRoot;
        private bool m_isButtonsBound;
        private bool m_isStagePreviewEventsBound;
        private PauseMenuManager m_pauseMenuManager;
        private PointerEventData m_hoverRestorePointerEventData;
        private readonly List<RaycastResult> m_hoverRestoreRaycastResults = new List<RaycastResult>(8);

        private void Awake()
        {
            CacheMenuView();
            CacheConfirmPopup();
            CacheOrCreateHoverLabelView();
            CacheStagePreviewManager();
            CachePauseMenuManager();
            LogMissingSceneReferences();
            ConfigureHoverTargets();
        }

        private void OnEnable()
        {
            GameStateManager.StateChanged -= OnGameStateChanged;
            GameStateManager.StateChanged += OnGameStateChanged;
            BindStagePreviewEvents();
            BindButtons();
        }

        private void Start()
        {
            InitializeViewState();
            App.GameStateManager?.TrySetState(GameState.Lobby, this);
        }

        private void Update()
        {
            if (m_pauseMenuManager != null && m_pauseMenuManager.isActiveAndEnabled)
            {
                return;
            }

            Keyboard currentKeyboard = Keyboard.current;
            if (currentKeyboard == null)
            {
                return;
            }

            if (!currentKeyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            HandleBackAction();
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnGameStateChanged;
            UnbindStagePreviewEvents();
            UnbindButtons();
            HideHoverLabel();
        }

        public void OnClickTrade()
        {
            if (!CanHandleLobbyInput())
            {
                return;
            }

            OpenPanel(LobbyPanelState.Trade);
        }

        public void OnClickWeaponUpgrade()
        {
            if (!CanHandleLobbyInput())
            {
                return;
            }

            OpenPanel(LobbyPanelState.WeaponUpgrade);
        }

        public void OnClickTraining()
        {
            if (!CanHandleLobbyInput())
            {
                return;
            }

            MoveToTrainingScene();
        }

        public void OnClickDialogue()
        {
            if (!CanHandleLobbyInput())
            {
                return;
            }

            OpenPanel(LobbyPanelState.Dialogue);
        }

        public void OnClickStageSelect()
        {
            if (!CanHandleLobbyInput())
            {
                return;
            }

            OpenPanel(LobbyPanelState.StageSelect);
        }

        public void OnClickEnemyProfile()
        {
            if (!CanHandleLobbyInput())
            {
                return;
            }

            OpenPanel(LobbyPanelState.EnemyProfile);
        }

        public void OnClickCloseCurrentPanel()
        {
            if (!CanHandleLobbyInput())
            {
                return;
            }

            if (m_currentPanelState == LobbyPanelState.Main)
            {
                return;
            }

            CloseCurrentPanel();
        }

        public bool HandleBackAction()
        {
            if (!CanHandleLobbyInput())
            {
                return false;
            }

            if (m_confirmPopup != null && m_confirmPopup.IsOpen())
            {
                m_confirmPopup.Hide();
                HideHoverLabel();
                return true;
            }

            if (HandlePanelSubPopupBackAction())
            {
                HideHoverLabel();
                return true;
            }

            if (HandleStageSelectBackAction())
            {
                HideHoverLabel();
                return true;
            }

            if (m_currentPanelState != LobbyPanelState.Main)
            {
                CloseCurrentPanel();
                return true;
            }

            return false;
        }

        public bool HasOpenPanel()
        {
            return m_currentPanelState != LobbyPanelState.Main;
        }

        public void HideHoverLabel()
        {
            if (m_hoverLabelView == null)
            {
                return;
            }

            m_hoverLabelView.Hide();
        }

        private bool CanHandleLobbyInput()
        {
            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null)
            {
                return false;
            }

            if (gameStateManager.IsInputLocked)
            {
                return false;
            }

            return gameStateManager.IsState(GameState.Lobby);
        }

        private void CacheMenuView()
        {
            if (m_menuView != null)
            {
                return;
            }

            m_menuView = Object.FindFirstObjectByType<LobbyMenuView>(FindObjectsInactive.Include);
        }

        private void CacheConfirmPopup()
        {
            if (m_confirmPopup != null)
            {
                return;
            }

            m_confirmPopup = Object.FindFirstObjectByType<ConfirmPopup>(FindObjectsInactive.Include);
        }

        private void CacheOrCreateHoverLabelView()
        {
            if (m_hoverLabelView != null)
            {
                return;
            }

            CacheMenuView();
            if (m_menuView == null)
            {
                KuLogger.LogError("LobbySceneController: LobbyMenuView is missing, so hover label cannot be instantiated.");
                return;
            }

            if (m_hoverLabelPrefab == null)
            {
                KuLogger.LogError("LobbySceneController: Hover label prefab is missing.");
                return;
            }

            Canvas canvas = m_menuView.GetComponentInParent<Canvas>(true);
            if (canvas == null)
            {
                KuLogger.LogError("LobbySceneController: Local canvas for LobbyMenuView is missing.");
                return;
            }

            m_hoverLabelView = Instantiate(m_hoverLabelPrefab, canvas.transform, false);
            m_hoverLabelView.Hide();
        }

        private void CacheStagePreviewManager()
        {
            if (m_stagePreviewManager != null)
            {
                return;
            }

            m_stagePreviewManager = Object.FindFirstObjectByType<StagePreviewManager>(FindObjectsInactive.Include);
        }

        private void CachePauseMenuManager()
        {
            if (m_pauseMenuManager != null)
            {
                return;
            }

            m_pauseMenuManager = Object.FindFirstObjectByType<PauseMenuManager>(FindObjectsInactive.Include);
        }

        private void LogMissingSceneReferences()
        {
            if (m_menuView == null)
            {
                KuLogger.LogError("LobbySceneController: LobbyMenuView is missing.");
                return;
            }

            m_menuView.LogMissingReferences();

            if (m_hoverLabelView == null)
            {
                KuLogger.LogWarning("LobbySceneController: LobbyHoverLabelView is missing.");
            }

            if (m_stagePreviewManager == null)
            {
                KuLogger.LogWarning("LobbySceneController: StagePreviewManager is missing.");
            }
        }

        private void ConfigureHoverTargets()
        {
            if (m_menuView == null || m_hoverLabelView == null)
            {
                return;
            }

            ConfigureHoverTarget(m_menuView.TradeButton);
            ConfigureHoverTarget(m_menuView.WeaponUpgradeButton);
            ConfigureHoverTarget(m_menuView.TrainingButton);
            ConfigureHoverTarget(m_menuView.DialogueButton);
            ConfigureHoverTarget(m_menuView.StageSelectButton);
            ConfigureHoverTarget(m_menuView.EnemyProfileButton);
        }

        private void ConfigureHoverTarget(Button targetButton)
        {
            if (targetButton == null)
            {
                return;
            }

            LobbyHoverTarget hoverTarget = targetButton.GetComponent<LobbyHoverTarget>();
            if (hoverTarget == null)
            {
                KuLogger.LogWarning(string.Format("LobbySceneController: LobbyHoverTarget is missing on '{0}'.", targetButton.name));
                return;
            }

            hoverTarget.SetupHoverLabelView(m_hoverLabelView);
        }

        private void OnGameStateChanged(GameState previousState, GameState newState)
        {
            if (newState != GameState.Lobby)
            {
                HideHoverLabel();
                return;
            }

            if (previousState != GameState.MenuOverlay)
            {
                return;
            }

            TryRestoreHoverUnderPointer();
        }

        private void TryRestoreHoverUnderPointer()
        {
            if (!CanHandleLobbyInput())
            {
                return;
            }

            EventSystem eventSystem = EventSystem.current;
            Mouse currentMouse = Mouse.current;
            if (eventSystem == null || currentMouse == null)
            {
                return;
            }

            if (m_hoverRestorePointerEventData == null)
            {
                m_hoverRestorePointerEventData = new PointerEventData(eventSystem);
            }
            else
            {
                m_hoverRestorePointerEventData.Reset();
            }

            m_hoverRestorePointerEventData.position = currentMouse.position.ReadValue();
            m_hoverRestoreRaycastResults.Clear();
            eventSystem.RaycastAll(m_hoverRestorePointerEventData, m_hoverRestoreRaycastResults);

            int raycastCount = m_hoverRestoreRaycastResults.Count;
            for (int i = 0; i < raycastCount; i++)
            {
                GameObject targetObject = m_hoverRestoreRaycastResults[i].gameObject;
                if (targetObject == null)
                {
                    continue;
                }

                LobbyHoverTarget hoverTarget = targetObject.GetComponentInParent<LobbyHoverTarget>();
                if (hoverTarget == null)
                {
                    continue;
                }

                hoverTarget.RestoreHover();
                return;
            }
        }

        private void BindButtons()
        {
            CacheMenuView();
            if (m_menuView == null)
            {
                KuLogger.LogError("LobbySceneController: LobbyMenuView is missing.");
                return;
            }

            if (!m_menuView.HasRequiredReferences())
            {
                m_menuView.LogMissingReferences();
                return;
            }

            if (m_isButtonsBound)
            {
                return;
            }

            m_menuView.TradeButton.onClick.AddListener(OnClickTrade);
            m_menuView.WeaponUpgradeButton.onClick.AddListener(OnClickWeaponUpgrade);
            m_menuView.TrainingButton.onClick.AddListener(OnClickTraining);
            m_menuView.DialogueButton.onClick.AddListener(OnClickDialogue);
            m_menuView.StageSelectButton.onClick.AddListener(OnClickStageSelect);
            m_menuView.EnemyProfileButton.onClick.AddListener(OnClickEnemyProfile);
            BindCloseButton(m_menuView.SharedCloseButton);
            m_isButtonsBound = true;
        }

        private void BindStagePreviewEvents()
        {
            CacheStagePreviewManager();
            if (m_stagePreviewManager == null || m_isStagePreviewEventsBound)
            {
                return;
            }

            m_stagePreviewManager.OnBackRequested += HandleStagePreviewBackRequested;
            m_stagePreviewManager.OnStageStartRequested += HandleStageStartRequested;
            m_isStagePreviewEventsBound = true;
        }

        private void UnbindButtons()
        {
            if (m_menuView == null || !m_isButtonsBound)
            {
                return;
            }

            m_menuView.TradeButton.onClick.RemoveListener(OnClickTrade);
            m_menuView.WeaponUpgradeButton.onClick.RemoveListener(OnClickWeaponUpgrade);
            m_menuView.TrainingButton.onClick.RemoveListener(OnClickTraining);
            m_menuView.DialogueButton.onClick.RemoveListener(OnClickDialogue);
            m_menuView.StageSelectButton.onClick.RemoveListener(OnClickStageSelect);
            m_menuView.EnemyProfileButton.onClick.RemoveListener(OnClickEnemyProfile);
            UnbindCloseButton(m_menuView.SharedCloseButton);
            m_isButtonsBound = false;
        }

        private void UnbindStagePreviewEvents()
        {
            if (m_stagePreviewManager == null || !m_isStagePreviewEventsBound)
            {
                return;
            }

            m_stagePreviewManager.OnBackRequested -= HandleStagePreviewBackRequested;
            m_stagePreviewManager.OnStageStartRequested -= HandleStageStartRequested;
            m_isStagePreviewEventsBound = false;
        }

        private void InitializeViewState()
        {
            CacheMenuView();
            if (m_menuView == null)
            {
                KuLogger.LogError("LobbySceneController: LobbyMenuView is missing.");
                return;
            }

            if (!m_menuView.HasRequiredReferences())
            {
                m_menuView.LogMissingReferences();
                return;
            }

            HideAllPanels();
            SetLobbyContentVisible(true);
            SetSharedCloseButtonVisible(false);
            CloseStagePreview();
            HideHoverLabel();
            m_currentPanelRoot = null;
            m_currentPanelState = LobbyPanelState.Main;

            if (m_confirmPopup != null)
            {
                m_confirmPopup.Hide();
            }
        }

        private void OpenPanel(LobbyPanelState panelState)
        {
            if (m_menuView == null)
            {
                KuLogger.LogError("LobbySceneController: LobbyMenuView is missing.");
                return;
            }

            HideHoverLabel();

            GameObject panelRoot = ResolvePanelRoot(panelState);
            if (panelRoot == null)
            {
                KuLogger.LogWarning(string.Format("LobbySceneController: Panel root for {0} is missing.", panelState));
                return;
            }

            HideAllPanels();
            panelRoot.SetActive(true);
            m_currentPanelRoot = panelRoot;
            m_currentPanelState = panelState;
            SetLobbyContentVisible(false);
            SetSharedCloseButtonVisible(true);

            if (panelState == LobbyPanelState.StageSelect && m_stagePreviewManager != null)
            {
                m_stagePreviewManager.OpenPreview();
            }
        }

        private void CloseCurrentPanel()
        {
            HideHoverLabel();

            if (m_currentPanelRoot != null)
            {
                m_currentPanelRoot.SetActive(false);
            }

            CloseStagePreview();
            m_currentPanelRoot = null;
            m_currentPanelState = LobbyPanelState.Main;
            SetLobbyContentVisible(true);
            SetSharedCloseButtonVisible(false);
        }

        private void HideAllPanels()
        {
            SetPanelActive(m_menuView.TradePanel, false);
            SetPanelActive(m_menuView.WeaponUpgradePanel, false);
            SetPanelActive(m_menuView.DialoguePanel, false);
            SetPanelActive(m_menuView.StageSelectPanel, false);
            SetPanelActive(m_menuView.EnemyProfilePanel, false);
        }

        private void SetLobbyContentVisible(bool isVisible)
        {
            if (m_menuView.LobbyContentRoot == null)
            {
                return;
            }

            m_menuView.LobbyContentRoot.SetActive(isVisible);
        }

        private void SetPanelActive(GameObject panelRoot, bool isActive)
        {
            if (panelRoot == null)
            {
                return;
            }

            panelRoot.SetActive(isActive);
        }

        private void SetSharedCloseButtonVisible(bool isVisible)
        {
            if (m_menuView == null || m_menuView.SharedCloseButton == null)
            {
                return;
            }

            GameObject buttonObject = m_menuView.SharedCloseButton.gameObject;
            if (buttonObject.activeSelf == isVisible)
            {
                return;
            }

            buttonObject.SetActive(isVisible);
        }

        private GameObject ResolvePanelRoot(LobbyPanelState panelState)
        {
            switch (panelState)
            {
                case LobbyPanelState.Trade:
                    return m_menuView.TradePanel;
                case LobbyPanelState.WeaponUpgrade:
                    return m_menuView.WeaponUpgradePanel;
                case LobbyPanelState.Dialogue:
                    return m_menuView.DialoguePanel;
                case LobbyPanelState.StageSelect:
                    return m_menuView.StageSelectPanel;
                case LobbyPanelState.EnemyProfile:
                    return m_menuView.EnemyProfilePanel;
                case LobbyPanelState.Main:
                default:
                    return null;
            }
        }

        private void MoveToTrainingScene()
        {
            HideHoverLabel();

            HideAllPanels();
            SetLobbyContentVisible(true);
            SetSharedCloseButtonVisible(false);
            m_currentPanelRoot = null;
            m_currentPanelState = LobbyPanelState.Main;

            if (m_stageDatabase != null && !string.IsNullOrWhiteSpace(m_stageId))
            {
                if (App.StageTransitionManager == null)
                {
                    KuLogger.LogError("LobbySceneController: StageTransitionManager is missing.");
                    return;
                }

                App.StageTransitionManager.Initialize(m_stageDatabase);
                if (!App.StageTransitionManager.RequestMove(m_stageId))
                {
                    KuLogger.LogError(string.Format("LobbySceneController: Failed to move to stage '{0}'.", m_stageId));
                }

                return;
            }

            if (string.IsNullOrWhiteSpace(m_trainingSceneName))
            {
                KuLogger.LogError("LobbySceneController: Training scene name is empty.");
                return;
            }

            if (App.SceneLoader == null)
            {
                KuLogger.LogError("LobbySceneController: SceneLoader is missing.");
                return;
            }

            if (m_useLoading)
            {
                App.SceneLoader.Load(m_trainingSceneName, m_loadingSceneName);
                return;
            }

            App.SceneLoader.Load(m_trainingSceneName, string.Empty);
            App.GameStateManager?.TrySetState(GameState.Loading, this);
        }

        private bool HandleStageSelectBackAction()
        {
            if (m_currentPanelState != LobbyPanelState.StageSelect || m_stagePreviewManager == null)
            {
                return false;
            }

            StagePreviewBackResult backResult = m_stagePreviewManager.HandleBackNavigation();
            if (backResult == StagePreviewBackResult.None)
            {
                return false;
            }

            if (backResult == StagePreviewBackResult.ClosedStageSelect)
            {
                CloseCurrentPanel();
                return true;
            }

            return true;
        }

        private bool HandlePanelSubPopupBackAction()
        {
            return false;
        }

        private void HandleStagePreviewBackRequested()
        {
            HandleBackAction();
        }

        private void HandleStageStartRequested(StageDefinition stageDefinition)
        {
            if (stageDefinition == null || !stageDefinition.HasValidSceneSequence())
            {
                KuLogger.LogError("LobbySceneController: StageDefinition is invalid.");
                return;
            }

            HideHoverLabel();
            HideAllPanels();
            SetLobbyContentVisible(true);
            SetSharedCloseButtonVisible(false);
            CloseStagePreview();
            m_currentPanelRoot = null;
            m_currentPanelState = LobbyPanelState.Main;

            string stageId = stageDefinition.GetResolvedStageId();
            if (App.StageTransitionManager != null && m_stageDatabase != null && !string.IsNullOrWhiteSpace(stageId))
            {
                App.StageTransitionManager.Initialize(m_stageDatabase);
                if (!App.StageTransitionManager.RequestMove(stageId))
                {
                    KuLogger.LogError(string.Format("LobbySceneController: Failed to move to stage '{0}'.", stageId));
                }

                return;
            }

            string targetSceneName = stageDefinition.GetFirstSceneName();
            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                KuLogger.LogError("LobbySceneController: Target scene name is empty.");
                return;
            }

            if (App.SceneLoader == null)
            {
                KuLogger.LogError("LobbySceneController: SceneLoader is missing.");
                return;
            }

            App.SceneLoader.Load(targetSceneName, stageDefinition.LoadingSceneName);
            App.GameStateManager?.TrySetState(GameState.Loading, this);
        }

        private void CloseStagePreview()
        {
            if (m_stagePreviewManager == null)
            {
                return;
            }

            m_stagePreviewManager.ClosePreview();
        }

        private void BindCloseButton(Button closeButton)
        {
            if (closeButton == null)
            {
                return;
            }

            closeButton.onClick.AddListener(OnClickCloseCurrentPanel);
        }

        private void UnbindCloseButton(Button closeButton)
        {
            if (closeButton == null)
            {
                return;
            }

            closeButton.onClick.RemoveListener(OnClickCloseCurrentPanel);
        }
    }
}






