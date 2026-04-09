using System;
using TMPro;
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

        [Header("Display Mode")]
        [SerializeField] private Button m_prevDisplayModeButton;
        [SerializeField] private Button m_nextDisplayModeButton;
        [SerializeField] private TextMeshProUGUI m_displayModeValueText;

        [Header("Resolution")]
        [SerializeField] private Button m_prevResolutionButton;
        [SerializeField] private Button m_nextResolutionButton;
        [SerializeField] private TextMeshProUGUI m_resolutionValueText;
        [SerializeField] private ResolutionOption[] m_resolutionOptions;

        [Header("Quality Level")]
        [SerializeField] private Button m_prevQualityLevelButton;
        [SerializeField] private Button m_nextQualityLevelButton;
        [SerializeField] private TextMeshProUGUI m_qualityLevelValueText;

        [Header("VSync")]
        [SerializeField] private Button m_prevVSyncButton;
        [SerializeField] private Button m_nextVSyncButton;
        [SerializeField] private TextMeshProUGUI m_vSyncValueText;

        [Header("Target Frame Rate")]
        [SerializeField] private Button m_prevTargetFrameRateButton;
        [SerializeField] private Button m_nextTargetFrameRateButton;
        [SerializeField] private TextMeshProUGUI m_targetFrameRateValueText;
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

        private bool m_isInitialized;
        private bool m_hasAppliedSnapshot;
        private GraphicsStateSnapshot m_lastAppliedSnapshot;

        private void OnEnable()
        {
            if (SettingsManager.Instance == null)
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
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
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
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null || m_displayModeValueText == null)
            {
                return;
            }

            m_displayModeValueText.text = GetDisplayModeLabel(SettingsManager.Instance.Graphics.FullscreenMode);
        }

        public void RefreshResolution()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null || m_resolutionValueText == null)
            {
                return;
            }

            GraphicsSettingsData graphics = SettingsManager.Instance.Graphics;
            m_resolutionValueText.text = GetResolutionLabel(graphics.ResolutionWidth, graphics.ResolutionHeight);
        }

        public void RefreshQualityLevel()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null || m_qualityLevelValueText == null)
            {
                return;
            }

            int qualityNameCount = QualitySettings.names == null ? 0 : QualitySettings.names.Length;
            int qualityLevel = Mathf.Clamp(SettingsManager.Instance.Graphics.QualityLevel, 0, Mathf.Max(0, qualityNameCount - 1));
            if (qualityNameCount > 0)
            {
                m_qualityLevelValueText.text = QualitySettings.names[qualityLevel];
                return;
            }

            m_qualityLevelValueText.text = qualityLevel.ToString();
        }

        public void RefreshVSync()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null || m_vSyncValueText == null)
            {
                return;
            }

            m_vSyncValueText.text = SettingsManager.Instance.Graphics.VSyncEnabled ? "On" : "Off";
        }

        public void RefreshTargetFrameRate()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null || m_targetFrameRateValueText == null)
            {
                return;
            }

            m_targetFrameRateValueText.text = GetTargetFrameRateLabel(SettingsManager.Instance.Graphics.TargetFrameRate);
        }

        public void OnClickPrevDisplayMode()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return;
            }

            int currentIndex = GetDisplayModeIndex(SettingsManager.Instance.Graphics.FullscreenMode);
            int nextIndex = GetPrevWrappedIndex(currentIndex, m_displayModeOptions.Length);
            FullScreenMode nextMode = m_displayModeOptions[nextIndex];

            SettingsManager.Instance.SetFullscreenMode(nextMode);
            RefreshDisplayMode();
        }

        public void OnClickNextDisplayMode()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return;
            }

            int currentIndex = GetDisplayModeIndex(SettingsManager.Instance.Graphics.FullscreenMode);
            int nextIndex = GetNextWrappedIndex(currentIndex, m_displayModeOptions.Length);
            FullScreenMode nextMode = m_displayModeOptions[nextIndex];

            SettingsManager.Instance.SetFullscreenMode(nextMode);
            RefreshDisplayMode();
        }

        public void OnClickPrevResolution()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return;
            }

            GraphicsSettingsData graphics = SettingsManager.Instance.Graphics;
            int resolutionCount = GetResolutionOptionCount();
            int currentIndex = GetClosestResolutionIndex(graphics.ResolutionWidth, graphics.ResolutionHeight);
            int nextIndex = GetPrevWrappedIndex(currentIndex, resolutionCount);
            Vector2Int nextResolution = GetResolutionOption(nextIndex);

            SettingsManager.Instance.SetResolution(nextResolution.x, nextResolution.y);
            RefreshResolution();
        }

        public void OnClickNextResolution()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return;
            }

            GraphicsSettingsData graphics = SettingsManager.Instance.Graphics;
            int resolutionCount = GetResolutionOptionCount();
            int currentIndex = GetClosestResolutionIndex(graphics.ResolutionWidth, graphics.ResolutionHeight);
            int nextIndex = GetNextWrappedIndex(currentIndex, resolutionCount);
            Vector2Int nextResolution = GetResolutionOption(nextIndex);

            SettingsManager.Instance.SetResolution(nextResolution.x, nextResolution.y);
            RefreshResolution();
        }

        public void OnClickPrevQualityLevel()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return;
            }

            int qualityCount = QualitySettings.names == null || QualitySettings.names.Length == 0 ? 0 : QualitySettings.names.Length;
            int nextIndex = GetPrevWrappedIndex(SettingsManager.Instance.Graphics.QualityLevel, qualityCount);

            SettingsManager.Instance.SetQualityLevel(nextIndex);
            RefreshQualityLevel();
        }

        public void OnClickNextQualityLevel()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return;
            }

            int qualityCount = QualitySettings.names == null || QualitySettings.names.Length == 0 ? 0 : QualitySettings.names.Length;
            int nextIndex = GetNextWrappedIndex(SettingsManager.Instance.Graphics.QualityLevel, qualityCount);

            SettingsManager.Instance.SetQualityLevel(nextIndex);
            RefreshQualityLevel();
        }

        public void OnClickPrevVSync()
        {
            ToggleVSync();
        }

        public void OnClickNextVSync()
        {
            ToggleVSync();
        }

        public void OnClickPrevTargetFrameRate()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null || m_targetFrameRateOptions == null || m_targetFrameRateOptions.Length == 0)
            {
                return;
            }

            int currentIndex = GetTargetFrameRateIndex(SettingsManager.Instance.Graphics.TargetFrameRate);
            int nextIndex = GetPrevWrappedIndex(currentIndex, m_targetFrameRateOptions.Length);
            int targetFrameRate = m_targetFrameRateOptions[nextIndex];

            SettingsManager.Instance.SetTargetFrameRate(targetFrameRate);
            RefreshTargetFrameRate();
        }

        public void OnClickNextTargetFrameRate()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null || m_targetFrameRateOptions == null || m_targetFrameRateOptions.Length == 0)
            {
                return;
            }

            int currentIndex = GetTargetFrameRateIndex(SettingsManager.Instance.Graphics.TargetFrameRate);
            int nextIndex = GetNextWrappedIndex(currentIndex, m_targetFrameRateOptions.Length);
            int targetFrameRate = m_targetFrameRateOptions[nextIndex];

            SettingsManager.Instance.SetTargetFrameRate(targetFrameRate);
            RefreshTargetFrameRate();
        }

        public void OnClickApply()
        {
            ApplyCurrentGraphicsState();
            Refresh();
        }

        public void OnClickReset()
        {
            if (SettingsManager.Instance == null)
            {
                return;
            }

            GraphicsSettingsData defaultGraphics = new GraphicsSettingsData();
            ApplySnapshot(CreateSnapshot(defaultGraphics));
            SettingsManager.Instance.ApplyGraphics();
            SettingsManager.Instance.Save();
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
            BindButton(m_prevDisplayModeButton, OnClickPrevDisplayMode);
            BindButton(m_nextDisplayModeButton, OnClickNextDisplayMode);
            BindButton(m_prevResolutionButton, OnClickPrevResolution);
            BindButton(m_nextResolutionButton, OnClickNextResolution);
            BindButton(m_prevQualityLevelButton, OnClickPrevQualityLevel);
            BindButton(m_nextQualityLevelButton, OnClickNextQualityLevel);
            BindButton(m_prevVSyncButton, OnClickPrevVSync);
            BindButton(m_nextVSyncButton, OnClickNextVSync);
            BindButton(m_prevTargetFrameRateButton, OnClickPrevTargetFrameRate);
            BindButton(m_nextTargetFrameRateButton, OnClickNextTargetFrameRate);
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

        private void ApplyCurrentGraphicsState()
        {
            if (SettingsManager.Instance == null)
            {
                return;
            }

            SettingsManager.Instance.ApplyGraphics();
            SettingsManager.Instance.Save();
            UpdateLastAppliedSnapshot();
        }

        private void RestoreLastAppliedState()
        {
            if (SettingsManager.Instance == null)
            {
                return;
            }

            ApplySnapshot(m_lastAppliedSnapshot);
            SettingsManager.Instance.ApplyGraphics();
            Refresh();
        }

        private void UpdateLastAppliedSnapshot()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return;
            }

            m_lastAppliedSnapshot = CreateSnapshot(SettingsManager.Instance.Graphics);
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
            if (SettingsManager.Instance == null)
            {
                return;
            }

            SettingsManager.Instance.SetFullscreenMode(snapshot.FullscreenMode);
            SettingsManager.Instance.SetResolution(snapshot.ResolutionWidth, snapshot.ResolutionHeight);
            SettingsManager.Instance.SetQualityLevel(snapshot.QualityLevel);
            SettingsManager.Instance.SetVSyncEnabled(snapshot.VSyncEnabled);
            SettingsManager.Instance.SetTargetFrameRate(snapshot.TargetFrameRate);
        }

        private bool HasPendingChanges()
        {
            if (!m_hasAppliedSnapshot || SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return false;
            }

            GraphicsStateSnapshot currentSnapshot = CreateSnapshot(SettingsManager.Instance.Graphics);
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

        private void ToggleVSync()
        {
            if (SettingsManager.Instance == null || SettingsManager.Instance.Graphics == null)
            {
                return;
            }

            bool nextValue = !SettingsManager.Instance.Graphics.VSyncEnabled;
            SettingsManager.Instance.SetVSyncEnabled(nextValue);
            RefreshVSync();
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
            if (HasCustomResolutionOptions())
            {
                ResolutionOption resolutionOption = m_resolutionOptions[index];
                return new Vector2Int(resolutionOption.Width, resolutionOption.Height);
            }

            return m_defaultResolutionOptions[index];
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

        private int GetPrevWrappedIndex(int currentIndex, int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            return (currentIndex - 1 + count) % count;
        }

        private int GetNextWrappedIndex(int currentIndex, int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            return (currentIndex + 1) % count;
        }
    }
}
