using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KuroAka
{
    public class LobbyMenuManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button m_stageSelectButton;
        [SerializeField] private StagePreviewManager m_stagePreviewManager;
        [SerializeField] private LayerMask m_interactableLayer; // 인터랙션 가능한 레이어 설정
        [SerializeField] private float m_maxDistance = 100f;

        private LobbyNPC m_activeLobbyNpc;

        public interface IInteractable
        {
            void OnInteract();
            void RequestClose();
        }

        private void OnEnable()
        {
            if (m_stagePreviewManager != null)
            {
                m_stagePreviewManager.OnBackRequested += HandleStagePreviewBack;
            }
        }

        private void OnDisable()
        {
            if (m_stagePreviewManager != null)
            {
                m_stagePreviewManager.OnBackRequested -= HandleStagePreviewBack;
            }
        }

        private void Start()
        {
            App.GameStateManager.TrySetState(GameState.Lobby);

            if (m_stageSelectButton != null)
            {
                m_stageSelectButton.onClick.RemoveAllListeners();
                m_stageSelectButton.onClick.AddListener(OnClickOpenStageSelect);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleEscapeInput();
            }

            if (App.GameStateManager.IsInputLocked)
            {
                return;
            }

            if (App.GameStateManager.IsState(GameState.Lobby))
            {
                HandleMouseClick();
            }
        }

        public void OnClickOpenStageSelect()
        {
            if (m_activeLobbyNpc != null && App.GameStateManager.IsState(GameState.Interaction))
            {
                m_activeLobbyNpc.RequestEnterStagePreview(EnterStageSelect);
                return;
            }

            EnterStageSelect();
        }

        public void OnClickCloseStageSelect()
        {
            HandleStagePreviewBack();
        }

        public void OnCLickCloseStageSelect()
        {
            OnClickCloseStageSelect();
        }

        private void HandleEscapeInput()
        {
            GameState currentState = App.GameStateManager.CurrentState;
            bool isInputLocked = App.GameStateManager.IsInputLocked;
            bool hasActiveLobbyNpc = m_activeLobbyNpc != null;

            KuLogger.Log(string.Format(
                "Lobby ESC 입력 - State: {0}, IsInputLocked: {1}, HasActiveNpc: {2}",
                currentState,
                isInputLocked,
                hasActiveLobbyNpc));

            if (isInputLocked)
            {
                return;
            }

            if (currentState == GameState.Interaction)
            {
                if (m_activeLobbyNpc != null)
                {
                    m_activeLobbyNpc.RequestClose();
                }

                return;
            }

            if (currentState == GameState.StageSelect)
            {
                HandleStagePreviewBack();
            }
        }

        private void HandleMouseClick()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            {
                return;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (!Physics.Raycast(ray, out RaycastHit hit, m_maxDistance, m_interactableLayer))
            {
                return;
            }

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable == null)
            {
                return;
            }

            LobbyNPC lobbyNpc = hit.collider.GetComponentInParent<LobbyNPC>();
            if (lobbyNpc != null)
            {
                RegisterActiveLobbyNpc(lobbyNpc);
            }

            KuLogger.Log(string.Format("{0} 상호작용 시작", hit.collider.name));
            interactable.OnInteract();
        }

        private void EnterStageSelect()
        {
            if (m_stagePreviewManager == null)
            {
                return;
            }

            App.GameStateManager.TrySetState(GameState.StageSelect);
            m_stagePreviewManager.OpenPreview();
        }

        private void HandleStagePreviewBack()
        {
            if (m_stagePreviewManager == null)
            {
                return;
            }

            StagePreviewBackResult backResult = m_stagePreviewManager.HandleBackNavigation();
            if (backResult != StagePreviewBackResult.ClosedStageSelect)
            {
                return;
            }

            App.GameStateManager.TrySetState(GameState.Interaction);

            if (m_activeLobbyNpc != null)
            {
                m_activeLobbyNpc.OnReInteract();
            }
        }

        private void RegisterActiveLobbyNpc(LobbyNPC lobbyNpc)
        {
            if (lobbyNpc == null)
            {
                return;
            }

            if (m_activeLobbyNpc == lobbyNpc)
            {
                return;
            }

            UnregisterActiveLobbyNpc();
            m_activeLobbyNpc = lobbyNpc;
            m_activeLobbyNpc.OnClosed += HandleLobbyNpcClosed;
        }

        private void UnregisterActiveLobbyNpc()
        {
            if (m_activeLobbyNpc == null)
            {
                return;
            }

            m_activeLobbyNpc.OnClosed -= HandleLobbyNpcClosed;
            m_activeLobbyNpc = null;
        }

        private void HandleLobbyNpcClosed(LobbyNPC lobbyNpc)
        {
            if (m_activeLobbyNpc != lobbyNpc)
            {
                return;
            }

            UnregisterActiveLobbyNpc();
        }
    }
}