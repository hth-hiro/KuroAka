using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public class PauseCharacterInfoPanel : MonoBehaviour
    {
        private const string k_unavailableStatLabel = "--";

        [Serializable]
        private class BindingDisplayItem
        {
            [SerializeField] private string m_actionName;
            [SerializeField] private string m_bindingId;
            [SerializeField] private int m_bindingIndex;
            [SerializeField] private TextMeshProUGUI m_bindingValueLabel;

            public string ActionName => m_actionName;
            public string BindingId => m_bindingId;
            public int BindingIndex => m_bindingIndex;
            public TextMeshProUGUI BindingValueLabel => m_bindingValueLabel;
        }

        [SerializeField] private PauseMenuManager m_pauseMenuManager;
        [SerializeField] private TextMeshProUGUI m_maxHealthValueLabel;
        [SerializeField] private TextMeshProUGUI m_attackDamageValueLabel;
        [SerializeField] private TextMeshProUGUI m_attackRateValueLabel;
        [SerializeField] private TextMeshProUGUI m_moveSpeedValueLabel;
        [SerializeField] private BindingDisplayItem[] m_bindingDisplayItems;
        [SerializeField] private GameObject m_playerPrefab;
        [SerializeField] private InputActionAsset m_inputActionAsset;
        [SerializeField] private string m_gameplayActionMapName = "InGamePlayer";

        private PlayerController m_playerController;
        private Health m_health;
        private FPSPlayerCombat m_combat;
        private FPSPlayerMovement m_movement;
        private Health m_defaultHealth;
        private FPSPlayerCombat m_defaultCombat;
        private FPSPlayerMovement m_defaultMovement;

        private void OnEnable()
        {
            if (App.SettingsManager != null)
            {
                App.SettingsManager.OnSettingChanged += RefreshBindingInfo;
            }

            CacheDefaultComponents();
            CachePlayerComponents();
            RefreshCharacterInfo();
            RefreshBindingInfo();
        }

        private void OnDisable()
        {
            if (App.SettingsManager != null)
            {
                App.SettingsManager.OnSettingChanged -= RefreshBindingInfo;
            }
        }

        public void RefreshCharacterInfo()
        {
            CacheDefaultComponents();
            CachePlayerComponents();
            if (!HasCharacterInfo())
            {
                ApplyUnavailableCharacterInfo();
                return;
            }

            m_maxHealthValueLabel.text = FormatStatValue(GetMaxHealthValue());
            m_attackDamageValueLabel.text = FormatStatValue(GetDamageValue());
            m_attackRateValueLabel.text = FormatStatValue(GetAttackRateValue());
            m_moveSpeedValueLabel.text = FormatStatValue(GetMoveSpeedValue());
        }

        public void RefreshBindingInfo()
        {
            for (int i = 0; i < m_bindingDisplayItems.Length; i++)
            {
                BindingDisplayItem bindingDisplayItem = m_bindingDisplayItems[i];
                if (bindingDisplayItem == null || bindingDisplayItem.BindingValueLabel == null)
                {
                    continue;
                }

                bindingDisplayItem.BindingValueLabel.text = GetBindingDisplayString(
                    bindingDisplayItem.ActionName,
                    bindingDisplayItem.BindingId,
                    bindingDisplayItem.BindingIndex);
            }
        }

        public void OnClickBack()
        {
            m_pauseMenuManager.ShowMainPanel();
        }

        private void CachePlayerComponents()
        {
            if (m_playerController != null
                && m_health != null
                && m_combat != null
                && m_movement != null)
            {
                return;
            }

            m_playerController = PlayerController.Instance;
            if (m_playerController == null)
            {
                m_health = null;
                m_combat = null;
                m_movement = null;
                return;
            }

            m_health = m_playerController.GetComponent<Health>();
            m_combat = m_playerController.GetComponent<FPSPlayerCombat>();
            m_movement = m_playerController.GetComponent<FPSPlayerMovement>();
        }

        private void CacheDefaultComponents()
        {
            if (m_playerPrefab == null)
            {
                m_defaultHealth = null;
                m_defaultCombat = null;
                m_defaultMovement = null;
                return;
            }

            if (m_defaultHealth != null
                && m_defaultCombat != null
                && m_defaultMovement != null)
            {
                return;
            }

            m_defaultHealth = m_playerPrefab.GetComponent<Health>();
            m_defaultCombat = m_playerPrefab.GetComponent<FPSPlayerCombat>();
            m_defaultMovement = m_playerPrefab.GetComponent<FPSPlayerMovement>();
        }

        private void ApplyUnavailableCharacterInfo()
        {
            SetLabelText(m_maxHealthValueLabel, k_unavailableStatLabel);
            SetLabelText(m_attackDamageValueLabel, k_unavailableStatLabel);
            SetLabelText(m_attackRateValueLabel, k_unavailableStatLabel);
            SetLabelText(m_moveSpeedValueLabel, k_unavailableStatLabel);
        }

        private bool HasCharacterInfo()
        {
            return HasLiveCharacterInfo() || HasDefaultCharacterInfo();
        }

        private bool HasLiveCharacterInfo()
        {
            return m_health != null
                && m_combat != null
                && m_movement != null;
        }

        private bool HasDefaultCharacterInfo()
        {
            return m_defaultHealth != null
                && m_defaultCombat != null
                && m_defaultMovement != null;
        }

        private float GetMaxHealthValue()
        {
            if (m_health != null)
            {
                return m_health.MaxHealth;
            }

            return m_defaultHealth != null ? m_defaultHealth.MaxHealth : 0f;
        }

        private float GetDamageValue()
        {
            if (m_combat != null)
            {
                return m_combat.Damage;
            }

            return m_defaultCombat != null ? m_defaultCombat.Damage : 0f;
        }

        private float GetAttackRateValue()
        {
            if (m_combat != null)
            {
                return m_combat.AttackRate;
            }

            return m_defaultCombat != null ? m_defaultCombat.AttackRate : 0f;
        }

        private float GetMoveSpeedValue()
        {
            if (m_movement != null)
            {
                return m_movement.MoveSpeed;
            }

            return m_defaultMovement != null ? m_defaultMovement.MoveSpeed : 0f;
        }

        private string GetBindingDisplayString(string actionName, string bindingId, int fallbackBindingIndex)
        {
            InputAction action = GetGameplayAction(actionName);
            if (action != null)
            {
                int bindingIndex = ResolveBindingIndex(action, bindingId, fallbackBindingIndex);
                if (IsValidBindingIndex(action, bindingIndex))
                {
                    return action.GetBindingDisplayString(bindingIndex);
                }
            }

            if (App.SettingsManager != null)
            {
                return App.SettingsManager.GetBindingDisplayString(actionName, bindingId, fallbackBindingIndex);
            }

            return string.Empty;
        }

        private InputActionMap GetGameplayActionMap()
        {
            if (m_inputActionAsset == null || string.IsNullOrWhiteSpace(m_gameplayActionMapName))
            {
                return null;
            }

            return m_inputActionAsset.FindActionMap(m_gameplayActionMapName, false);
        }

        private InputAction GetGameplayAction(string actionName)
        {
            if (string.IsNullOrWhiteSpace(actionName))
            {
                return null;
            }

            InputActionMap gameplayActionMap = GetGameplayActionMap();
            if (gameplayActionMap == null)
            {
                return null;
            }

            return gameplayActionMap.FindAction(actionName, false);
        }

        private int ResolveBindingIndex(InputAction action, string bindingId, int fallbackBindingIndex)
        {
            if (action == null)
            {
                return -1;
            }

            if (!string.IsNullOrWhiteSpace(bindingId))
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (string.Equals(action.bindings[i].id.ToString(), bindingId, StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }
            }

            if (IsValidBindingIndex(action, fallbackBindingIndex))
            {
                return fallbackBindingIndex;
            }

            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (!action.bindings[i].isComposite)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool IsValidBindingIndex(InputAction action, int bindingIndex)
        {
            return action != null && bindingIndex >= 0 && bindingIndex < action.bindings.Count;
        }

        private string FormatStatValue(float value)
        {
            return value.ToString("0.##");
        }

        private void SetLabelText(TextMeshProUGUI label, string value)
        {
            if (label == null)
            {
                return;
            }

            label.text = value;
        }
    }
}
