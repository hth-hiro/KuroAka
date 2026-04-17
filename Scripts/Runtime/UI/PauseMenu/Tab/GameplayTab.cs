using UnityEngine;

namespace KuroAka
{
    public class GameplayTab : MonoBehaviour
    {
        [Header("Numeric Items")]
        [SerializeField] private NumericSettingItemUI m_sensitivityItem;
        [SerializeField] private NumericSettingItemUI m_crosshairThicknessItem;
        [SerializeField] private NumericSettingItemUI m_crosshairLengthItem;
        [SerializeField] private NumericSettingItemUI m_crosshairOpacityItem;
        [SerializeField] private NumericSettingItemUI m_crosshairGapItem;
        [SerializeField] private NumericSettingItemUI m_centerDotSizeItem;
        [SerializeField] private NumericSettingItemUI m_centerDotOpacityItem;

        [Header("Option Items")]
        [SerializeField] private OptionSettingItemUI m_crosshairTypeItem;
        [SerializeField] private OptionSettingItemUI m_crosshairColorItem;
        [SerializeField] private OptionSettingItemUI m_useCenterDotItem;
        [SerializeField] private string m_crosshairTypeLabel = "Crosshair Type";
        [SerializeField] private string m_crosshairColorLabel = "Crosshair Color";
        [SerializeField] private string m_useCenterDotLabel = "Center Dot";
        [SerializeField] private string[] m_crosshairTypeLabels;
        [SerializeField] private string[] m_crosshairColorLabels;
        [SerializeField] private string[] m_useCenterDotLabels;
        [SerializeField] private Color[] m_crosshairColorOptions;

        private bool m_isInitialized;

        private void OnEnable()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            if (!m_isInitialized)
            {
                BindSettingItems();
                m_isInitialized = true;
            }

            RefreshUIFromSettings();
        }

        public void RefreshUIFromSettings()
        {
            if (App.SettingsManager == null || App.SettingsManager.Play == null)
            {
                return;
            }

            PlaySettingsData play = App.SettingsManager.Play;

            if (m_sensitivityItem != null)
            {
                m_sensitivityItem.RefreshValue(play.MouseSensitivity);
            }

            if (m_crosshairThicknessItem != null)
            {
                m_crosshairThicknessItem.RefreshValue(play.CrosshairThickness);
            }

            if (m_crosshairLengthItem != null)
            {
                m_crosshairLengthItem.RefreshValue(play.CrosshairLength);
            }

            if (m_crosshairOpacityItem != null)
            {
                m_crosshairOpacityItem.RefreshValue(play.CrosshairOpacity);
            }

            if (m_crosshairGapItem != null)
            {
                m_crosshairGapItem.RefreshValue(play.CrosshairGap);
            }

            if (m_centerDotSizeItem != null)
            {
                m_centerDotSizeItem.RefreshValue(play.CenterDotSize);
            }

            if (m_centerDotOpacityItem != null)
            {
                m_centerDotOpacityItem.RefreshValue(play.CenterDotOpacity);
            }

            if (m_crosshairTypeItem != null)
            {
                m_crosshairTypeItem.SetSelectedIndex((int)play.CrosshairType);
            }

            if (m_crosshairColorItem != null)
            {
                m_crosshairColorItem.SetSelectedIndex(GetClosestCrosshairColorIndex(play.CrosshairColor));
            }

            if (m_useCenterDotItem != null)
            {
                m_useCenterDotItem.SetSelectedIndex(play.UseCenterDot ? 1 : 0);
            }
        }

        private void BindSettingItems()
        {
            if (App.SettingsManager == null || App.SettingsManager.Play == null)
            {
                return;
            }

            PlaySettingsData play = App.SettingsManager.Play;

            if (m_sensitivityItem != null)
            {
                m_sensitivityItem.Initialize(play.MouseSensitivity, OnSensitivityCommitted);
            }

            if (m_crosshairThicknessItem != null)
            {
                m_crosshairThicknessItem.Initialize(play.CrosshairThickness, OnCrosshairThicknessCommitted);
            }

            if (m_crosshairLengthItem != null)
            {
                m_crosshairLengthItem.Initialize(play.CrosshairLength, OnCrosshairLengthCommitted);
            }

            if (m_crosshairOpacityItem != null)
            {
                m_crosshairOpacityItem.Initialize(play.CrosshairOpacity, OnCrosshairOpacityCommitted);
            }

            if (m_crosshairGapItem != null)
            {
                m_crosshairGapItem.Initialize(play.CrosshairGap, OnCrosshairGapCommitted);
            }

            if (m_centerDotSizeItem != null)
            {
                m_centerDotSizeItem.Initialize(play.CenterDotSize, OnCenterDotSizeCommitted);
            }

            if (m_centerDotOpacityItem != null)
            {
                m_centerDotOpacityItem.Initialize(play.CenterDotOpacity, OnCenterDotOpacityCommitted);
            }

            if (m_crosshairTypeItem != null)
            {
                string[] crosshairTypeOptions = GetCrosshairTypeLabels();
                m_crosshairTypeItem.Setup(m_crosshairTypeLabel, crosshairTypeOptions, (int)play.CrosshairType, OnCrosshairTypeChanged);
            }

            if (m_crosshairColorItem != null)
            {
                string[] crosshairColorOptions = GetCrosshairColorLabels();
                int selectedIndex = GetClosestCrosshairColorIndex(play.CrosshairColor);
                m_crosshairColorItem.Setup(m_crosshairColorLabel, crosshairColorOptions, selectedIndex, OnCrosshairColorChanged);
            }

            if (m_useCenterDotItem != null)
            {
                m_useCenterDotItem.Setup(m_useCenterDotLabel, GetUseCenterDotLabels(), play.UseCenterDot ? 1 : 0, OnUseCenterDotChanged);
            }
        }

        private void OnSensitivityCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetMouseSensitivity(value);
            ApplyPlayPreview();
        }

        private void OnCrosshairThicknessCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetCrosshairThickness(value);
            ApplyPlayPreview();
        }

        private void OnCrosshairLengthCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetCrosshairLength(value);
            ApplyPlayPreview();
        }

        private void OnCrosshairOpacityCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetCrosshairOpacity(value);
            ApplyPlayPreview();
        }

        private void OnCrosshairGapCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetCrosshairGap(value);
            ApplyPlayPreview();
        }

        private void OnCenterDotSizeCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetCenterDotSize(value);
            ApplyPlayPreview();
        }

        private void OnCenterDotOpacityCommitted(float value)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.SetCenterDotOpacity(value);
            ApplyPlayPreview();
        }

        private void OnCrosshairTypeChanged(int index)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            PlaySettingsData.CrosshairTypeOption crosshairType = (PlaySettingsData.CrosshairTypeOption)Mathf.Clamp(index, 0, System.Enum.GetValues(typeof(PlaySettingsData.CrosshairTypeOption)).Length - 1);
            App.SettingsManager.SetCrosshairType(crosshairType);
            ApplyPlayPreview();
        }

        private void OnCrosshairColorChanged(int index)
        {
            if (App.SettingsManager == null || m_crosshairColorOptions == null || m_crosshairColorOptions.Length == 0)
            {
                return;
            }

            int safeIndex = Mathf.Clamp(index, 0, m_crosshairColorOptions.Length - 1);
            App.SettingsManager.SetCrosshairColor(m_crosshairColorOptions[safeIndex]);
            ApplyPlayPreview();
        }

        private void OnUseCenterDotChanged(int index)
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            bool useCenterDot = index > 0;
            App.SettingsManager.SetUseCenterDot(useCenterDot);
            ApplyPlayPreview();
        }

        private void ApplyPlayPreview()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            App.SettingsManager.ApplyPlay();
        }

        private string[] GetCrosshairTypeLabels()
        {
            int typeCount = System.Enum.GetValues(typeof(PlaySettingsData.CrosshairTypeOption)).Length;
            if (m_crosshairTypeLabels != null && m_crosshairTypeLabels.Length == typeCount)
            {
                return m_crosshairTypeLabels;
            }

            string[] fallbackLabels = new string[typeCount];
            for (int i = 0; i < typeCount; i++)
            {
                fallbackLabels[i] = ((PlaySettingsData.CrosshairTypeOption)i).ToString();
            }

            return fallbackLabels;
        }

        private string[] GetCrosshairColorLabels()
        {
            if (m_crosshairColorLabels != null && m_crosshairColorOptions != null && m_crosshairColorLabels.Length == m_crosshairColorOptions.Length)
            {
                return m_crosshairColorLabels;
            }

            int colorCount = m_crosshairColorOptions == null ? 0 : m_crosshairColorOptions.Length;
            string[] fallbackLabels = new string[colorCount];
            for (int i = 0; i < colorCount; i++)
            {
                Color color = m_crosshairColorOptions[i];
                fallbackLabels[i] = $"RGB({Mathf.RoundToInt(color.r * 255f)}, {Mathf.RoundToInt(color.g * 255f)}, {Mathf.RoundToInt(color.b * 255f)})";
            }

            return fallbackLabels;
        }

        private string[] GetUseCenterDotLabels()
        {
            if (m_useCenterDotLabels != null && m_useCenterDotLabels.Length == 2)
            {
                return m_useCenterDotLabels;
            }

            return new string[]
            {
                "Off",
                "On",
            };
        }

        private int GetClosestCrosshairColorIndex(Color targetColor)
        {
            if (m_crosshairColorOptions == null || m_crosshairColorOptions.Length == 0)
            {
                return 0;
            }

            int closestIndex = 0;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < m_crosshairColorOptions.Length; i++)
            {
                float distance = Vector4.Distance(m_crosshairColorOptions[i], targetColor);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestIndex = i;
                }
            }

            return closestIndex;
        }
    }
}
