using UnityEngine;

namespace KuroAka
{
    public class MainMenuManager : MonoBehaviour
    {
        [SerializeField] private GameObject m_creditPanel;

        [Header("Scene Name")]
        [SerializeField] private string m_lobbySceneName = "Lobby";
        [SerializeField] private string m_loadingSceneName = "Loading";

        [SerializeField] private bool m_hideCreditPanelOnStart = true;

        [SerializeField] private bool m_useLoading = true;

        private void Start()
        {
            if (m_hideCreditPanelOnStart && m_creditPanel != null)
            {
                m_creditPanel.SetActive(false);
            }

            App.GameStateManager?.TrySetState(GameState.MainMenu, this);
        }

        public void OnClickSettings()
        {
            App.GameStateManager?.TryEnterMenuOverlay();
        }

        public void OpenCreditPanel()
        {
            if (m_creditPanel == null)
            {
                return;
            }

            m_creditPanel.SetActive(true);
        }

        public void CloseCreditPanel()
        {
            if (m_creditPanel == null)
            {
                return;
            }

            m_creditPanel.SetActive(false);
        }

        public void StartGame()
        {
            if (string.IsNullOrWhiteSpace(m_lobbySceneName))
            {
                return;
            }

            if (App.SceneLoader == null)
            {
                KuLogger.LogError("SceneLoader is not initialized.");
                return;
            }

            if (m_useLoading)
            {
                App.SceneLoader.Load(m_lobbySceneName, m_loadingSceneName);

            }
            else
            {
                App.SceneLoader.Load(m_lobbySceneName, "");
                App.GameStateManager.TrySetState(GameState.Loading);
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
