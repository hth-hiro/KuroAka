using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KuroAka
{
    public class WeaponUpgradePanel : MonoBehaviour
    {
        public enum WeaponUpgradeOptionType
        {
            Attack,
            LifeSteal,
            ReloadSpeed,
        }

        [Serializable]
        private class ColorOptionItem
        {
            [SerializeField] private Button m_button;
            [SerializeField] private Graphic m_highlightTarget;
            [SerializeField] private GameObject m_selectedStateObject;
            [SerializeField] private GameObject m_lockedStateObject;
            [SerializeField] private bool m_isUnlocked = true;
            [SerializeField] private int m_selectedUpgradeOptionIndex = -1;
            [SerializeField] private int m_currentUpgradeLevel;
            [SerializeField] private int m_maxUpgradeLevel = 1;

            public Button Button => m_button;
            public Graphic HighlightTarget => m_highlightTarget;
            public GameObject SelectedStateObject => m_selectedStateObject;
            public GameObject LockedStateObject => m_lockedStateObject;
            public bool IsUnlocked => m_isUnlocked;
            public int SelectedUpgradeOptionIndex => m_selectedUpgradeOptionIndex;
            public int CurrentUpgradeLevel => m_currentUpgradeLevel;
            public int MaxUpgradeLevel => m_maxUpgradeLevel;

            public void SetUnlocked(bool isUnlocked)
            {
                m_isUnlocked = isUnlocked;
            }

            public void SetSelectedUpgradeOptionIndex(int selectedUpgradeOptionIndex)
            {
                m_selectedUpgradeOptionIndex = selectedUpgradeOptionIndex;
            }

            public void SetUpgradeLevel(int currentUpgradeLevel, int maxUpgradeLevel)
            {
                m_maxUpgradeLevel = Mathf.Max(0, maxUpgradeLevel);
                m_currentUpgradeLevel = Mathf.Clamp(currentUpgradeLevel, 0, m_maxUpgradeLevel);
            }
        }

        [Serializable]
        private class UpgradeOptionItem
        {
            [SerializeField] private Button m_button;
            [SerializeField] private Graphic m_highlightTarget;
            [SerializeField] private GameObject m_selectedStateObject;
            [SerializeField] private WeaponUpgradeOptionType m_optionType;
            [SerializeField] private string m_modifierText;
            [SerializeField] private string m_descriptionPrefixText;
            [SerializeField] private string m_descriptionSuffixText;
            [SerializeField] private Color m_themeColor = Color.white;
            [SerializeField] private float[] m_levelIncreaseValues;
            [SerializeField] private int[] m_levelCostAmounts;
            [SerializeField] private UpgradeOptionState m_state;

            public Button Button => m_button;
            public Graphic HighlightTarget => m_highlightTarget;
            public GameObject SelectedStateObject => m_selectedStateObject;
            public WeaponUpgradeOptionType OptionType => m_optionType;
            public string ModifierText => m_modifierText;
            public string DescriptionPrefixText => m_descriptionPrefixText;
            public string DescriptionSuffixText => m_descriptionSuffixText;
            public Color ThemeColor => m_themeColor;
            public float[] LevelIncreaseValues => m_levelIncreaseValues;
            public int[] LevelCostAmounts => m_levelCostAmounts;
            public UpgradeOptionState State => m_state;
        }

        [Serializable]
        private class UpgradeOptionState
        {
            [SerializeField] private int m_currentUpgradeLevel;
            [SerializeField] private int m_maxUpgradeLevel;
            [SerializeField] private int m_appliedColorSlotIndex;

            public int CurrentUpgradeLevel => m_currentUpgradeLevel;
            public int MaxUpgradeLevel => m_maxUpgradeLevel;
            public int AppliedColorSlotIndex => m_appliedColorSlotIndex;

            public void SetUpgradeLevel(int currentLevel, int maxLevel)
            {
                m_maxUpgradeLevel = Mathf.Max(0, maxLevel);
                m_currentUpgradeLevel = Mathf.Clamp(currentLevel, 0, m_maxUpgradeLevel);
            }

            public void SetAppliedColorSlotIndex(int index)
            {
                m_appliedColorSlotIndex = index;
            }
        }

        [Serializable]
        private class StatDisplayItem
        {
            [SerializeField] private TextMeshProUGUI m_baseValueText;
            [SerializeField] private TextMeshProUGUI m_bonusValueText;
            [SerializeField] private float m_initialBaseValue;
            [SerializeField] private string m_valueFormat = "0.##";
            [SerializeField] private string m_bonusPrefix = "+";

            public TextMeshProUGUI BaseValueText => m_baseValueText;
            public TextMeshProUGUI BonusValueText => m_bonusValueText;
            public float InitialBaseValue => m_initialBaseValue;
            public string ValueFormat => string.IsNullOrWhiteSpace(m_valueFormat) ? "0.##" : m_valueFormat;
            public string BonusPrefix => m_bonusPrefix;
        }

        private struct UpgradePopupResult
        {
            private bool m_isValid;
            private WeaponUpgradeOptionType m_optionType;
            private float m_baseValueBeforeUpgrade;
            private float m_increaseValueApplied;

            public UpgradePopupResult(WeaponUpgradeOptionType optionType, float baseValueBeforeUpgrade, float increaseValueApplied)
            {
                m_isValid = true;
                m_optionType = optionType;
                m_baseValueBeforeUpgrade = baseValueBeforeUpgrade;
                m_increaseValueApplied = increaseValueApplied;
            }

            public bool IsValid => m_isValid;
            public WeaponUpgradeOptionType OptionType => m_optionType;
            public float BaseValueBeforeUpgrade => m_baseValueBeforeUpgrade;
            public float IncreaseValueApplied => m_increaseValueApplied;
        }

        private const int k_defaultColorSlotIndex = 0;
        private const int k_noSelectionIndex = -1;
        private static readonly float[] s_emptyLevelIncreaseValues = Array.Empty<float>();
        private static readonly int[] s_emptyLevelCostAmounts = Array.Empty<int>();

        [Header("Weapon Text")]
        [SerializeField] private TextMeshProUGUI m_weaponModifierText;
        [SerializeField] private TextMeshProUGUI m_upgradeTitleText;
        [SerializeField] private TextMeshProUGUI m_upgradeDescriptionText;

        [Header("Level Info")]
        [SerializeField] private TextMeshProUGUI m_upgradeLevelText;
        [SerializeField] private ColorOptionItem[] m_colorOptionItems;
        [SerializeField] private UpgradeOptionItem[] m_upgradeOptionItems;

        [Header("Colors")]
        [SerializeField] private Color m_attackUpgradeActiveColor = Color.white;
        [SerializeField] private Color m_attackUpgradeInactiveColor = Color.gray;
        [SerializeField] private Color m_unselectedUpgradeOptionColor = Color.white;

        [Header("Theme Visuals")]
        [SerializeField] private Graphic m_weaponEffectGraphic;

        [Header("Currency & Status")]
        [SerializeField] private TextMeshProUGUI m_selectedUpgradeCostText;
        [SerializeField] private TextMeshProUGUI m_ownedCurrencyAmountText;
        [SerializeField] private int m_previewOwnedWeaponUpgradeCurrency;

        [Header("Control")]
        [SerializeField] private Button m_applyButton;

        [Header("Progress Display")]
        [SerializeField] private Slider m_upgradeLevelSlider;
        [SerializeField] private Graphic m_upgradeLevelFillGraphic;

        [Header("Stat Display Items")]
        [SerializeField] private StatDisplayItem m_attackStatDisplay;
        [SerializeField] private StatDisplayItem m_lifeStealStatDisplay;
        [SerializeField] private StatDisplayItem m_reloadSpeedStatDisplay;

        [Header("Upgrade Result")]
        [SerializeField] private GameObject m_firstUpgradePopupObject;
        [SerializeField] private GameObject m_secondUpgradePopupObject;
        [SerializeField] private TextMeshProUGUI m_secondUpgradePopupBaseValueText;
        [SerializeField] private TextMeshProUGUI m_secondUpgradePopupBonusValueText;

        [Header("Settings")]
        [SerializeField] private int m_defaultUpgradeOptionIndex = 0;
        [SerializeField] private float m_upgradeHoldDuration = 0.5f;
        [SerializeField] private float m_secondPopupDelay = 0.3f;
        [SerializeField] private bool m_shouldAutoHidePopup = true;
        [SerializeField] private float m_popupAutoHideDelay = 0.5f;

        private int m_selectedColorIndex = k_defaultColorSlotIndex;
        private int m_selectedUpgradeOptionIndex = -1;
        private float m_currentUpgradeHoldTime = 0.0f;

        private Color m_defaultUpgradeTitleColor;
        private Color m_defaultUpgradeDescriptionColor;
        private UpgradePopupResult m_latestUpgradePopupResult;
        private Coroutine m_upgradePopupCoroutine;

        private UnityAction[] m_colorButtonClickActions;
        private UnityAction[] m_upgradeOptionClickActions;
        private UnityAction[] m_futurePopupClickActions;

        private void Awake()
        {
            CacheDefaultTextColors();
            EnsureColorSlotDefaults();
        }

        private void OnEnable()
        {
            HideUpgradePopups();
            BindButtons();
            ApplyPreviewOwnedWeaponUpgradeCurrency();
            ApplySavedStateToOptions();
            EnsureSelectedUpgradeOption();
            EnsureSelectedColorSlot();
            RefreshView();
        }

        private void OnDisable()
        {
            UnbindButtons();
            ResetUpgradeHold();
            CancelUpgradePopupCoroutine();
            HideUpgradePopups();
        }

        private void Update()
        {
            HandleDebugResetHotkey();
            HandleUpgradeHold();
        }

        public void SetColorSlotUnlocked(int colorSlotIndex, bool isUnlocked)
        {
            ColorOptionItem colorOptionItem = GetColorOptionItem(colorSlotIndex);
            if (colorOptionItem == null)
            {
                return;
            }

            colorOptionItem.SetUnlocked(isUnlocked);
            RefreshColorSlotUnlockStates();
        }

        public void SetColorSlotLevel(int colorSlotIndex, int currentLevel, int maxLevel)
        {
            ColorOptionItem colorOptionItem = GetColorOptionItem(colorSlotIndex);
            if (colorOptionItem == null)
            {
                return;
            }

            colorOptionItem.SetUpgradeLevel(currentLevel, maxLevel);
            RefreshView();
        }

        public void SetColorSlotOption(int colorSlotIndex, int upgradeOptionIndex)
        {
            ColorOptionItem colorOptionItem = GetColorOptionItem(colorSlotIndex);
            if (colorOptionItem == null)
            {
                return;
            }

            colorOptionItem.SetSelectedUpgradeOptionIndex(GetValidIndex(upgradeOptionIndex, m_upgradeOptionItems.Length, k_noSelectionIndex));
            if (m_selectedColorIndex == colorSlotIndex)
            {
                RefreshView();
            }
        }

        public void SetSelectedColorSlot(int colorSlotIndex)
        {
            if (m_colorOptionItems == null || colorSlotIndex < 0 || colorSlotIndex >= m_colorOptionItems.Length)
            {
                return;
            }

            m_selectedColorIndex = colorSlotIndex;
            RefreshView();
        }

        public void SetUpgradeOptionAppliedColor(WeaponUpgradeOptionType optionType, int colorSlotIndex)
        {
            UpgradeOptionState upgradeOptionState = GetUpgradeOptionState(optionType);
            if (upgradeOptionState != null)
            {
                upgradeOptionState.SetAppliedColorSlotIndex(colorSlotIndex);
                RefreshView();
            }
        }

        public void RefreshView()
        {
            RefreshColorSlotUnlockStates();
            RefreshWeaponText();
            RefreshWeaponEffect();
            RefreshStatDisplays();
            RefreshColorOptionItems();
            RefreshUpgradeOptionItems();
            RefreshLevelDisplay();
            RefreshCurrencyDisplay();
            RefreshApplyButton();
        }

        private void RefreshWeaponText()
        {
            UpgradeOptionItem selectedUpgradeOptionItem = IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems)
                ? GetUpgradeOptionItem(m_selectedUpgradeOptionIndex)
                : null;

            string modifierText = selectedUpgradeOptionItem != null ? selectedUpgradeOptionItem.ModifierText : string.Empty;
            string titleText = selectedUpgradeOptionItem != null ? GetUpgradeTitleText(selectedUpgradeOptionItem.OptionType) : string.Empty;
            int currentLevel = selectedUpgradeOptionItem != null ? selectedUpgradeOptionItem.State.CurrentUpgradeLevel : 0;
            Color themeColor = selectedUpgradeOptionItem != null ? selectedUpgradeOptionItem.ThemeColor : m_defaultUpgradeDescriptionColor;
            string descriptionText = selectedUpgradeOptionItem != null ? GetUpgradeDescriptionText(selectedUpgradeOptionItem, currentLevel, themeColor) : string.Empty;

            if (m_weaponModifierText != null)
            {
                m_weaponModifierText.text = modifierText;
            }

            if (m_upgradeTitleText != null)
            {
                m_upgradeTitleText.text = titleText;
                m_upgradeTitleText.color = selectedUpgradeOptionItem != null ? themeColor : m_defaultUpgradeTitleColor;
            }

            if (m_upgradeDescriptionText != null)
            {
                m_upgradeDescriptionText.text = descriptionText;
                m_upgradeDescriptionText.color = selectedUpgradeOptionItem != null ? themeColor : m_defaultUpgradeDescriptionColor;
            }
        }

        private void RefreshColorOptionItems()
        {
            if (m_colorOptionItems == null)
            {
                return;
            }

            for (int i = 0; i < m_colorOptionItems.Length; i++)
            {
                ColorOptionItem colorOptionItem = m_colorOptionItems[i];
                if (colorOptionItem == null)
                {
                    continue;
                }

                bool isSelected = (i == m_selectedColorIndex);
                bool isUnlocked = colorOptionItem.IsUnlocked;

                if (colorOptionItem.Button != null)
                {
                    colorOptionItem.Button.interactable = isUnlocked;
                }

                if (colorOptionItem.SelectedStateObject != null)
                {
                    colorOptionItem.SelectedStateObject.SetActive(isSelected && isUnlocked);
                }

                if (colorOptionItem.LockedStateObject != null)
                {
                    colorOptionItem.LockedStateObject.SetActive(!isUnlocked);
                }
            }
        }

        private void RefreshUpgradeOptionItems()
        {
            if (m_upgradeOptionItems == null)
            {
                return;
            }

            for (int i = 0; i < m_upgradeOptionItems.Length; i++)
            {
                UpgradeOptionItem upgradeOptionItem = m_upgradeOptionItems[i];
                if (upgradeOptionItem == null)
                {
                    continue;
                }

                bool isSelected = (i == m_selectedUpgradeOptionIndex);

                if (upgradeOptionItem.Button != null)
                {
                    upgradeOptionItem.Button.interactable = true;
                }

                if (upgradeOptionItem.SelectedStateObject != null)
                {
                    upgradeOptionItem.SelectedStateObject.SetActive(isSelected);
                }

                if (upgradeOptionItem.HighlightTarget != null)
                {
                    upgradeOptionItem.HighlightTarget.color = isSelected ? upgradeOptionItem.ThemeColor : m_unselectedUpgradeOptionColor;
                }
            }
        }

        private void RefreshLevelDisplay()
        {
            if (m_upgradeOptionItems == null || !IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems))
            {
                return;
            }

            UpgradeOptionState selectedUpgradeOptionState = GetSelectedUpgradeOptionState();
            int currentUpgradeLevel = selectedUpgradeOptionState.CurrentUpgradeLevel;
            int maxUpgradeLevel = selectedUpgradeOptionState.MaxUpgradeLevel;
            Color selectedThemeColor = GetUpgradeThemeColor(GetSelectedUpgradeOptionType(), m_attackUpgradeActiveColor);

            if (m_upgradeLevelSlider != null)
            {
                m_upgradeLevelSlider.minValue = 0;
                m_upgradeLevelSlider.maxValue = Mathf.Max(1, maxUpgradeLevel);
                m_upgradeLevelSlider.wholeNumbers = true;
                m_upgradeLevelSlider.SetValueWithoutNotify(currentUpgradeLevel);
                m_upgradeLevelSlider.interactable = false;
            }

            if (m_upgradeLevelFillGraphic != null)
            {
                m_upgradeLevelFillGraphic.color = selectedThemeColor;
            }

            if (m_upgradeLevelText != null)
            {
                m_upgradeLevelText.text = string.Format("{0}/{1}", currentUpgradeLevel, maxUpgradeLevel);
            }
        }

        private void RefreshWeaponEffect()
        {
            if (m_weaponEffectGraphic == null || !IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems))
            {
                return;
            }

            m_weaponEffectGraphic.color = GetUpgradeThemeColor(GetSelectedUpgradeOptionType(), Color.white);
        }

        private void RefreshStatDisplays()
        {
            RefreshStatDisplay(WeaponUpgradeOptionType.Attack, m_attackStatDisplay);
            RefreshStatDisplay(WeaponUpgradeOptionType.LifeSteal, m_lifeStealStatDisplay);
            RefreshStatDisplay(WeaponUpgradeOptionType.ReloadSpeed, m_reloadSpeedStatDisplay);
        }

        private void RefreshStatDisplay(WeaponUpgradeOptionType optionType, StatDisplayItem statDisplayItem)
        {
            if (statDisplayItem == null)
            {
                return;
            }

            UpgradeOptionState upgradeOptionState = GetUpgradeOptionState(optionType);
            if (upgradeOptionState == null)
            {
                return;
            }

            float currentBaseValue = statDisplayItem.InitialBaseValue + GetCumulativeIncreaseValue(optionType, upgradeOptionState.CurrentUpgradeLevel);
            string currentBaseText = FormatStatValue(currentBaseValue, statDisplayItem);

            if (statDisplayItem.BaseValueText != null)
            {
                statDisplayItem.BaseValueText.text = currentBaseText;
                statDisplayItem.BaseValueText.color = Color.white;
            }

            if (statDisplayItem.BonusValueText == null)
            {
                return;
            }

            bool isSelectedUpgradeOption = IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems) && GetSelectedUpgradeOptionType() == optionType;
            bool canPreviewNextIncrease = isSelectedUpgradeOption && upgradeOptionState.CurrentUpgradeLevel < upgradeOptionState.MaxUpgradeLevel;
            if (!canPreviewNextIncrease)
            {
                statDisplayItem.BonusValueText.text = string.Empty;
                return;
            }

            float nextIncreaseValue = GetPopupAppliedIncreaseValue(optionType, upgradeOptionState.CurrentUpgradeLevel);
            string nextIncreaseText = FormatStatValue(nextIncreaseValue, statDisplayItem);
            string themeColorCode = ColorUtility.ToHtmlStringRGBA(GetUpgradeThemeColor(optionType, m_attackUpgradeActiveColor));
            statDisplayItem.BonusValueText.text = string.Format("> {0} <color=#{1}>{2}{3}</color>", currentBaseText, themeColorCode, statDisplayItem.BonusPrefix, nextIncreaseText);
            statDisplayItem.BonusValueText.color = Color.white;
        }

        private void RefreshApplyButton()
        {
            if (m_applyButton == null)
            {
                return;
            }

            m_applyButton.interactable = CanApplySelectedUpgradeOption();
        }

        private void HandleDebugResetHotkey()
        {
            if (UnityEngine.InputSystem.Keyboard.current == null)
            {
                return;
            }

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            bool isCtrlPressed = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool isShiftPressed = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (!isCtrlPressed || !isShiftPressed || !keyboard.rKey.wasPressedThisFrame)
            {
                return;
            }

            ResetUpgradeProgressForDebug();
        }
        private void HandleUpgradeHold()
        {
            if (UnityEngine.InputSystem.Keyboard.current == null)
            {
                return;
            }

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (!keyboard.spaceKey.isPressed)
            {
                ResetUpgradeHold();
                return;
            }

            if (!CanIncreaseSelectedUpgradeOptionLevel())
            {
                ResetUpgradeHold();
                return;
            }

            m_currentUpgradeHoldTime += Time.unscaledDeltaTime;

            while (m_currentUpgradeHoldTime >= m_upgradeHoldDuration)
            {
                m_currentUpgradeHoldTime -= m_upgradeHoldDuration;
                IncreaseSelectedUpgradeOptionLevel();

                if (!CanIncreaseSelectedUpgradeOptionLevel())
                {
                    ResetUpgradeHold();
                    return;
                }
            }
        }

        private void OnClickColorOption(int index)
        {
            SetSelectedColorSlot(index);
        }

        private void OnClickUpgradeOption(int index)
        {
            if (!IsSelectedIndexValid(index, m_upgradeOptionItems))
            {
                return;
            }

            CancelUpgradePopupCoroutine();
            HideUpgradePopups();

            m_selectedUpgradeOptionIndex = index;

            ColorOptionItem selectedColorOptionItem = GetColorOptionItem(m_selectedColorIndex);
            if (selectedColorOptionItem != null && selectedColorOptionItem.IsUnlocked)
            {
                selectedColorOptionItem.SetSelectedUpgradeOptionIndex(m_selectedUpgradeOptionIndex);
            }

            RefreshView();
        }

        private void OnClickApply()
        {
            if (!CanApplySelectedUpgradeOption())
            {
                return;
            }

            WeaponUpgradeManager weaponUpgradeManager = GetWeaponUpgradeManager();
            if (weaponUpgradeManager == null)
            {
                return;
            }

            WeaponUpgradeOptionType optionType = GetSelectedUpgradeOptionType();
            weaponUpgradeManager.SetAppliedColorSlot(ToWeaponUpgradeType(optionType), m_selectedColorIndex);

            UpgradeOptionState upgradeOptionState = GetUpgradeOptionState(optionType);
            if (upgradeOptionState != null)
            {
                upgradeOptionState.SetAppliedColorSlotIndex(m_selectedColorIndex);
            }

            KuLogger.Log("WeaponUpgradePanel: Selected upgrade option was applied to the current color slot.");
            RefreshView();
        }

        private void OnClickFuturePopup()
        {
            KuLogger.Log("WeaponUpgradePanel: Future popup is not implemented yet.");
        }

        private void BindButtons()
        {
            BindColorOptionButtons();
            BindUpgradeOptionButtons();
            BindApplyButton();
        }

        private void UnbindButtons()
        {
            UnbindColorOptionButtons();
            UnbindUpgradeOptionButtons();
            UnbindApplyButton();
        }

        private void EnsureColorSlotDefaults()
        {
            if (m_colorOptionItems == null || m_colorOptionItems.Length == 0)
            {
                m_selectedColorIndex = k_noSelectionIndex;
                m_selectedUpgradeOptionIndex = GetDefaultUpgradeOptionIndex();
                return;
            }

            for (int i = 0; i < m_colorOptionItems.Length; i++)
            {
                ColorOptionItem colorOptionItem = m_colorOptionItems[i];
                if (colorOptionItem == null)
                {
                    continue;
                }

                colorOptionItem.SetUpgradeLevel(colorOptionItem.CurrentUpgradeLevel, colorOptionItem.MaxUpgradeLevel);
                colorOptionItem.SetSelectedUpgradeOptionIndex(GetValidIndex(colorOptionItem.SelectedUpgradeOptionIndex, m_upgradeOptionItems.Length, k_noSelectionIndex));
            }

            ColorOptionItem defaultColorOptionItem = GetColorOptionItem(k_defaultColorSlotIndex);
            if (defaultColorOptionItem != null)
            {
                defaultColorOptionItem.SetUnlocked(true);
                if (defaultColorOptionItem.SelectedUpgradeOptionIndex == k_noSelectionIndex)
                {
                    defaultColorOptionItem.SetSelectedUpgradeOptionIndex(GetDefaultUpgradeOptionIndex());
                }
            }

            EnsureSelectedUpgradeOption();
            EnsureSelectedColorSlot();
            RefreshColorSlotUnlockStates();
        }

        private void EnsureSelectedUpgradeOption()
        {
            if (IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems))
            {
                return;
            }
            m_selectedUpgradeOptionIndex = GetDefaultUpgradeOptionIndex();
        }
        private void EnsureSelectedColorSlot()
        {
            if (m_colorOptionItems == null || m_colorOptionItems.Length == 0)
            {
                m_selectedColorIndex = k_noSelectionIndex;
                return;
            }
            RefreshColorSlotUnlockStates();
            int appliedColorSlotIndex = GetAppliedColorSlotIndexForSelectedUpgradeOption();
            if (IsSelectableColorSlotIndex(appliedColorSlotIndex))
            {
                m_selectedColorIndex = appliedColorSlotIndex;
                return;
            }
            if (IsSelectableColorSlotIndex(m_selectedColorIndex))
            {
                return;
            }
            m_selectedColorIndex = FindFirstSelectableColorSlotIndex();
        }

        private void RestoreSelectedUpgradeOptionFromColorSlot()
        {
            ColorOptionItem selectedColorOptionItem = GetColorOptionItem(m_selectedColorIndex);
            if (selectedColorOptionItem == null)
            {
                m_selectedUpgradeOptionIndex = GetDefaultUpgradeOptionIndex();
                return;
            }

            int storedUpgradeOptionIndex = GetValidIndex(selectedColorOptionItem.SelectedUpgradeOptionIndex, m_upgradeOptionItems.Length, k_noSelectionIndex);
            if (storedUpgradeOptionIndex != k_noSelectionIndex)
            {
                m_selectedUpgradeOptionIndex = storedUpgradeOptionIndex;
                return;
            }

            m_selectedUpgradeOptionIndex = GetDefaultUpgradeOptionIndex();
        }

        private void RestoreSelectedColorSlotFromUpgradeOption()
        {
            if (m_upgradeOptionItems == null || !IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems))
            {
                m_selectedColorIndex = k_defaultColorSlotIndex;
                return;
            }

            UpgradeOptionState upgradeOptionState = GetSelectedUpgradeOptionState();
            if (upgradeOptionState != null)
            {
                m_selectedColorIndex = GetValidIndex(upgradeOptionState.AppliedColorSlotIndex, m_colorOptionItems.Length, k_defaultColorSlotIndex);
            }
        }

        private void RefreshColorSlotUnlockStates()
        {
            if (m_colorOptionItems == null)
            {
                return;
            }

            int unlockedColorSlotCount = GetUnlockedColorSlotCount();
            for (int i = 0; i < m_colorOptionItems.Length; i++)
            {
                ColorOptionItem colorOptionItem = m_colorOptionItems[i];
                if (colorOptionItem == null)
                {
                    continue;
                }

                colorOptionItem.SetUnlocked(i < unlockedColorSlotCount);
            }

            int validColorSlotIndex = GetValidIndex(m_selectedColorIndex, m_colorOptionItems.Length, k_noSelectionIndex);
            if (validColorSlotIndex == k_noSelectionIndex)
            {
                m_selectedColorIndex = FindFirstSelectableColorSlotIndex();
                return;
            }

            ColorOptionItem selectedColorOptionItem = m_colorOptionItems[validColorSlotIndex];
            if (selectedColorOptionItem == null || !selectedColorOptionItem.IsUnlocked)
            {
                m_selectedColorIndex = FindFirstSelectableColorSlotIndex();
            }
        }

        private int GetUnlockedColorSlotCount()
        {
            if (m_colorOptionItems == null || m_colorOptionItems.Length == 0)
            {
                return 0;
            }

            if (!IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems))
            {
                return 1;
            }

            UpgradeOptionState selectedUpgradeOptionState = GetSelectedUpgradeOptionState();
            if (selectedUpgradeOptionState == null)
            {
                return 1;
            }

            return Mathf.Clamp(selectedUpgradeOptionState.CurrentUpgradeLevel + 1, 1, m_colorOptionItems.Length);
        }

        private int FindFirstSelectableColorSlotIndex()
        {
            if (m_colorOptionItems == null)
            {
                return k_noSelectionIndex;
            }

            for (int i = 0; i < m_colorOptionItems.Length; i++)
            {
                ColorOptionItem colorOptionItem = m_colorOptionItems[i];
                if (colorOptionItem != null && colorOptionItem.IsUnlocked)
                {
                    return i;
                }
            }

            return k_noSelectionIndex;
        }

        private bool CanApplySelectedUpgradeOption()
        {
            ColorOptionItem selectedColorOptionItem = GetColorOptionItem(m_selectedColorIndex);
            if (selectedColorOptionItem == null || !selectedColorOptionItem.IsUnlocked)
            {
                return false;
            }

            if (!IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems))
            {
                return false;
            }

            UpgradeOptionState selectedUpgradeOptionState = GetSelectedUpgradeOptionState();
            return selectedUpgradeOptionState != null && selectedUpgradeOptionState.AppliedColorSlotIndex != m_selectedColorIndex;
        }

        private bool CanIncreaseSelectedUpgradeOptionLevel()
        {
            if (!IsSelectedIndexValid(m_selectedUpgradeOptionIndex, m_upgradeOptionItems))
            {
                return false;
            }

            UpgradeOptionState state = GetSelectedUpgradeOptionState();
            if (state == null || state.CurrentUpgradeLevel >= state.MaxUpgradeLevel)
            {
                return false;
            }

            CurrencyManager currencyManager = GetCurrencyManager();
            if (currencyManager == null)
            {
                return false;
            }

            WeaponUpgradeCostData nextCost = GetSelectedNextUpgradeCost();
            return nextCost != null && currencyManager.CanSpend(nextCost.CurrencyType, nextCost.Amount);
        }

        private void IncreaseSelectedUpgradeOptionLevel()
        {
            if (!CanIncreaseSelectedUpgradeOptionLevel())
            {
                return;
            }

            WeaponUpgradeManager weaponUpgradeManager = GetWeaponUpgradeManager();
            if (weaponUpgradeManager == null)
            {
                return;
            }

            WeaponUpgradeOptionType optionType = GetSelectedUpgradeOptionType();
            int currentUpgradeLevel = GetSelectedUpgradeOptionLevel();
            float baseValueBeforeUpgrade = GetPopupBaseValueBeforeUpgrade(optionType, currentUpgradeLevel);
            float increaseValueApplied = GetPopupAppliedIncreaseValue(optionType, currentUpgradeLevel);

            WeaponUpgradeCostData nextCost = GetSelectedNextUpgradeCost();
            UpgradeAttemptResult upgradeAttemptResult = nextCost != null ? weaponUpgradeManager.TryUpgrade(ToWeaponUpgradeType(optionType), nextCost) : null;
            if (upgradeAttemptResult == null || !upgradeAttemptResult.Success)
            {
                return;
            }

            ApplySavedStateToOptions();

            m_latestUpgradePopupResult = new UpgradePopupResult(optionType, baseValueBeforeUpgrade, increaseValueApplied);
            TriggerUpgradePopup();

            RefreshView();
        }

        private void TriggerUpgradePopup()
        {
            CancelUpgradePopupCoroutine();
            HideUpgradePopups();
            m_upgradePopupCoroutine = StartCoroutine(UpgradePopupSequence());
        }

        private IEnumerator UpgradePopupSequence()
        {
            if (m_firstUpgradePopupObject != null)
            {
                m_firstUpgradePopupObject.SetActive(true);
            }

            RefreshUpgradePopupTexts();
            yield return new WaitForSecondsRealtime(m_secondPopupDelay);

            if (m_secondUpgradePopupObject != null)
            {
                m_secondUpgradePopupObject.SetActive(true);
            }

            if (m_shouldAutoHidePopup)
            {
                yield return new WaitForSecondsRealtime(m_popupAutoHideDelay);
                HideUpgradePopups();
            }

            m_upgradePopupCoroutine = null;
        }

        private void HideUpgradePopups()
        {
            if (m_firstUpgradePopupObject != null)
            {
                m_firstUpgradePopupObject.SetActive(false);
            }

            if (m_secondUpgradePopupObject != null)
            {
                m_secondUpgradePopupObject.SetActive(false);
            }
        }

        private void CancelUpgradePopupCoroutine()
        {
            if (m_upgradePopupCoroutine != null)
            {
                StopCoroutine(m_upgradePopupCoroutine);
                m_upgradePopupCoroutine = null;
            }
        }

        private void ResetUpgradeHold()
        {
            m_currentUpgradeHoldTime = 0.0f;
        }

        private void CacheDefaultTextColors()
        {
            if (m_upgradeTitleText != null) m_defaultUpgradeTitleColor = m_upgradeTitleText.color;
            if (m_upgradeDescriptionText != null) m_defaultUpgradeDescriptionColor = m_upgradeDescriptionText.color;
        }

        private void BindColorOptionButtons()
        {
            if (m_colorOptionItems == null)
            {
                return;
            }

            EnsureColorButtonActions();

            for (int i = 0; i < m_colorOptionItems.Length; ++i)
            {
                if (m_colorOptionItems[i] != null && m_colorOptionItems[i].Button != null)
                {
                    m_colorOptionItems[i].Button.onClick.RemoveListener(m_colorButtonClickActions[i]);
                    m_colorOptionItems[i].Button.onClick.AddListener(m_colorButtonClickActions[i]);
                }
            }
        }

        private void UnbindColorOptionButtons()
        {
            if (m_colorOptionItems == null || m_colorButtonClickActions == null)
            {
                return;
            }

            for (int i = 0; i < m_colorOptionItems.Length; ++i)
            {
                if (m_colorOptionItems[i] != null && m_colorOptionItems[i].Button != null && i < m_colorButtonClickActions.Length)
                {
                    m_colorOptionItems[i].Button.onClick.RemoveListener(m_colorButtonClickActions[i]);
                }
            }
        }

        private void BindUpgradeOptionButtons()
        {
            if (m_upgradeOptionItems == null)
            {
                return;
            }

            EnsureUpgradeOptionButtonActions();

            for (int i = 0; i < m_upgradeOptionItems.Length; ++i)
            {
                if (m_upgradeOptionItems[i] != null && m_upgradeOptionItems[i].Button != null)
                {
                    m_upgradeOptionItems[i].Button.onClick.RemoveListener(m_upgradeOptionClickActions[i]);
                    m_upgradeOptionItems[i].Button.onClick.AddListener(m_upgradeOptionClickActions[i]);
                }
            }
        }

        private void UnbindUpgradeOptionButtons()
        {
            if (m_upgradeOptionItems == null || m_upgradeOptionClickActions == null)
            {
                return;
            }

            for (int i = 0; i < m_upgradeOptionItems.Length; ++i)
            {
                if (m_upgradeOptionItems[i] != null && m_upgradeOptionItems[i].Button != null && i < m_upgradeOptionClickActions.Length)
                {
                    m_upgradeOptionItems[i].Button.onClick.RemoveListener(m_upgradeOptionClickActions[i]);
                }
            }
        }

        private void BindApplyButton()
        {
            if (m_applyButton == null)
            {
                return;
            }

            m_applyButton.onClick.RemoveListener(OnClickApply);
            m_applyButton.onClick.AddListener(OnClickApply);
        }

        private void UnbindApplyButton()
        {
            if (m_applyButton == null)
            {
                return;
            }

            m_applyButton.onClick.RemoveListener(OnClickApply);
        }

        private void EnsureColorButtonActions()
        {
            if (m_colorOptionItems == null) return;
            if (m_colorButtonClickActions != null && m_colorButtonClickActions.Length == m_colorOptionItems.Length) return;

            m_colorButtonClickActions = new UnityAction[m_colorOptionItems.Length];
            for (int i = 0; i < m_colorOptionItems.Length; i++)
            {
                int index = i;
                m_colorButtonClickActions[i] = () => OnClickColorOption(index);
            }
        }

        private void EnsureUpgradeOptionButtonActions()
        {
            if (m_upgradeOptionItems == null) return;
            if (m_upgradeOptionClickActions != null && m_upgradeOptionClickActions.Length == m_upgradeOptionItems.Length) return;

            m_upgradeOptionClickActions = new UnityAction[m_upgradeOptionItems.Length];
            for (int i = 0; i < m_upgradeOptionItems.Length; i++)
            {
                int index = i;
                m_upgradeOptionClickActions[i] = () => OnClickUpgradeOption(index);
            }
        }

        private void RefreshUpgradePopupTexts()
        {
            string baseValueText = GetUpgradePopupBaseValueText();
            string bonusValueText = GetUpgradePopupBonusValueText();

            RefreshUpgradePopupTextPair(m_secondUpgradePopupBaseValueText, m_secondUpgradePopupBonusValueText, baseValueText, bonusValueText);
        }

        private void RefreshUpgradePopupTextPair(TextMeshProUGUI baseValueTextComponent, TextMeshProUGUI bonusValueTextComponent, string baseValueText, string bonusValueText)
        {
            if (baseValueTextComponent != null)
            {
                baseValueTextComponent.text = baseValueText;
                baseValueTextComponent.color = Color.white;
            }

            if (bonusValueTextComponent != null)
            {
                bonusValueTextComponent.text = bonusValueText;
                bonusValueTextComponent.color = Color.white;
            }
        }

        private string GetUpgradePopupBaseValueText()
        {
            if (!m_latestUpgradePopupResult.IsValid)
            {
                return string.Empty;
            }

            StatDisplayItem statDisplayItem = GetStatDisplayItem(m_latestUpgradePopupResult.OptionType);
            return FormatStatValue(m_latestUpgradePopupResult.BaseValueBeforeUpgrade, statDisplayItem);
        }

        private string GetUpgradePopupBonusValueText()
        {
            if (!m_latestUpgradePopupResult.IsValid)
            {
                return string.Empty;
            }

            StatDisplayItem statDisplayItem = GetStatDisplayItem(m_latestUpgradePopupResult.OptionType);
            string baseValueText = FormatStatValue(m_latestUpgradePopupResult.BaseValueBeforeUpgrade, statDisplayItem);
            string increaseValueText = FormatStatValue(m_latestUpgradePopupResult.IncreaseValueApplied, statDisplayItem);
            string themeColorCode = ColorUtility.ToHtmlStringRGBA(GetUpgradeThemeColor(m_latestUpgradePopupResult.OptionType, m_attackUpgradeActiveColor));
            string bonusPrefix = statDisplayItem != null ? statDisplayItem.BonusPrefix : "+";

            return string.Format("> {0} <color=#{1}>{2}{3}</color>", baseValueText, themeColorCode, bonusPrefix, increaseValueText);
        }

        private string GetUpgradeDescriptionText(UpgradeOptionItem selectedUpgradeOptionItem, int currentUpgradeLevel, Color selectedThemeColor)
        {
            string progressionText = GetProgressionDescriptionValuesText(selectedUpgradeOptionItem.OptionType, currentUpgradeLevel, selectedThemeColor);
            return string.Concat(selectedUpgradeOptionItem.DescriptionPrefixText, progressionText, selectedUpgradeOptionItem.DescriptionSuffixText);
        }

        private string GetUpgradeTitleText(WeaponUpgradeOptionType optionType)
        {
            switch (optionType)
            {
                case WeaponUpgradeOptionType.LifeSteal:
                    return "생명력 흡수";
                case WeaponUpgradeOptionType.ReloadSpeed:
                    return "재장전 속도";
                case WeaponUpgradeOptionType.Attack:
                default:
                    return "공격력";
            }
        }

        private string GetProgressionDescriptionValuesText(WeaponUpgradeOptionType optionType, int currentUpgradeLevel, Color selectedThemeColor)
        {
            float[] levelIncreaseValues = GetLevelIncreaseValues(optionType);
            if (levelIncreaseValues.Length == 0)
            {
                return string.Empty;
            }

            string[] progressionValues = new string[levelIncreaseValues.Length];
            for (int i = 0; i < levelIncreaseValues.Length; ++i)
            {
                progressionValues[i] = GetProgressionValueText(optionType, i + 1, currentUpgradeLevel, selectedThemeColor);
            }

            return string.Join(" / ", progressionValues);
        }

        private string GetProgressionValueText(WeaponUpgradeOptionType optionType, int stageIndex, int currentUpgradeLevel, Color selectedThemeColor)
        {
            float cumulativeValue = GetCumulativeIncreaseValue(optionType, stageIndex);
            string colorCode = ColorUtility.ToHtmlStringRGBA(currentUpgradeLevel == stageIndex ? selectedThemeColor : m_attackUpgradeInactiveColor);
            return string.Format("<color=#{0}>{1}</color>", colorCode, FormatProgressionValue(cumulativeValue));
        }

        private float GetCumulativeIncreaseValue(WeaponUpgradeOptionType optionType, int stageIndex)
        {
            float[] levelIncreaseValues = GetLevelIncreaseValues(optionType);
            float total = 0.0f;
            for (int i = 0; i < stageIndex && i < levelIncreaseValues.Length; i++)
            {
                total += levelIncreaseValues[i];
            }
            return total;
        }

        private string FormatProgressionValue(float value)
        {
            return value.ToString("0.##");
        }

        private string FormatStatValue(float value, StatDisplayItem item)
        {
            string valueFormat = item != null ? item.ValueFormat : "0.##";
            return value.ToString(valueFormat);
        }

        private float GetPopupBaseValueBeforeUpgrade(WeaponUpgradeOptionType optionType, int currentUpgradeLevel)
        {
            StatDisplayItem statDisplayItem = GetStatDisplayItem(optionType);
            float initialBaseValue = statDisplayItem != null ? statDisplayItem.InitialBaseValue : 0.0f;
            return initialBaseValue + GetCumulativeIncreaseValue(optionType, currentUpgradeLevel);
        }

        private float GetPopupAppliedIncreaseValue(WeaponUpgradeOptionType optionType, int currentUpgradeLevel)
        {
            float[] levelIncreaseValues = GetLevelIncreaseValues(optionType);
            if (currentUpgradeLevel < 0 || currentUpgradeLevel >= levelIncreaseValues.Length)
            {
                return 0.0f;
            }

            return levelIncreaseValues[currentUpgradeLevel];
        }

        private StatDisplayItem GetStatDisplayItem(WeaponUpgradeOptionType optionType)
        {
            switch (optionType)
            {
                case WeaponUpgradeOptionType.Attack:
                    return m_attackStatDisplay;
                case WeaponUpgradeOptionType.LifeSteal:
                    return m_lifeStealStatDisplay;
                case WeaponUpgradeOptionType.ReloadSpeed:
                    return m_reloadSpeedStatDisplay;
                default:
                    return null;
            }
        }

        private int GetSelectedUpgradeOptionLevel()
        {
            return GetSelectedUpgradeOptionState().CurrentUpgradeLevel;
        }

        private WeaponUpgradeOptionType GetSelectedUpgradeOptionType()
        {
            return GetUpgradeOptionItem(m_selectedUpgradeOptionIndex).OptionType;
        }

        private Color GetUpgradeThemeColor(WeaponUpgradeOptionType optionType, Color fallbackColor)
        {
            UpgradeOptionItem upgradeOptionItem = GetUpgradeOptionItem(GetUpgradeOptionIndex(optionType));
            if (upgradeOptionItem == null)
            {
                return fallbackColor;
            }

            return upgradeOptionItem.ThemeColor;
        }

        private int GetUpgradeOptionIndex(WeaponUpgradeOptionType optionType)
        {
            if (m_upgradeOptionItems == null)
            {
                return 0;
            }

            for (int i = 0; i < m_upgradeOptionItems.Length; ++i)
            {
                if (m_upgradeOptionItems[i].OptionType == optionType)
                {
                    return i;
                }
            }

            return 0;
        }

        private ColorOptionItem GetColorOptionItem(int colorSlotIndex)
        {
            return IsSelectedIndexValid(colorSlotIndex, m_colorOptionItems) ? m_colorOptionItems[colorSlotIndex] : null;
        }

        private UpgradeOptionItem GetUpgradeOptionItem(int optionIndex)
        {
            return IsSelectedIndexValid(optionIndex, m_upgradeOptionItems) ? m_upgradeOptionItems[optionIndex] : null;
        }

        private UpgradeOptionState GetSelectedUpgradeOptionState()
        {
            return GetUpgradeOptionItem(m_selectedUpgradeOptionIndex).State;
        }

        private UpgradeOptionState GetUpgradeOptionState(WeaponUpgradeOptionType optionType)
        {
            return GetUpgradeOptionItem(GetUpgradeOptionIndex(optionType)).State;
        }

        private float[] GetLevelIncreaseValues(WeaponUpgradeOptionType optionType)
        {
            return GetLevelIncreaseValues(GetUpgradeOptionItem(GetUpgradeOptionIndex(optionType)));
        }

        private float[] GetLevelIncreaseValues(UpgradeOptionItem upgradeOptionItem)
        {
            if (upgradeOptionItem == null)
            {
                return s_emptyLevelIncreaseValues;
            }

            if (upgradeOptionItem.LevelIncreaseValues != null && upgradeOptionItem.LevelIncreaseValues.Length > 0)
            {
                return upgradeOptionItem.LevelIncreaseValues;
            }

            WeaponUpgradeManager weaponUpgradeManager = GetWeaponUpgradeManager();
            if (weaponUpgradeManager != null)
            {
                float[] levelIncreaseValues = weaponUpgradeManager.GetLevelIncreaseValues(ToWeaponUpgradeType(upgradeOptionItem.OptionType));
                if (levelIncreaseValues != null && levelIncreaseValues.Length > 0)
                {
                    return levelIncreaseValues;
                }
            }

            return s_emptyLevelIncreaseValues;
        }

        private int[] GetLevelCostAmounts(UpgradeOptionItem upgradeOptionItem)
        {
            if (upgradeOptionItem == null || upgradeOptionItem.LevelCostAmounts == null || upgradeOptionItem.LevelCostAmounts.Length == 0)
            {
                return s_emptyLevelCostAmounts;
            }

            return upgradeOptionItem.LevelCostAmounts;
        }

        private WeaponUpgradeCostData GetSelectedNextUpgradeCost()
        {
            UpgradeOptionItem selectedUpgradeOptionItem = GetUpgradeOptionItem(m_selectedUpgradeOptionIndex);
            if (selectedUpgradeOptionItem == null || selectedUpgradeOptionItem.State == null)
            {
                return null;
            }

            UpgradeOptionState selectedUpgradeOptionState = selectedUpgradeOptionItem.State;
            if (selectedUpgradeOptionState.CurrentUpgradeLevel >= selectedUpgradeOptionState.MaxUpgradeLevel)
            {
                return null;
            }

            int[] levelCostAmounts = GetLevelCostAmounts(selectedUpgradeOptionItem);
            if (selectedUpgradeOptionState.CurrentUpgradeLevel >= 0 && selectedUpgradeOptionState.CurrentUpgradeLevel < levelCostAmounts.Length)
            {
                return new WeaponUpgradeCostData(CurrencyType.WeaponUpgradeCurrency, Mathf.Max(0, levelCostAmounts[selectedUpgradeOptionState.CurrentUpgradeLevel]));
            }

            WeaponUpgradeManager weaponUpgradeManager = GetWeaponUpgradeManager();
            return weaponUpgradeManager != null ? weaponUpgradeManager.GetNextCost(ToWeaponUpgradeType(selectedUpgradeOptionItem.OptionType)) : null;
        }

        private int GetDefaultUpgradeOptionIndex()
        {
            return GetValidIndex(m_defaultUpgradeOptionIndex, m_upgradeOptionItems != null ? m_upgradeOptionItems.Length : 0, 0);
        }

        public void ResetUpgradeProgressForDebug()
        {
            WeaponUpgradeManager weaponUpgradeManager = GetWeaponUpgradeManager();
            if (weaponUpgradeManager == null)
            {
                return;
            }

            weaponUpgradeManager.ResetAllUpgrades();
            ResetUpgradeHold();
            CancelUpgradePopupCoroutine();
            HideUpgradePopups();
            m_latestUpgradePopupResult = default;
            ApplySavedStateToOptions();
            EnsureSelectedUpgradeOption();
            EnsureSelectedColorSlot();
            RefreshView();
        }

        private int GetAppliedColorSlotIndexForSelectedUpgradeOption()
        {
            UpgradeOptionState selectedUpgradeOptionState = GetSelectedUpgradeOptionState();
            if (selectedUpgradeOptionState == null)
            {
                return k_noSelectionIndex;
            }
            return GetValidIndex(selectedUpgradeOptionState.AppliedColorSlotIndex, m_colorOptionItems.Length, k_noSelectionIndex);
        }
        private bool IsSelectableColorSlotIndex(int colorSlotIndex)
        {
            if (m_colorOptionItems == null || colorSlotIndex < 0 || colorSlotIndex >= m_colorOptionItems.Length)
            {
                return false;
            }
            ColorOptionItem colorOptionItem = m_colorOptionItems[colorSlotIndex];
            return colorOptionItem != null && colorOptionItem.IsUnlocked;
        }

        private void ApplyPreviewOwnedWeaponUpgradeCurrency()
        {
            CurrencyManager currencyManager = GetCurrencyManager();
            if (currencyManager == null || App.SaveDataManager == null)
            {
                return;
            }

            int currentAmount = currencyManager.GetAmount(CurrencyType.WeaponUpgradeCurrency);
            if (currentAmount == m_previewOwnedWeaponUpgradeCurrency)
            {
                return;
            }

            if (m_previewOwnedWeaponUpgradeCurrency > currentAmount)
            {
                currencyManager.Add(CurrencyType.WeaponUpgradeCurrency, m_previewOwnedWeaponUpgradeCurrency - currentAmount);
            }
            else
            {
                currencyManager.TrySpend(CurrencyType.WeaponUpgradeCurrency, currentAmount - m_previewOwnedWeaponUpgradeCurrency);
            }

            App.SaveDataManager.Save();
        }

        private void ApplySavedStateToOptions()
        {
            WeaponUpgradeManager weaponUpgradeManager = GetWeaponUpgradeManager();
            if (weaponUpgradeManager == null || m_upgradeOptionItems == null)
            {
                return;
            }

            for (int i = 0; i < m_upgradeOptionItems.Length; ++i)
            {
                UpgradeOptionItem upgradeOptionItem = m_upgradeOptionItems[i];
                if (upgradeOptionItem == null)
                {
                    continue;
                }

                WeaponUpgradeStateData stateData = weaponUpgradeManager.GetState(ToWeaponUpgradeType(upgradeOptionItem.OptionType));
                if (stateData != null && upgradeOptionItem.State != null)
                {
                    upgradeOptionItem.State.SetUpgradeLevel(stateData.CurrentLevel, stateData.MaxLevel);
                    upgradeOptionItem.State.SetAppliedColorSlotIndex(stateData.AppliedColorSlotIndex);
                }
            }
        }

        private void RefreshCurrencyDisplay()
        {
            CurrencyManager currencyManager = GetCurrencyManager();
            if (currencyManager == null)
            {
                SetCurrencyText(m_selectedUpgradeCostText, string.Empty);
                SetCurrencyText(m_ownedCurrencyAmountText, string.Empty);
                return;
            }

            WeaponUpgradeCostData nextCost = GetSelectedNextUpgradeCost();
            SetCurrencyText(m_selectedUpgradeCostText, nextCost != null ? nextCost.Amount.ToString() : "-");
            SetCurrencyText(m_ownedCurrencyAmountText, currencyManager.GetAmount(CurrencyType.WeaponUpgradeCurrency).ToString());
        }

        private void SetCurrencyText(TextMeshProUGUI textComponent, string value)
        {
            if (textComponent != null)
            {
                textComponent.text = value;
            }
        }

        private CurrencyManager GetCurrencyManager()
        {
            return App.SaveDataManager != null ? App.SaveDataManager.CurrencyManager : null;
        }

        private WeaponUpgradeManager GetWeaponUpgradeManager()
        {
            return App.SaveDataManager != null ? App.SaveDataManager.WeaponUpgradeManager : null;
        }

        private WeaponUpgradeType ToWeaponUpgradeType(WeaponUpgradeOptionType optionType)
        {
            switch (optionType)
            {
                case WeaponUpgradeOptionType.LifeSteal:
                    return WeaponUpgradeType.LifeSteal;
                case WeaponUpgradeOptionType.ReloadSpeed:
                    return WeaponUpgradeType.ReloadSpeed;
                case WeaponUpgradeOptionType.Attack:
                default:
                    return WeaponUpgradeType.Attack;
            }
        }

        private int GetValidIndex(int index, int count, int fallbackIndex)
        {
            if (count <= 0)
            {
                return fallbackIndex;
            }

            if (index < 0 || index >= count)
            {
                return Mathf.Clamp(fallbackIndex, 0, count - 1);
            }

            return index;
        }

        private bool IsSelectedIndexValid<T>(int index, T[] items)
        {
            return items != null && index >= 0 && index < items.Length;
        }
    }
}