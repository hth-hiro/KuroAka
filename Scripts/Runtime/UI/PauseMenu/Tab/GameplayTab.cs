using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class GameplayTab : MonoBehaviour
    {
        private const float k_settingItemVerticalSpacing = 70.0f;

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
        [SerializeField] private string m_useCenterDotLabel = "Center Dot Shape";
        [SerializeField] private string[] m_crosshairTypeLabels;
        [SerializeField] private string[] m_crosshairColorLabels;
        [SerializeField] private string[] m_useCenterDotLabels;
        [SerializeField] private Color[] m_crosshairColorOptions;

        private RectTransform m_crosshairGroupTransform;
        private Vector2 m_crosshairGroupAnchoredPosition;
        private bool m_isInitialized;
        private bool m_hasCreatedUseCenterDotItem;

        private void OnEnable()
        {
            if (App.SettingsManager == null)
            {
                return;
            }

            if (!m_isInitialized)
            {
                CacheCrosshairGroupPosition();
                EnsureUseCenterDotSettingItem();
                BindSettingItems();
                m_isInitialized = true;
            }

            RestoreCrosshairGroupPosition();
            RefreshUIFromSettings();
            ApplyPlayPreview();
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
                m_useCenterDotItem.SetSelectedIndex((int)play.CenterDotShape);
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
                m_useCenterDotItem.Setup(m_useCenterDotLabel, GetUseCenterDotLabels(), (int)play.CenterDotShape, OnUseCenterDotChanged);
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

            PlaySettingsData.CenterDotShapeOption centerDotShape =
                (PlaySettingsData.CenterDotShapeOption)Mathf.Clamp(index, 0, System.Enum.GetValues(typeof(PlaySettingsData.CenterDotShapeOption)).Length - 1);

            App.SettingsManager.SetCenterDotShape(centerDotShape);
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
            int shapeCount = System.Enum.GetValues(typeof(PlaySettingsData.CenterDotShapeOption)).Length;
            if (m_useCenterDotLabels != null && m_useCenterDotLabels.Length == shapeCount)
            {
                return m_useCenterDotLabels;
            }

            string[] fallbackLabels = new string[shapeCount];
            fallbackLabels[(int)PlaySettingsData.CenterDotShapeOption.Circle] = "원";
            fallbackLabels[(int)PlaySettingsData.CenterDotShapeOption.Heart] = "하트";
            fallbackLabels[(int)PlaySettingsData.CenterDotShapeOption.Donut] = "도넛";
            fallbackLabels[(int)PlaySettingsData.CenterDotShapeOption.Square] = "사각형";
            return fallbackLabels;
        }

        private void EnsureUseCenterDotSettingItem()
        {
            if (m_useCenterDotItem != null || m_hasCreatedUseCenterDotItem)
            {
                return;
            }

            if (m_crosshairColorItem == null)
            {
                return;
            }

            CacheCrosshairGroupPosition();

            RectTransform sourceTransform = m_crosshairColorItem.transform as RectTransform;
            if (sourceTransform == null)
            {
                return;
            }

            OptionSettingItemUI useCenterDotItem = Instantiate(m_crosshairColorItem, sourceTransform.parent);
            RectTransform useCenterDotTransform = useCenterDotItem.transform as RectTransform;
            RectTransform settingsContainerTransform = sourceTransform.parent as RectTransform;

            useCenterDotItem.name = "UseCenterDotItem";
            useCenterDotTransform.anchorMin = sourceTransform.anchorMin;
            useCenterDotTransform.anchorMax = sourceTransform.anchorMax;
            useCenterDotTransform.pivot = sourceTransform.pivot;
            useCenterDotTransform.sizeDelta = sourceTransform.sizeDelta;
            useCenterDotTransform.anchoredPosition = sourceTransform.anchoredPosition + new Vector2(0.0f, -k_settingItemVerticalSpacing);
            useCenterDotTransform.localScale = sourceTransform.localScale;
            useCenterDotTransform.SetSiblingIndex(sourceTransform.GetSiblingIndex() + 1);

            if (settingsContainerTransform != null)
            {
                Vector2 sizeDelta = settingsContainerTransform.sizeDelta;
                sizeDelta.y += k_settingItemVerticalSpacing;
                settingsContainerTransform.sizeDelta = sizeDelta;
            }

            RefreshSettingItemLayout(settingsContainerTransform, useCenterDotTransform);
            RestoreCrosshairGroupPosition();

            ShiftSettingItem(m_crosshairThicknessItem, -k_settingItemVerticalSpacing);
            ShiftSettingItem(m_crosshairLengthItem, -k_settingItemVerticalSpacing);
            ShiftSettingItem(m_crosshairOpacityItem, -k_settingItemVerticalSpacing);
            ShiftSettingItem(m_crosshairGapItem, -k_settingItemVerticalSpacing);
            ShiftSettingItem(m_centerDotSizeItem, -k_settingItemVerticalSpacing);
            ShiftSettingItem(m_centerDotOpacityItem, -k_settingItemVerticalSpacing);

            m_useCenterDotItem = useCenterDotItem;
            m_hasCreatedUseCenterDotItem = true;
            RestoreCrosshairGroupPosition();
        }

        private void ShiftSettingItem(MonoBehaviour settingItem, float offsetY)
        {
            if (settingItem == null)
            {
                return;
            }

            RectTransform settingItemTransform = settingItem.transform as RectTransform;
            if (settingItemTransform == null)
            {
                return;
            }

            Vector2 anchoredPosition = settingItemTransform.anchoredPosition;
            anchoredPosition.y += offsetY;
            settingItemTransform.anchoredPosition = anchoredPosition;
        }

        private void RefreshSettingItemLayout(RectTransform settingsContainerTransform, RectTransform useCenterDotTransform)
        {
            Canvas.ForceUpdateCanvases();

            if (useCenterDotTransform != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(useCenterDotTransform);
            }

            if (settingsContainerTransform != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(settingsContainerTransform);
            }
        }

        private void CacheCrosshairGroupPosition()
        {
            if (m_crosshairGroupTransform != null)
            {
                return;
            }

            if (m_crosshairColorItem == null)
            {
                return;
            }

            m_crosshairGroupTransform = m_crosshairColorItem.transform.parent as RectTransform;
            if (m_crosshairGroupTransform == null)
            {
                return;
            }

            m_crosshairGroupAnchoredPosition = m_crosshairGroupTransform.anchoredPosition;
        }

        private void RestoreCrosshairGroupPosition()
        {
            if (m_crosshairGroupTransform == null)
            {
                CacheCrosshairGroupPosition();
            }

            if (m_crosshairGroupTransform == null)
            {
                return;
            }

            m_crosshairGroupTransform.anchoredPosition = m_crosshairGroupAnchoredPosition;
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