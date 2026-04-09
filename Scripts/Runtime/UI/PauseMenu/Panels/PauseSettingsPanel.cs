using UnityEngine;
using TMPro;

namespace KuroAka
{
    public class PauseSettingsPanel : MonoBehaviour
    {
        [SerializeField] private GraphicsTab m_graphicsTab;
        [SerializeField] private GameObject m_audioTab;
        [SerializeField] private GameplayTab m_gameplayTab;
        [SerializeField] private ControlTab m_controlTab;
        [SerializeField] private PauseMenuManager m_pauseMenuManager;
        [SerializeField] private ConfirmPopup m_confirmPopup;
        [SerializeField] private TextMeshProUGUI m_graphicsLabel;
        [SerializeField] private TextMeshProUGUI m_audioLabel;
        [SerializeField] private TextMeshProUGUI m_gameplayLabel;
        [SerializeField] private TextMeshProUGUI m_controlLabel;
        [SerializeField] private Color m_selectedColor = Color.white;
        [SerializeField] private Color m_unselectedColor = Color.gray;

        private void OnEnable()
        {
            ResetToDefault();
        }

        public void ResetToDefault()
        {
            ShowGraphics();
        }

        public void ShowGraphics()
        {
            SetPanelState(m_graphicsTab != null ? m_graphicsTab.gameObject : null, true);
            SetPanelState(m_audioTab, false);
            SetPanelState(m_gameplayTab != null ? m_gameplayTab.gameObject : null, false);
            SetPanelState(m_controlTab != null ? m_controlTab.gameObject : null, false);
            UpdateLabelState(m_graphicsLabel);
        }

        public void ShowAudio()
        {
            SetPanelState(m_graphicsTab != null ? m_graphicsTab.gameObject : null, false);
            SetPanelState(m_audioTab, true);
            SetPanelState(m_gameplayTab != null ? m_gameplayTab.gameObject : null, false);
            SetPanelState(m_controlTab != null ? m_controlTab.gameObject : null, false);
            UpdateLabelState(m_audioLabel);
        }

        public void ShowGameplay()
        {
            SetPanelState(m_graphicsTab != null ? m_graphicsTab.gameObject : null, false);
            SetPanelState(m_audioTab, false);
            SetPanelState(m_gameplayTab != null ? m_gameplayTab.gameObject : null, true);
            SetPanelState(m_controlTab != null ? m_controlTab.gameObject : null, false);
            UpdateLabelState(m_gameplayLabel);
        }

        public void ShowControl()
        {
            SetPanelState(m_graphicsTab != null ? m_graphicsTab.gameObject : null, false);
            SetPanelState(m_audioTab, false);
            SetPanelState(m_gameplayTab != null ? m_gameplayTab.gameObject : null, false);
            SetPanelState(m_controlTab != null ? m_controlTab.gameObject : null, true);
            UpdateLabelState(m_controlLabel);
        }

        public void OnGraphicsChanged(bool isOn)
        {
            if (!isOn)
            {
                return;
            }

            ShowGraphics();
        }

        public void OnAudioChanged(bool isOn)
        {
            if (!isOn)
            {
                return;
            }

            ShowAudio();
        }

        public void OnGameplayChanged(bool isOn)
        {
            if (!isOn)
            {
                return;
            }

            ShowGameplay();
        }

        public void OnControlChanged(bool isOn)
        {
            if (!isOn)
            {
                return;
            }

            ShowControl();
        }

        public void OnClickBack()
        {
            if (m_graphicsTab != null && m_graphicsTab.gameObject.activeSelf)
            {
                m_graphicsTab.RequestClose(m_confirmPopup, CloseSettingsPanel);
                return;
            }

            SaveCurrentSettings();
            CloseSettingsPanel();
        }

        private void SaveCurrentSettings()
        {
            if (SettingsManager.Instance == null)
            {
                return;
            }

            SettingsManager.Instance.Save();
        }

        private void CloseSettingsPanel()
        {
            if (m_pauseMenuManager != null)
            {
                m_pauseMenuManager.ShowMainPanel();
            }
        }

        private void SetPanelState(GameObject panelObject, bool isActive)
        {
            if (panelObject != null)
            {
                panelObject.SetActive(isActive);
            }
        }

        private void UpdateLabelState(TextMeshProUGUI selectedLabel)
        {
            SetLabelColor(m_graphicsLabel, m_unselectedColor);
            SetLabelColor(m_audioLabel, m_unselectedColor);
            SetLabelColor(m_gameplayLabel, m_unselectedColor);
            SetLabelColor(m_controlLabel, m_unselectedColor);
            SetLabelColor(selectedLabel, m_selectedColor);
        }

        private void SetLabelColor(TextMeshProUGUI label, Color color)
        {
            if (label == null)
            {
                return;
            }

            label.color = color;
        }
    }
}
