using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KuroAka
{
    public class StageFailPopupUI : MonoBehaviour
    {
        private const string k_defaultTitle = "MISSION FAILED";
        private const string k_defaultMessage = "다시 시작하시겠습니까?";

        [SerializeField] private GameObject m_panelRoot;
        [SerializeField] private Button m_restartButton;
        [SerializeField] private TextMeshProUGUI m_titleText;
        [SerializeField] private TextMeshProUGUI m_messageText;
        [SerializeField] private string m_defaultTitle = k_defaultTitle;
        [SerializeField] private string m_defaultMessage = k_defaultMessage;

        private void Awake()
        {
            BindRestartButton();
        }

        private void OnEnable()
        {
            BindRestartButton();
        }

        private void OnDisable()
        {
            UnbindRestartButton();
        }

        public void Show()
        {
            Show(m_defaultTitle, m_defaultMessage);
        }

        public void Show(string title, string message)
        {
            GameObject root = GetPanelRoot();
            root.SetActive(true);

            if (m_titleText != null)
            {
                m_titleText.text = string.IsNullOrWhiteSpace(title) ? m_defaultTitle : title;
            }

            if (m_messageText != null)
            {
                m_messageText.text = string.IsNullOrWhiteSpace(message) ? m_defaultMessage : message;
            }
        }

        public void Hide()
        {
            GetPanelRoot().SetActive(false);
        }

        public void OnClickRestart()
        {
            string currentSceneName = SceneManager.GetActiveScene().name;
            Hide();
            App.SceneLoader?.Load(currentSceneName);
        }

        private void BindRestartButton()
        {
            if (m_restartButton == null)
            {
                return;
            }

            m_restartButton.onClick.RemoveListener(OnClickRestart);
            m_restartButton.onClick.AddListener(OnClickRestart);
        }

        private void UnbindRestartButton()
        {
            if (m_restartButton == null)
            {
                return;
            }

            m_restartButton.onClick.RemoveListener(OnClickRestart);
        }

        private GameObject GetPanelRoot()
        {
            if (m_panelRoot != null)
            {
                return m_panelRoot;
            }

            return gameObject;
        }
    }
}