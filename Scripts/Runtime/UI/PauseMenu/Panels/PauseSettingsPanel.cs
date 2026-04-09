using UnityEngine;
using TMPro;

namespace KuroAka
{
    public class PauseSettingsPanel : MonoBehaviour
    {
        private enum TabType
        {
            Graphics,
            Audio,
            Gameplay,
            Control,
        }

        [SerializeField] private GraphicsTab m_graphicsTab;
        [SerializeField] private AudioTab m_audioTab;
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
            ShowTab(TabType.Graphics);
        }

        public void ShowGraphics()
        {
            RequestSwitchTab(TabType.Graphics);
        }

        public void ShowAudio()
        {
            RequestSwitchTab(TabType.Audio);
        }

        public void ShowGameplay()
        {
            RequestSwitchTab(TabType.Gameplay);
        }

        public void ShowControl()
        {
            RequestSwitchTab(TabType.Control);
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
            if (IsGraphicsTabActive())
            {
                m_graphicsTab.RequestClose(m_confirmPopup, CloseSettingsPanel);
                return;
            }

            SaveCurrentSettings();
            CloseSettingsPanel();
        }

        private void RequestSwitchTab(TabType tabType)
        {
            if (IsTabActive(tabType))
            {
                return;
            }

            if (ShouldRequestGraphicsClose(tabType))
            {
                m_graphicsTab.RequestClose(m_confirmPopup, () => ShowTab(tabType));
                return;
            }

            ShowTab(tabType);
        }

        private void ShowTab(TabType tabType)
        {
            SetPanelState(m_graphicsTab != null ? m_graphicsTab.gameObject : null, tabType == TabType.Graphics);
            SetPanelState(m_audioTab != null ? m_audioTab.gameObject : null, tabType == TabType.Audio);
            SetPanelState(m_gameplayTab != null ? m_gameplayTab.gameObject : null, tabType == TabType.Gameplay);
            SetPanelState(m_controlTab != null ? m_controlTab.gameObject : null, tabType == TabType.Control);

            switch (tabType)
            {
                case TabType.Graphics:
                    UpdateLabelState(m_graphicsLabel);
                    break;
                case TabType.Audio:
                    UpdateLabelState(m_audioLabel);
                    break;
                case TabType.Gameplay:
                    UpdateLabelState(m_gameplayLabel);
                    break;
                case TabType.Control:
                    UpdateLabelState(m_controlLabel);
                    break;
            }
        }

        private bool ShouldRequestGraphicsClose(TabType nextTabType)
        {
            return nextTabType != TabType.Graphics && IsGraphicsTabActive();
        }

        private bool IsGraphicsTabActive()
        {
            return m_graphicsTab != null && m_graphicsTab.gameObject.activeSelf;
        }

        private bool IsTabActive(TabType tabType)
        {
            switch (tabType)
            {
                case TabType.Graphics:
                    return m_graphicsTab != null && m_graphicsTab.gameObject.activeSelf;
                case TabType.Audio:
                    return m_audioTab != null && m_audioTab.gameObject.activeSelf;
                case TabType.Gameplay:
                    return m_gameplayTab != null && m_gameplayTab.gameObject.activeSelf;
                case TabType.Control:
                    return m_controlTab != null && m_controlTab.gameObject.activeSelf;
                default:
                    return false;
            }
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
