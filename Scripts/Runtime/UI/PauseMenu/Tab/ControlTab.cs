using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class ControlTab : MonoBehaviour
    {
        [Serializable]
        private class BindingItem
        {
            [SerializeField] private string m_actionName;
            [SerializeField] private string m_bindingId;
            [SerializeField] private int m_bindingIndex;
            [SerializeField] private string m_displayName;
            [SerializeField] private TextMeshProUGUI m_actionNameText;
            [SerializeField] private TextMeshProUGUI m_bindingValueText;
            [SerializeField] private TextMeshProUGUI m_statusText;
            [SerializeField] private Button m_rebindButton;
            [SerializeField] private GameObject m_waitingRoot;

            public string ActionName
            {
                get { return m_actionName; }
            }

            public string BindingId
            {
                get { return m_bindingId; }
            }

            public int BindingIndex
            {
                get { return m_bindingIndex; }
            }

            public string DisplayName
            {
                get { return m_displayName; }
            }

            public TextMeshProUGUI ActionNameText
            {
                get { return m_actionNameText; }
            }

            public TextMeshProUGUI BindingValueText
            {
                get { return m_bindingValueText; }
            }

            public TextMeshProUGUI StatusText
            {
                get { return m_statusText; }
            }

            public Button RebindButton
            {
                get { return m_rebindButton; }
            }

            public GameObject WaitingRoot
            {
                get { return m_waitingRoot; }
            }
        }

        [Header("Binding Items")]
        [SerializeField] private BindingItem[] m_bindingItems;

        [Header("Labels")]
        [SerializeField] private string m_waitingLabel = "입력 대기 중...";
        [SerializeField] private string m_invalidBindingLabel = "Not Bound";
        [SerializeField] private string m_duplicateBindingLabel = "중복된 입력입니다.";

        private bool m_isInitialized;
        private int m_currentRebindingIndex = -1;
        private int m_statusBindingItemIndex = -1;
        private RebindResultType m_lastRebindResult = RebindResultType.Success;

        private void OnEnable()
        {
            Initialize();
            Refresh();

            if (App.SettingsManager != null)
            {
                App.SettingsManager.OnSettingChanged += Refresh;
            }
        }

        private void OnDisable()
        {
            CancelCurrentRebind();

            if (App.SettingsManager != null)
            {
                App.SettingsManager.OnSettingChanged -= Refresh;
            }
        }

        public void Refresh()
        {
            UpdateActionNameTexts();
            RefreshAllBindingTexts();
        }

        public void CancelCurrentRebind()
        {
            if (m_currentRebindingIndex < 0)
            {
                return;
            }

            if (App.SettingsManager != null)
            {
                App.SettingsManager.CancelInteractiveRebind();
                return;
            }

            int previousIndex = m_currentRebindingIndex;
            m_currentRebindingIndex = -1;
            SetButtonsInteractable(true);
            SetWaitingState(previousIndex, false);
            RefreshBindingText(previousIndex);
        }

        private void Initialize()
        {
            if (m_isInitialized)
            {
                return;
            }

            if (m_bindingItems == null)
            {
                m_bindingItems = Array.Empty<BindingItem>();
            }

            for (int i = 0; i < m_bindingItems.Length; i++)
            {
                int capturedIndex = i;
                BindingItem bindingItem = m_bindingItems[i];
                if (bindingItem == null)
                {
                    continue;
                }

                if (bindingItem.RebindButton != null)
                {
                    bindingItem.RebindButton.onClick.RemoveAllListeners();
                    bindingItem.RebindButton.onClick.AddListener(() => StartRebind(capturedIndex));
                }

                SetWaitingState(i, false);
            }

            m_isInitialized = true;
        }

        private void StartRebind(int bindingItemIndex)
        {
            if (m_currentRebindingIndex >= 0)
            {
                return;
            }

            if (App.SettingsManager == null)
            {
                return;
            }

            if (!IsValidBindingItemIndex(bindingItemIndex))
            {
                return;
            }

            BindingItem bindingItem = m_bindingItems[bindingItemIndex];
            if (bindingItem == null)
            {
                return;
            }

            ClearRebindStatus();
            m_currentRebindingIndex = bindingItemIndex;
            SetButtonsInteractable(false);
            SetWaitingState(bindingItemIndex, true);

            bool started = App.SettingsManager.StartInteractiveRebind(
                bindingItem.ActionName,
                bindingItem.BindingId,
                bindingItem.BindingIndex,
                OnRebindCanceled,
                OnRebindCompleted);

            if (!started)
            {
                m_currentRebindingIndex = -1;
                SetButtonsInteractable(true);
                SetWaitingState(bindingItemIndex, false);
                RefreshBindingText(bindingItemIndex);
            }
        }

        private void OnRebindCompleted(RebindResultType resultType)
        {
            int reboundIndex = m_currentRebindingIndex;
            m_currentRebindingIndex = -1;

            SetButtonsInteractable(true);
            SetWaitingState(reboundIndex, false);

            if (resultType == RebindResultType.Success)
            {
                ClearRebindStatus();
                Refresh();
                return;
            }

            m_statusBindingItemIndex = reboundIndex;
            m_lastRebindResult = resultType;
            RefreshBindingText(reboundIndex);
        }

        private void OnRebindCanceled()
        {
            int reboundIndex = m_currentRebindingIndex;
            m_currentRebindingIndex = -1;

            ClearRebindStatus();
            SetButtonsInteractable(true);
            SetWaitingState(reboundIndex, false);
            RefreshBindingText(reboundIndex);
        }

        private void UpdateActionNameTexts()
        {
            for (int i = 0; i < m_bindingItems.Length; i++)
            {
                BindingItem bindingItem = m_bindingItems[i];
                if (bindingItem == null || bindingItem.ActionNameText == null)
                {
                    continue;
                }

                bindingItem.ActionNameText.text = string.IsNullOrWhiteSpace(bindingItem.DisplayName)
                    ? bindingItem.ActionName
                    : bindingItem.DisplayName;
            }
        }

        private void RefreshAllBindingTexts()
        {
            for (int i = 0; i < m_bindingItems.Length; i++)
            {
                RefreshBindingText(i);
            }
        }

        private void RefreshBindingText(int bindingItemIndex)
        {
            if (!IsValidBindingItemIndex(bindingItemIndex))
            {
                return;
            }

            BindingItem bindingItem = m_bindingItems[bindingItemIndex];
            if (bindingItem == null)
            {
                return;
            }

            if (m_currentRebindingIndex == bindingItemIndex)
            {
                ApplyWaitingLabel(bindingItem);
                return;
            }

            string bindingText = string.Empty;
            if (App.SettingsManager != null)
            {
                bindingText = App.SettingsManager.GetBindingDisplayString(
                    bindingItem.ActionName,
                    bindingItem.BindingId,
                    bindingItem.BindingIndex);
            }

            if (string.IsNullOrWhiteSpace(bindingText))
            {
                bindingText = m_invalidBindingLabel;
            }

            if (bindingItem.BindingValueText != null)
            {
                bindingItem.BindingValueText.text = bindingText;
            }

            if (bindingItem.StatusText != null)
            {
                bindingItem.StatusText.text = GetStatusText(bindingItemIndex);
            }
        }

        private void SetWaitingState(int bindingItemIndex, bool isWaiting)
        {
            if (!IsValidBindingItemIndex(bindingItemIndex))
            {
                return;
            }

            BindingItem bindingItem = m_bindingItems[bindingItemIndex];
            if (bindingItem == null)
            {
                return;
            }

            if (bindingItem.WaitingRoot != null)
            {
                bindingItem.WaitingRoot.SetActive(isWaiting);
            }

            if (isWaiting)
            {
                ApplyWaitingLabel(bindingItem);
                return;
            }

            if (bindingItem.StatusText != null)
            {
                bindingItem.StatusText.text = GetStatusText(bindingItemIndex);
            }
        }

        private void ApplyWaitingLabel(BindingItem bindingItem)
        {
            if (bindingItem.BindingValueText != null)
            {
                bindingItem.BindingValueText.text = m_waitingLabel;
            }

            if (bindingItem.StatusText != null)
            {
                bindingItem.StatusText.text = m_waitingLabel;
            }
        }

        private void SetButtonsInteractable(bool isInteractable)
        {
            for (int i = 0; i < m_bindingItems.Length; i++)
            {
                BindingItem bindingItem = m_bindingItems[i];
                if (bindingItem == null || bindingItem.RebindButton == null)
                {
                    continue;
                }

                bindingItem.RebindButton.interactable = isInteractable;
            }
        }

        private bool IsValidBindingItemIndex(int bindingItemIndex)
        {
            return m_bindingItems != null && bindingItemIndex >= 0 && bindingItemIndex < m_bindingItems.Length;
        }

        private void ClearRebindStatus()
        {
            m_statusBindingItemIndex = -1;
            m_lastRebindResult = RebindResultType.Success;
        }

        private string GetStatusText(int bindingItemIndex)
        {
            if (m_statusBindingItemIndex != bindingItemIndex)
            {
                return string.Empty;
            }

            if (m_lastRebindResult == RebindResultType.DuplicateBinding)
            {
                return m_duplicateBindingLabel;
            }

            return string.Empty;
        }
    }
}
