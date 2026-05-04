using UnityEngine;
namespace KuroAka
{
    public class MainSceneController : MonoBehaviour
    {
        [SerializeField] private MainMenuView m_mainMenuView;
        [SerializeField] private GameObject m_creditPanel;
        [SerializeField] private ConfirmPopup m_confirmPopup;
        [Header("Scene Name")]
        [SerializeField] private string m_lobbySceneName = "Lobby";
        [SerializeField] private string m_loadingSceneName = "Loading";
        [SerializeField] private bool m_useLoading = true;
        private void Awake()
        {
            CacheMainMenuView();
        }
        private void OnEnable()
        {
            BindMainMenuButtons();
        }
        private void Start()
        {
            if (m_creditPanel != null)
            {
                m_creditPanel.SetActive(false);
            }
            App.GameStateManager?.TrySetState(GameState.MainMenu, this);
        }
        private void OnDisable()
        {
            UnbindMainMenuButtons();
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
                App.SceneLoader?.Load(m_lobbySceneName, string.Empty);
                App.GameStateManager.TrySetState(GameState.Loading);
            }
        }
        public bool IsCreditPanelOpen()
        {
            return m_creditPanel != null && m_creditPanel.activeSelf;
        }
        public void OnClickQuitGame()
        {
            if (m_confirmPopup == null)
            {
                QuitGame();
                return;
            }
            m_confirmPopup.Show("\uC815\uB9D0\uB85C \uAC8C\uC784\uC744 \uC885\uB8CC\uD558\uACA0\uC2B5\uB2C8\uAE4C?", QuitGame);
        }
        private void CacheMainMenuView()
        {
            if (m_mainMenuView != null)
            {
                return;
            }
            m_mainMenuView = Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include);
        }
        private void BindMainMenuButtons()
        {
            CacheMainMenuView();
            UnbindMainMenuButtons();
            m_mainMenuView.StartButton.onClick.AddListener(StartGame);
            m_mainMenuView.OptionButton.onClick.AddListener(OnClickSettings);
            m_mainMenuView.CreditButton.onClick.AddListener(OpenCreditPanel);
            m_mainMenuView.QuitButton.onClick.AddListener(OnClickQuitGame);
            m_mainMenuView.CloseCreditButton.onClick.AddListener(CloseCreditPanel);
        }
        private void UnbindMainMenuButtons()
        {
            if (m_mainMenuView == null)
            {
                return;
            }
            m_mainMenuView.StartButton.onClick.RemoveListener(StartGame);
            m_mainMenuView.OptionButton.onClick.RemoveListener(OnClickSettings);
            m_mainMenuView.CreditButton.onClick.RemoveListener(OpenCreditPanel);
            m_mainMenuView.QuitButton.onClick.RemoveListener(OnClickQuitGame);
            m_mainMenuView.CloseCreditButton.onClick.RemoveListener(CloseCreditPanel);
        }
        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}