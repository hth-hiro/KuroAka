using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public class MainSceneController : MonoBehaviour
    {
        [SerializeField] private GameObject m_creditPanel;
        [SerializeField] private ConfirmPopup m_confirmPopup;

        [Header("Scene Name")]
        [SerializeField] private string m_lobbySceneName = "Lobby";
        [SerializeField] private string m_loadingSceneName = "Loading";

        [SerializeField] private bool m_useLoading = true;

        private void Start()
        {
            if (m_creditPanel != null)
            {
                m_creditPanel.SetActive(false);
            }

            App.GameStateManager?.TrySetState(GameState.MainMenu, this);
        }

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            HandleEscapeInput();
        }

        public void OnClickSettings()
        {
            App.GameStateManager?.TryEnterMenuOverlay();
        }

        public void OpenCreditPanel()
        {
            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null)
            {
                return;
            }

            if (m_creditPanel == null)
            {
                return;
            }

            if (gameStateManager.IsState(GameState.Credit))
            {
                m_creditPanel.SetActive(true);
                return;
            }

            bool didChangeState = gameStateManager.TrySetState(GameState.Credit, this);
            if (!didChangeState && !gameStateManager.IsState(GameState.Credit))
            {
                return;
            }

            m_creditPanel.SetActive(true);
        }

        public void CloseCreditPanel()
        {
            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null)
            {
                return;
            }

            if (m_creditPanel == null)
            {
                return;
            }

            m_creditPanel.SetActive(false);

            if (gameStateManager.IsState(GameState.Credit))
            {
                gameStateManager.TrySetState(GameState.MainMenu, this);
            }
        }

        public void StartGame()
        {
            if (string.IsNullOrWhiteSpace(m_lobbySceneName))
            {
                return;
            }

            if (m_useLoading)
            {
                App.SceneLoader?.Load(m_lobbySceneName, m_loadingSceneName);
            }
            else
            {
                App.SceneLoader?.Load(m_lobbySceneName, "");
                App.GameStateManager.TrySetState(GameState.Loading);
            }
        }

        public bool IsCreditPanelOpen()
        {
            return IsCreditOpen();
        }

        public void OnClickQuitGame()
        {
            if (m_confirmPopup == null)
            {
                QuitGame();
                return;
            }

            m_confirmPopup.Show("정말로 게임을 종료하시겠습니까?", QuitGame);
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private bool IsCreditOpen()
        {
            return m_creditPanel != null && m_creditPanel.activeSelf;
        }

        private bool IsMainSceneState(GameState state)
        {
            return state == GameState.MainMenu || state == GameState.Credit;
        }

        private void HandleEscapeInput()
        {
            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null)
            {
                return;
            }

            if (gameStateManager.IsInputLocked)
            {
                return;
            }

            GameState currentState = gameStateManager.CurrentState;
            if (!IsMainSceneState(currentState))
            {
                return;
            }

            if (currentState == GameState.Credit)
            {
                CloseCreditPanel();
            }
        }
    }
}
