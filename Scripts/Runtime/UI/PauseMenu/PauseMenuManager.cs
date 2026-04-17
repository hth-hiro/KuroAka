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
                || gameStateManager.IsState(GameState.Gameplay);
        }

        private void HandleEscapeInput()
        {
            if (IsPopupOpen())
            {
                m_confirmPopup.Hide();
                return;
            }

            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null) return;

            if (gameStateManager.IsInputLocked) return;

            if (gameStateManager.IsState(GameState.Interaction) || gameStateManager.IsState(GameState.StageSelect))
            {
                return;
            }

            if (!gameStateManager.IsState(GameState.MenuOverlay))
            {
                if (!CanUseMenuOverlay(gameStateManager))
                {
                    return;
                }

                gameStateManager.TryEnterMenuOverlay();
                return;
            }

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
            if (m_pauseMenuRoot != null)
            {
                m_pauseMenuRoot.SetActive(isOpen);
            }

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

                return;
            }

            ShowMainPanel();
        }
    }
}