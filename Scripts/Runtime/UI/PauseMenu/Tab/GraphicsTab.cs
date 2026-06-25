using System;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class GraphicsTab : MonoBehaviour
    {
        [Serializable]
        private class ResolutionOption
        {
            [SerializeField] private int m_width;
            [SerializeField] private int m_height;

            public int Width
            {
                get { return m_width; }
            }

            public int Height
            {
                get { return m_height; }
            }

            public bool IsValid()
            {
                return m_width > 0 && m_height > 0;
            }
        }

        private struct GraphicsStateSnapshot
        {
            public int ResolutionWidth;
            public int ResolutionHeight;
            public FullScreenMode FullscreenMode;
            public int QualityLevel;
            public bool VSyncEnabled;
            public int TargetFrameRate;
        }

        [Header("Option Items")]
        [SerializeField] private OptionSettingItemUI m_displayModeItem;
        [SerializeField] private OptionSettingItemUI m_resolutionItem;
        [SerializeField] private OptionSettingItemUI m_qualityLevelItem;
        [SerializeField] private OptionSettingItemUI m_vSyncItem;
        [SerializeField] private OptionSettingItemUI m_targetFrameRateItem;

        [Header("Labels")]
        [SerializeField] private string m_displayModeLabel = "Display Mode";
        [SerializeField] private string m_resolutionLabel = "Resolution";
        [SerializeField] private string m_qualityLevelLabel = "Quality Level";
        [SerializeField] private string m_vSyncLabel = "VSync";
        [SerializeField] private string m_targetFrameRateLabel = "Target Frame Rate";

        [Header("Resolution")]
        [SerializeField] private ResolutionOption[] m_resolutionOptions;

        [Header("Target Frame Rate")]
        [SerializeField] private int[] m_targetFrameRateOptions = { 30, 60, 120, -1 };

        [Header("Actions")]
        [SerializeField] private Button m_applyButton;
        [SerializeField] private Button m_resetButton;

        private readonly FullScreenMode[] m_displayModeOptions =
        {
            FullScreenMode.Windowed,
            FullScreenMode.FullScreenWindow,
            FullScreenMode.ExclusiveFullScreen,
        };

        private readonly Vector2Int[] m_defaultResolutionOptions =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
        };

        private readonly string[] m_vSyncLabels =
        {
            "Off",
            "On",
        };

        private bool m_isInitialized;
        private bool m_hasAppliedSnapshot;
        private GraphicsStateSnapshot m_lastAppliedSnapshot;

        private void OnEnable()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            if (!m_isInitialized)
            {
                Initialize();
                m_isInitialized = true;
            }

            if (!m_hasAppliedSnapshot || !HasPendingChanges())
            {
                UpdateLastAppliedSnapshot();
            }

            Refresh();
        }

        public void Refresh()
        {
            if (App.SettingsManager == null || App.SettingsManager.Graphics == null)
            {
                return;
            }

            RefreshDisplayMode();
            RefreshResolution();
            RefreshQualityLevel();
            RefreshVSync();
            RefreshTargetFrameRate();
        }

        public void RefreshDisplayMode()
        {
            if (App.SettingsManager == null || App.SettingsManager.Graphics == null || m_displayModeItem == null)
            {
                return;
            }

            m_displayModeItem.Setup(
                m_displayModeLabel,
                GetDisplayModeLabels(),
                GetDisplayModeIndex(App.SettingsManager.Graphics.FullscreenMode),
                OnDisplayModeChanged);
        }

        public void RefreshResolution()
        {
            if (App.SettingsManager == null || App.SettingsManager.Graphics == null || m_resolutionItem == null)
            {
                return;
            }

            GraphicsSettingsData graphics = App.SettingsManager.Graphics;
            bool useDisplayResolution = UsesDisplayResolution(graphics.FullscreenMode);
            string displayResolutionOverride = useDisplayResolution ? GetDisplayResolutionLabel() : string.Empty;

            m_resolutionItem.Setup(
                m_resolutionLabel,
                GetResolutionLabels(),
                GetClosestResolutionIndex(graphics.ResolutionWidth, graphics.ResolutionHeight),
                OnResolutionChanged);
            m_resolutionItem.SetInteractable(!useDisplayResolution);
            m_resolutionItem.SetValueTextOverride(displayResolutionOverride);
        }

        public void RefreshQualityLevel()
        {
            if (App.SettingsManager == null || App.SettingsManager.Graphics == null || m_qualityLevelItem == null)
            {
                return;
            }

            string[] qualityOptions = GetQualityLevelLabels();
            int qualityCount = qualityOptions == null ? 0 : qualityOptions.Length;
            int qualityLevel = Mathf.Clamp(App.SettingsManager.Graphics.QualityLevel, 0, Mathf.Max(0, qualityCount - 1));

            m_qualityLevelItem.Setup(
                m_qualityLevelLabel,
                qualityOptions,
                qualityLevel,
                OnQualityLevelChanged);
        }

        public void RefreshVSync()
        {
            if (App.SettingsManager == null || App.SettingsManager.Graphics == null || m_vSyncItem == null)
            {
                return;
            }

            int selectedIndex = App.SettingsManager.Graphics.VSyncEnabled ? 1 : 0;
            m_vSyncItem.Setup(m_vSyncLabel, m_vSyncLabels, selectedIndex, OnVSyncChanged);
        }

        public void RefreshTargetFrameRate()
        {
            if (App.SettingsManager == null || App.SettingsManager.Graphics == null || m_targetFrameRateItem == null)
            {
                return;
            }

            m_targetFrameRateItem.Setup(
                m_targetFrameRateLabel,
                GetTargetFrameRateLabels(),
                GetTargetFrameRateIndex(App.SettingsManager.Graphics.TargetFrameRate),
                OnTargetFrameRateChanged);
        }

        public void OnClickApply()
        {
            ApplyCurrentGraphicsState();
            Refresh();
        }

        public void OnClickReset()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            GraphicsSettingsData defaultGraphics = new GraphicsSettingsData();
            ApplySnapshot(CreateSnapshot(defaultGraphics));
            App.SettingsManager.ApplyGraphics();
            App.SettingsManager.Save();
            UpdateLastAppliedSnapshot();
            Refresh();
        }

        public void RequestClose(ConfirmPopup confirmPopup, Action onClosed)
        {
            if (!HasPendingChanges())
            {
                onClosed?.Invoke();
                return;
            }

            if (confirmPopup == null)
            {
                RestoreLastAppliedState();
                onClosed?.Invoke();
                return;
            }

            confirmPopup.Show(
                "적용되지 않은 그래픽 설정 변경사항이 있습니다.",
                () =>
                {
                    ApplyCurrentGraphicsState();
                    onClosed?.Invoke();
                },
                () =>
                {
                    RestoreLastAppliedState();
                    onClosed?.Invoke();
                },
                "적용",
                "되돌리기");
        }

        private void Initialize()
        {
            BindButton(m_applyButton, OnClickApply);
            BindButton(m_resetButton, OnClickReset);
        }

        private void BindButton(Button button, UnityEngine.Events.UnityAction callback)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveListener(callback);
            button.onClick.AddListener(callback);
        }

        private void OnDisplayModeChanged(int selectedIndex)
        {
            if (App.SettingsManager == null || selectedIndex < 0 || selectedIndex >= m_displayModeOptions.Length)
            {
                return;
            }

            App.SettingsManager.SetFullscreenMode(m_displayModeOptions[selectedIndex]);
            Refresh();
        }

        private void OnResolutionChanged(int selectedIndex)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            if (UsesDisplayResolution(App.SettingsManager.Graphics.FullscreenMode))
            {
                RefreshResolution();
                return;
            }

            Vector2Int resolution = GetResolutionOption(selectedIndex);
            App.SettingsManager.SetResolution(resolution.x, resolution.y);
            RefreshResolution();
        }

        private void OnQualityLevelChanged(int selectedIndex)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetQualityLevel(selectedIndex);
            RefreshQualityLevel();
        }

        private void OnVSyncChanged(int selectedIndex)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetVSyncEnabled(selectedIndex > 0);
            RefreshVSync();
        }

        private void OnTargetFrameRateChanged(int selectedIndex)
        {
            if (App.SettingsManager == null || m_targetFrameRateOptions == null || selectedIndex < 0 || selectedIndex >= m_targetFrameRateOptions.Length)
            {
                return;
            }

            App.SettingsManager.SetTargetFrameRate(m_targetFrameRateOptions[selectedIndex]);
            RefreshTargetFrameRate();
        }

        private void ApplyCurrentGraphicsState()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.ApplyGraphics();
            App.SettingsManager.Save();
            UpdateLastAppliedSnapshot();
        }

        private void RestoreLastAppliedState()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            ApplySnapshot(m_lastAppliedSnapshot);
            App.SettingsManager.ApplyGraphics();
            Refresh();
        }

        private void UpdateLastAppliedSnapshot()
        {
            if (App.SettingsManager == null || App.SettingsManager.Graphics == null)
            {
                return;
            }

            m_lastAppliedSnapshot = CreateSnapshot(App.SettingsManager.Graphics);
            m_hasAppliedSnapshot = true;
        }

        private GraphicsStateSnapshot CreateSnapshot(GraphicsSettingsData graphics)
        {
            GraphicsStateSnapshot snapshot = new GraphicsStateSnapshot
            {
                ResolutionWidth = graphics.ResolutionWidth,
                ResolutionHeight = graphics.ResolutionHeight,
                FullscreenMode = graphics.FullscreenMode,
                QualityLevel = graphics.QualityLevel,
                VSyncEnabled = graphics.VSyncEnabled,
                TargetFrameRate = graphics.TargetFrameRate,
            };

            return snapshot;
        }

        private void ApplySnapshot(GraphicsStateSnapshot snapshot)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetFullscreenMode(snapshot.FullscreenMode);
            App.SettingsManager.SetResolution(snapshot.ResolutionWidth, snapshot.ResolutionHeight);
            App.SettingsManager.SetQualityLevel(snapshot.QualityLevel);
            App.SettingsManager.SetVSyncEnabled(snapshot.VSyncEnabled);
            App.SettingsManager.SetTargetFrameRate(snapshot.TargetFrameRate);
        }

        private bool HasPendingChanges()
        {
            if (!m_hasAppliedSnapshot || App.SettingsManager == null || App.SettingsManager.Graphics == null)
            {
                return false;
            }

            GraphicsStateSnapshot currentSnapshot = CreateSnapshot(App.SettingsManager.Graphics);
            return !AreSnapshotsEqual(currentSnapshot, m_lastAppliedSnapshot);
        }

        private bool AreSnapshotsEqual(GraphicsStateSnapshot left, GraphicsStateSnapshot right)
        {
            return left.ResolutionWidth == right.ResolutionWidth
                && left.ResolutionHeight == right.ResolutionHeight
                && left.FullscreenMode == right.FullscreenMode
                && left.QualityLevel == right.QualityLevel
                && left.VSyncEnabled == right.VSyncEnabled
                && left.TargetFrameRate == right.TargetFrameRate;
        }

        private string[] GetDisplayModeLabels()
        {
            string[] labels = new string[m_displayModeOptions.Length];
            for (int i = 0; i < m_displayModeOptions.Length; i++)
            {
                labels[i] = GetDisplayModeLabel(m_displayModeOptions[i]);
            }

            return labels;
        }

        private string[] GetResolutionLabels()
        {
            int optionCount = GetResolutionOptionCount();
            string[] labels = new string[optionCount];
            for (int i = 0; i < optionCount; i++)
            {
                Vector2Int resolution = GetResolutionOption(i);
                labels[i] = GetResolutionLabel(resolution.x, resolution.y);
            }

            return labels;
        }

        private string[] GetQualityLevelLabels()
        {
            string[] qualityNames = QualitySettings.names;
            if (qualityNames == null || qualityNames.Length == 0)
            {
                return Array.Empty<string>();
            }

            return qualityNames;
        }

        private string[] GetTargetFrameRateLabels()
        {
            if (m_targetFrameRateOptions == null || m_targetFrameRateOptions.Length == 0)
            {
                return Array.Empty<string>();
            }

            string[] labels = new string[m_targetFrameRateOptions.Length];
            for (int i = 0; i < m_targetFrameRateOptions.Length; i++)
            {
                labels[i] = GetTargetFrameRateLabel(m_targetFrameRateOptions[i]);
            }

            return labels;
        }

        private string GetDisplayModeLabel(FullScreenMode fullScreenMode)
        {
            switch (fullScreenMode)
            {
                case FullScreenMode.Windowed:
                    return "창 모드";
                case FullScreenMode.ExclusiveFullScreen:
                    return "전체화면";
                case FullScreenMode.FullScreenWindow:
                case FullScreenMode.MaximizedWindow:
                    return "테두리 없는 창모드";
                default:
                    return fullScreenMode.ToString();
            }
        }

        private string GetResolutionLabel(int width, int height)
        {
            return $"{width} x {height}";
        }

        private string GetDisplayResolutionLabel()
        {
            if (App.SettingsManager != null)
            {
                Vector2Int nativeResolution = App.SettingsManager.GetPrimaryDisplayNativeResolution();
                if (nativeResolution.x > 0 && nativeResolution.y > 0)
                {
                    return GetResolutionLabel(nativeResolution.x, nativeResolution.y);
                }
            }

            Resolution currentResolution = Screen.currentResolution;
            if (currentResolution.width > 0 && currentResolution.height > 0)
            {
                return GetResolutionLabel(currentResolution.width, currentResolution.height);
            }

            GraphicsSettingsData graphics = App.SettingsManager.Graphics;
            return GetResolutionLabel(graphics.ResolutionWidth, graphics.ResolutionHeight);
        }

        private string GetTargetFrameRateLabel(int targetFrameRate)
        {
            if (targetFrameRate < 0)
            {
                return "Unlimited";
            }

            return targetFrameRate.ToString();
        }

        private int GetDisplayModeIndex(FullScreenMode currentMode)
        {
            for (int i = 0; i < m_displayModeOptions.Length; i++)
            {
                if (m_displayModeOptions[i] == currentMode)
                {
                    return i;
                }
            }

            if (currentMode == FullScreenMode.MaximizedWindow)
            {
                return 1;
            }

            return 0;
        }

        private int GetResolutionOptionCount()
        {
            if (HasCustomResolutionOptions())
            {
                return m_resolutionOptions.Length;
            }

            return m_defaultResolutionOptions.Length;
        }

        private Vector2Int GetResolutionOption(int index)
        {
            int optionCount = GetResolutionOptionCount();
            if (optionCount <= 0)
            {
                return Vector2Int.zero;
            }

            int safeIndex = Mathf.Clamp(index, 0, optionCount - 1);
            if (HasCustomResolutionOptions())
            {
                ResolutionOption resolutionOption = m_resolutionOptions[safeIndex];
                return new Vector2Int(resolutionOption.Width, resolutionOption.Height);
            }

            return m_defaultResolutionOptions[safeIndex];
        }

        private bool HasCustomResolutionOptions()
        {
            if (m_resolutionOptions == null || m_resolutionOptions.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < m_resolutionOptions.Length; i++)
            {
                if (m_resolutionOptions[i] == null || !m_resolutionOptions[i].IsValid())
                {
                    return false;
                }
            }

            return true;
        }

        private int GetClosestResolutionIndex(int width, int height)
        {
            int optionCount = GetResolutionOptionCount();
            if (optionCount <= 0)
            {
                return 0;
            }

            int closestIndex = 0;
            int closestDistance = int.MaxValue;

            for (int i = 0; i < optionCount; i++)
            {
                Vector2Int resolutionOption = GetResolutionOption(i);
                int distance = Mathf.Abs(resolutionOption.x - width) + Mathf.Abs(resolutionOption.y - height);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestIndex = i;
                }
            }

            return closestIndex;
        }

        private int GetTargetFrameRateIndex(int targetFrameRate)
        {
            if (m_targetFrameRateOptions == null || m_targetFrameRateOptions.Length == 0)
            {
                return 0;
            }

            for (int i = 0; i < m_targetFrameRateOptions.Length; i++)
            {
                if (m_targetFrameRateOptions[i] == targetFrameRate)
                {
                    return i;
                }
            }

            return 0;
        }

        private bool UsesDisplayResolution(FullScreenMode fullScreenMode)
        {
            return fullScreenMode == FullScreenMode.FullScreenWindow
                || fullScreenMode == FullScreenMode.MaximizedWindow;
        }
    }
}