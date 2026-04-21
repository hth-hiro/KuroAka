using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KuroAka
{
    public class LobbySceneController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button m_stageSelectButton;
        [SerializeField] private StagePreviewManager m_stagePreviewManager;

        [Space(8)]
        [Header("Interaction")]
        [SerializeField] private LayerMask m_interactableLayer; // 인터랙션 가능한 레이어 설정
        [SerializeField] private float m_maxInteractDistance = 100f;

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
                m_stagePreviewManager.OnBackRequested += RequestCloseStageSelect;
            }
        }

        private void OnDisable()
        {
            if (m_stagePreviewManager != null)
            {
                m_stagePreviewManager.OnBackRequested -= RequestCloseStageSelect;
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
            RequestCloseStageSelect();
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
                RequestCloseStageSelect();
            }
        }

        private void HandleMouseClick()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (!TryGetClickedInteractable(out IInteractable interactable, out LobbyNPC lobbyNpc, out string hitName))
            {
                return;
            }

            BeginInteraction(interactable, lobbyNpc, hitName);
        }

        private bool TryGetClickedInteractable(out IInteractable interactable, out LobbyNPC lobbyNpc, out string hitName)
        {
            interactable = null;
            lobbyNpc = null;
            hitName = string.Empty;

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return false;
            }

            Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, m_maxInteractDistance, m_interactableLayer))
            {
                return false;
            }

            interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable == null)
            {
                return false;
            }

            lobbyNpc = hit.collider.GetComponentInParent<LobbyNPC>();
            hitName = hit.collider.name;
            return true;
        }

        private void BeginInteraction(IInteractable interactable, LobbyNPC lobbyNpc, string hitName)
        {
            if (lobbyNpc != null)
            {
                RegisterActiveLobbyNpc(lobbyNpc);
            }

            KuLogger.Log(string.Format("{0} 상호작용 시작", hitName));
            interactable.OnInteract();
        }

        private void EnterStageSelect()
        {
            if (m_stagePreviewManager == null)
            {
                return;
            }

            bool didChangeState = App.GameStateManager.TrySetState(GameState.StageSelect);
            if (!didChangeState && !App.GameStateManager.IsState(GameState.StageSelect))
            {
                return;
            }
        }

        private void RequestCloseStageSelect()
        {
            if (m_stagePreviewManager == null)
            {
                return;
            }

            StagePreviewBackResult backResult = m_stagePreviewManager.HandleBackNavigation();
            ProcessStagePreviewBackResult(backResult);
        }

        private void ProcessStagePreviewBackResult(StagePreviewBackResult backResult)
        {
            if (backResult == StagePreviewBackResult.ReturnedToSelect)
            {
                return;
            }

            if (backResult != StagePreviewBackResult.ClosedStageSelect)
            {
                return;
            }

            if (m_activeLobbyNpc != null)
            {
                ReturnFromStageSelectToInteraction();
                return;
            }

            ReturnFromStageSelectToLobby();
        }

        private void ReturnFromStageSelectToInteraction()
        {
            App.GameStateManager.TrySetState(GameState.Interaction);
            m_activeLobbyNpc.OnReInteract();
        }

        private void ReturnFromStageSelectToLobby()
        {
            App.GameStateManager.TrySetState(GameState.Lobby);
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