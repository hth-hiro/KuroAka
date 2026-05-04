using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public class PauseMenuManager : MonoBehaviour
    {
        [SerializeField] private GameObject m_pauseMenuRoot;
        [SerializeField] private GameObject m_mainPanel;
        [SerializeField] private PauseSettingsPanel m_settingsPanel;
        [SerializeField] private GameObject m_characterInfoPanel;
        [SerializeField] private ConfirmPopup m_confirmPopup;
        [SerializeField] private string m_mainMenuSceneName = "TestMain";

        private bool m_isOpen;
        private MainSceneController m_mainSceneController;
        private LobbySceneController m_lobbySceneController;
        private StagePreviewManager m_stagePreviewManager;

        private void Awake()
        {
            CacheConfirmPopup();
        }

        private void OnEnable()
        {
            GameStateManager.StateChanged -= OnGameStateChanged;
            GameStateManager.StateChanged += OnGameStateChanged;
            RefreshUiFromCurrentState();
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnGameStateChanged;
        }

        private void Start()
        {
            CacheControllers();
        }

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleEscapeInput();
            }
        }

        private void CacheConfirmPopup()
        {
            if (m_confirmPopup != null)
            {
                return;
            }

            m_confirmPopup = Object.FindFirstObjectByType<ConfirmPopup>(FindObjectsInactive.Include);
        }

        private void CacheControllers()
        {
            if (m_mainSceneController == null)
                m_mainSceneController = Object.FindFirstObjectByType<MainSceneController>();

            if (m_lobbySceneController == null)
                m_lobbySceneController = Object.FindFirstObjectByType<LobbySceneController>();

            if (m_stagePreviewManager == null)
                m_stagePreviewManager = Object.FindFirstObjectByType<StagePreviewManager>();
        }

        public void TogglePauseMenu()
        {
            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null)
            {
                return;
            }

            if (!gameStateManager.IsState(GameState.MenuOverlay))
            {
                if (!CanUseMenuOverlay(gameStateManager))
                {
                    return;
                }

                OpenPauseMenu();
                return;
            }

            if (IsMainPanelActive())
            {
                ClosePauseMenu();
                return;
            }

            if (m_settingsPanel != null && m_settingsPanel.gameObject.activeSelf)
            {
                m_settingsPanel.OnClickBack();
                return;
            }

            ShowMainPanel();
        }

        public void OpenPauseMenu()
        {
            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null)
            {
                return;
            }

            gameStateManager.TryEnterMenuOverlay();
        }

        public void ClosePauseMenu()
        {
            if (m_confirmPopup != null)
            {
                m_confirmPopup.Hide();
            }

            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null)
            {
                return;
            }

            gameStateManager.TryCloseMenuOverlay();
        }

        public void ShowMainPanel()
        {
            if (m_mainPanel != null)
            {
                m_mainPanel.SetActive(true);
            }

            if (m_settingsPanel != null)
            {
                m_settingsPanel.gameObject.SetActive(false);
            }

            if (m_characterInfoPanel != null)
            {
                m_characterInfoPanel.SetActive(false);
            }
        }

        public void ShowSettingsPanel()
        {
            if (m_mainPanel != null)
            {
                m_mainPanel.SetActive(false);
            }

            if (m_settingsPanel != null)
            {
                m_settingsPanel.gameObject.SetActive(true);
                m_settingsPanel.ResetToDefault();
            }

            if (m_characterInfoPanel != null)
            {
                m_characterInfoPanel.SetActive(false);
            }
        }

        public void ShowCharacterInfoPanel()
        {
            if (m_mainPanel != null)
            {
                m_mainPanel.SetActive(false);
            }

            if (m_settingsPanel != null)
            {
                m_settingsPanel.gameObject.SetActive(false);
            }

            if (m_characterInfoPanel != null)
            {
                m_characterInfoPanel.SetActive(true);
            }
        }

        public void ResumeGame()
        {
            ClosePauseMenu();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ShowQuitConfirmPopup()
        {
            if (m_confirmPopup == null)
            {
                QuitGame();
                return;
            }

            m_confirmPopup.Show("정말로 게임을 종료하시겠습니까?", QuitGame);
        }

        public void ShowReturnToMainMenuConfirmPopup()
        {
            if (m_confirmPopup == null)
            {
                ReturnToMainMenu();
                return;
            }

            m_confirmPopup.Show("정말로 게임에서 나가시겠습니까?", ReturnToMainMenu);
        }

        public void ReturnToMainMenu()
        {
            if (m_confirmPopup != null)
            {
                m_confirmPopup.Hide();
            }

            if (string.IsNullOrWhiteSpace(m_mainMenuSceneName))
            {
                KuLogger.LogError("Main menu scene name is required.");
                return;
            }

            if (App.SceneLoader == null)
            {
                KuLogger.LogError("SceneLoader is not initialized.");
                return;
            }

            App.SceneLoader.Load(m_mainMenuSceneName);
        }

        public void OnClickSettings()
        {
            ShowSettingsPanel();
        }

        public void OnClickCharacterInfo()
        {
            ShowCharacterInfoPanel();
        }

        public void OnClickResetControl()
        {
            App.SettingsManager?.ResetAllBindingsToDefault();
        }

        private bool IsMainPanelActive()
        {
            return m_mainPanel != null && m_mainPanel.activeSelf;
        }

        private bool IsPopupOpen()
        {
            return m_confirmPopup != null && m_confirmPopup.IsOpen();
        }

        private bool CanUseMenuOverlay(GameStateManager gameStateManager)
        {
            if (gameStateManager.IsState(GameState.MenuOverlay))
            {
                return true;
            }

            return gameStateManager.IsState(GameState.MainMenu)
                || gameStateManager.IsState(GameState.Lobby)
                || gameStateManager.IsGameplayLikeState(gameStateManager.CurrentState);
        }

        private void HandleEscapeInput()
        {
            // 1. 최우선 순위: 팝업 닫기
            if (IsPopupOpen())
            {
                m_confirmPopup.Hide();
                return;
            }

            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null || gameStateManager.IsInputLocked) return;

            GameState currentState = gameStateManager.CurrentState;

            // 2. 특수 상태 UI 처리 (Credit, Interaction, StageSelect)
            // 이 상태들은 '일시정지 메뉴'보다 우선되어야 하며, ESC 한 번에 해당 UI만 닫아야 합니다.

            // 크레딧 화면 처리
            if (currentState == GameState.Credit)
            {
                if (m_mainSceneController != null) m_mainSceneController.CloseCreditPanel();
                else gameStateManager.TrySetState(GameState.MainMenu);
                return;
            }

            // 스테이지 선택 및 상호작용 처리 (로비 로직)
            if (currentState == GameState.Interaction || currentState == GameState.StageSelect)
            {
                if (m_lobbySceneController != null)
                {
                    // LobbySceneController.HandleBackAction() 내부에서 
                    // StagePreviewManager의 상세 로직(뒤로가기 결과 판단 등)을 처리하도록 일임합니다.
                    m_lobbySceneController.HandleBackAction();
                }
                return;
            }

            // 3. 일시정지 메뉴(MenuOverlay) 처리
            if (currentState == GameState.MenuOverlay)
            {
                if (IsMainPanelActive())
                {
                    gameStateManager.TryCloseMenuOverlay();
                    return;
                }

                if (m_settingsPanel != null && m_settingsPanel.gameObject.activeSelf)
                {
                    m_settingsPanel.OnClickBack();
                    return;
                }

                ShowMainPanel();
                return;
            }

            // 4. 마지막 순위: 아무것도 해당하지 않을 때 일시정지 메뉴 열기
            if (CanUseMenuOverlay(gameStateManager))
            {
                gameStateManager.TryEnterMenuOverlay();
            }
        }

        private void OnGameStateChanged(GameState previousState, GameState newState)
        {
            if (newState == GameState.MenuOverlay)
            {
                m_isOpen = true;

                if (m_confirmPopup != null)
                {
                    m_confirmPopup.Hide();
                }

                ApplyMenuUi(true);
                return;
            }

            if (previousState == GameState.MenuOverlay && newState != GameState.MenuOverlay)
            {
                m_isOpen = false;

                if (m_confirmPopup != null)
                {
                    m_confirmPopup.Hide();
                }

                ApplyMenuUi(false);
            }
        }

        private void RefreshUiFromCurrentState()
        {
            GameStateManager gameStateManager = App.GameStateManager;
            bool isOpen = gameStateManager != null && gameStateManager.IsState(GameState.MenuOverlay);

            m_isOpen = isOpen;

            if (!isOpen && m_confirmPopup != null)
            {
                m_confirmPopup.Hide();
            }

            ApplyMenuUi(isOpen);
        }

        private void ApplyMenuUi(bool isOpen)
        {
            if (!isOpen)
            {
                if (m_mainPanel != null)
                {
                    m_mainPanel.SetActive(false);
                }

                if (m_settingsPanel != null)
                {
                    m_settingsPanel.gameObject.SetActive(false);
                }

                if (m_characterInfoPanel != null)
                {
                    m_characterInfoPanel.SetActive(false);
                }

                if (m_pauseMenuRoot != null)
                {
                    m_pauseMenuRoot.SetActive(false);
                }

                return;
            }

            if (m_pauseMenuRoot != null)
            {
                m_pauseMenuRoot.SetActive(true);
            }

            ShowMainPanel();
        }
    }
}