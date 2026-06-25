using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KuroAka
{
    public enum LegacyLobbyPanelState
    {
        Lobby,
        Panel,
        Interaction,
        StageSelect,
        StagePreview,
    }

    public class LegacyLobbySceneController : MonoBehaviour
    {
        [SerializeField] private LegacyLobbyMenuView m_lobbyMenuView;
        [SerializeField] private StagePreviewManager m_stagePreviewManager;
        [SerializeField] private LayerMask m_interactableLayer;
        [SerializeField] private float m_maxInteractDistance = 100f;

        private LobbyNPC m_activeLobbyNpc;
        private GameObject m_activePanelRoot;
        private LegacyLobbyPanelState m_currentPanelState = LegacyLobbyPanelState.Lobby;
        private bool m_isButtonsBound;

        public interface IInteractable
        {
            void OnInteract();
        }

        private void Awake()
        {
            CacheReferences();
            LogSceneSetupStatus();
        }

        private void OnEnable()
        {
            BindButtons();
            BindStagePreviewEvents();
            GameStateManager.StateChanged += HandleStateChanged;
        }

        private void Start()
        {
            InitializeViewState();
            App.GameStateManager?.TrySetState(GameState.Lobby, this);
        }

        private void Update()
        {
            if (!App.GameStateManager.IsState(GameState.Lobby))
            {
                return;
            }

            Mouse currentMouse = Mouse.current;
            if (currentMouse == null)
            {
                return;
            }

            if (!currentMouse.leftButton.wasPressedThisFrame || EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            TryInteract(currentMouse.position.ReadValue());
        }

        private void OnDisable()
        {
            UnbindButtons();
            UnbindStagePreviewEvents();
            GameStateManager.StateChanged -= HandleStateChanged;
        }

        public void OnClickOpenStageSelect()
        {
            CacheReferences();
            if (m_stagePreviewManager == null)
            {
                KuLogger.LogError("LegacyLobbySceneController: StagePreviewManager is missing.");
                return;
            }

            CloseActivePanel();
            CloseActiveNpc(false);
            SetLobbyRootVisible(false);
            m_stagePreviewManager.OpenPreview();
            m_currentPanelState = LegacyLobbyPanelState.StageSelect;
            App.GameStateManager?.TrySetState(GameState.StageSelect, this);
        }

        public void OnClickCloseStageSelect()
        {
            CloseStageSelect();
        }

        public void OnCLickCloseStageSelect()
        {
            CloseStageSelect();
        }

        public void HandleBackAction()
        {
            if (m_activeLobbyNpc != null)
            {
                m_activeLobbyNpc.RequestClose();
                return;
            }

            if (HandleStagePreviewBackNavigation())
            {
                return;
            }

            if (m_activePanelRoot != null)
            {
                CloseActivePanel();
                RestoreLobbyRoot();
                m_currentPanelState = LegacyLobbyPanelState.Lobby;
                return;
            }

            if (m_currentPanelState != LegacyLobbyPanelState.Lobby)
            {
                RestoreLobbyRoot();
                m_currentPanelState = LegacyLobbyPanelState.Lobby;
                App.GameStateManager?.TrySetState(GameState.Lobby, this);
            }
        }

        private void CacheReferences()
        {
            if (m_lobbyMenuView == null)
            {
                m_lobbyMenuView = Object.FindFirstObjectByType<LegacyLobbyMenuView>(FindObjectsInactive.Include);
            }

            if (m_stagePreviewManager == null)
            {
                m_stagePreviewManager = Object.FindFirstObjectByType<StagePreviewManager>(FindObjectsInactive.Include);
            }
        }

        private void BindButtons()
        {
            CacheReferences();
            if (m_lobbyMenuView == null || m_isButtonsBound)
            {
                return;
            }

            if (m_lobbyMenuView.EscButton != null)
            {
                m_lobbyMenuView.EscButton.onClick.AddListener(HandleBackAction);
            }

            if (m_lobbyMenuView.StageSelectButton != null)
            {
                m_lobbyMenuView.StageSelectButton.onClick.AddListener(OnClickOpenStageSelect);
            }

            LobbyPanelEntry[] panelEntries = m_lobbyMenuView.PanelEntries;
            if (panelEntries != null)
            {
                for (int i = 0; i < panelEntries.Length; i++)
                {
                    LobbyPanelEntry panelEntry = panelEntries[i];
                    if (panelEntry == null || panelEntry.OpenButton == null)
                    {
                        continue;
                    }

                    int panelIndex = i;
                    panelEntry.OpenButton.onClick.AddListener(() => OpenPanel(panelIndex));
                }
            }

            m_isButtonsBound = true;
        }

        private void UnbindButtons()
        {
            if (m_lobbyMenuView == null || !m_isButtonsBound)
            {
                return;
            }

            if (m_lobbyMenuView.EscButton != null)
            {
                m_lobbyMenuView.EscButton.onClick.RemoveListener(HandleBackAction);
            }

            if (m_lobbyMenuView.StageSelectButton != null)
            {
                m_lobbyMenuView.StageSelectButton.onClick.RemoveListener(OnClickOpenStageSelect);
            }

            LobbyPanelEntry[] panelEntries = m_lobbyMenuView.PanelEntries;
            if (panelEntries != null)
            {
                for (int i = 0; i < panelEntries.Length; i++)
                {
                    LobbyPanelEntry panelEntry = panelEntries[i];
                    if (panelEntry == null || panelEntry.OpenButton == null)
                    {
                        continue;
                    }

                    panelEntry.OpenButton.onClick.RemoveAllListeners();
                }
            }

            m_isButtonsBound = false;
        }

        private void BindStagePreviewEvents()
        {
            if (m_stagePreviewManager == null)
            {
                return;
            }

            m_stagePreviewManager.OnBackRequested += HandleBackAction;
            m_stagePreviewManager.OnStageStartRequested += HandleStageStartRequested;
        }

        private void UnbindStagePreviewEvents()
        {
            if (m_stagePreviewManager == null)
            {
                return;
            }

            m_stagePreviewManager.OnBackRequested -= HandleBackAction;
            m_stagePreviewManager.OnStageStartRequested -= HandleStageStartRequested;
        }

        private void InitializeViewState()
        {
            CacheReferences();
            CloseActivePanel();
            CloseStageSelectVisuals();
            RestoreLobbyRoot();
            m_currentPanelState = LegacyLobbyPanelState.Lobby;
        }

        private void OpenPanel(int panelIndex)
        {
            LobbyPanelEntry panelEntry = GetPanelEntry(panelIndex);
            if (panelEntry == null || panelEntry.PanelRoot == null)
            {
                KuLogger.LogWarning(string.Format("LegacyLobbySceneController: Panel entry at index {0} is not configured.", panelIndex));
                return;
            }

            CloseActiveNpc(false);
            CloseStageSelectVisuals();
            CloseActivePanel();
            SetLobbyRootVisible(false);
            panelEntry.PanelRoot.SetActive(true);
            m_activePanelRoot = panelEntry.PanelRoot;
            m_currentPanelState = LegacyLobbyPanelState.Panel;
        }

        private void CloseActivePanel()
        {
            if (m_activePanelRoot != null)
            {
                m_activePanelRoot.SetActive(false);
                m_activePanelRoot = null;
            }
        }

        private void CloseStageSelect()
        {
            CloseStageSelectVisuals();
            RestoreLobbyRoot();
            m_currentPanelState = LegacyLobbyPanelState.Lobby;
            App.GameStateManager?.TrySetState(GameState.Lobby, this);
        }

        private bool HandleStagePreviewBackNavigation()
        {
            if (m_stagePreviewManager == null)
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
                RestoreLobbyRoot();
                m_currentPanelState = LegacyLobbyPanelState.Lobby;
                App.GameStateManager?.TrySetState(GameState.Lobby, this);
                return true;
            }

            m_currentPanelState = LegacyLobbyPanelState.StageSelect;
            App.GameStateManager?.TrySetState(GameState.StageSelect, this);
            return true;
        }

        private void HandleStageStartRequested(StageDefinition stageDefinition)
        {
            if (stageDefinition == null || !stageDefinition.HasValidSceneSequence())
            {
                KuLogger.LogError("LegacyLobbySceneController: StageDefinition is invalid.");
                return;
            }

            string targetSceneName = stageDefinition.GetFirstSceneName();
            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                KuLogger.LogError("LegacyLobbySceneController: Target scene name is empty.");
                return;
            }

            string loadingSceneName = stageDefinition.LoadingSceneName;
            App.SceneLoader.Load(targetSceneName, loadingSceneName);
            App.GameStateManager?.TrySetState(GameState.Loading, this);
        }

        private void HandleStateChanged(GameState prev, GameState next)
        {
            _ = prev;

            if (next == GameState.Lobby)
            {
                if (m_activeLobbyNpc == null && m_activePanelRoot == null)
                {
                    RestoreLobbyRoot();
                    m_currentPanelState = LegacyLobbyPanelState.Lobby;
                }

                return;
            }

            if (next == GameState.Interaction)
            {
                m_currentPanelState = LegacyLobbyPanelState.Interaction;
                SetLobbyRootVisible(false);
                return;
            }

            if (next == GameState.StageSelect)
            {
                m_currentPanelState = LegacyLobbyPanelState.StageSelect;
                SetLobbyRootVisible(false);
            }
        }

        private void TryInteract(Vector2 pointerPosition)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                KuLogger.LogError("LegacyLobbySceneController: Main camera is missing.");
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(pointerPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, m_maxInteractDistance, m_interactableLayer))
            {
                return;
            }

            LobbyNPC lobbyNpc = hit.collider.GetComponentInParent<LobbyNPC>();
            if (lobbyNpc != null)
            {
                ActivateNpc(lobbyNpc);
                return;
            }

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            interactable?.OnInteract();
        }

        private void ActivateNpc(LobbyNPC lobbyNpc)
        {
            if (lobbyNpc == null)
            {
                return;
            }

            if (m_activeLobbyNpc != null && m_activeLobbyNpc != lobbyNpc)
            {
                m_activeLobbyNpc.OnClosed -= HandleNpcClosed;
            }

            m_activeLobbyNpc = lobbyNpc;
            m_activeLobbyNpc.OnClosed -= HandleNpcClosed;
            m_activeLobbyNpc.OnClosed += HandleNpcClosed;
            CloseActivePanel();
            CloseStageSelectVisuals();
            SetLobbyRootVisible(false);
            m_currentPanelState = LegacyLobbyPanelState.Interaction;
            lobbyNpc.OnInteract();
        }

        private void HandleNpcClosed(LobbyNPC lobbyNpc)
        {
            if (m_activeLobbyNpc == lobbyNpc)
            {
                m_activeLobbyNpc.OnClosed -= HandleNpcClosed;
                m_activeLobbyNpc = null;
            }

            RestoreLobbyRoot();
            m_currentPanelState = LegacyLobbyPanelState.Lobby;
        }

        private void CloseActiveNpc(bool notifyClosed)
        {
            if (m_activeLobbyNpc == null)
            {
                return;
            }

            m_activeLobbyNpc.OnClosed -= HandleNpcClosed;
            if (notifyClosed)
            {
                m_activeLobbyNpc.RequestClose();
            }

            m_activeLobbyNpc = null;
        }

        private void CloseStageSelectVisuals()
        {
            if (m_stagePreviewManager == null)
            {
                return;
            }

            m_stagePreviewManager.ClosePreview();
        }

        private void RestoreLobbyRoot()
        {
            CloseActivePanel();
            SetLobbyRootVisible(true);
        }

        private void SetLobbyRootVisible(bool isVisible)
        {
            if (m_lobbyMenuView == null || m_lobbyMenuView.LobbyContentRoot == null)
            {
                return;
            }

            m_lobbyMenuView.LobbyContentRoot.SetActive(isVisible);
        }

        private LobbyPanelEntry GetPanelEntry(int panelIndex)
        {
            if (m_lobbyMenuView == null || m_lobbyMenuView.PanelEntries == null || panelIndex < 0 || panelIndex >= m_lobbyMenuView.PanelEntries.Length)
            {
                return null;
            }

            return m_lobbyMenuView.PanelEntries[panelIndex];
        }

        private void LogSceneSetupStatus()
        {
            if (m_lobbyMenuView == null)
            {
                KuLogger.LogError("LegacyLobbySceneController: LegacyLobbyMenuView is missing.");
            }
            else
            {
                m_lobbyMenuView.LogMissingReferences();
            }

            if (m_stagePreviewManager == null)
            {
                KuLogger.LogWarning("LegacyLobbySceneController: StagePreviewManager is missing.");
            }

            if (App.SceneLoader == null)
            {
                KuLogger.LogWarning("LegacyLobbySceneController: SceneLoader is missing.");
            }

            if (App.GameStateManager == null)
            {
                KuLogger.LogWarning("LegacyLobbySceneController: GameStateManager is missing.");
            }
        }
    }
}