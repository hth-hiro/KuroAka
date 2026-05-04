using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class OptionSettingItemUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI m_labelText;
        [SerializeField] private TextMeshProUGUI m_valueText;
        [SerializeField] private Button m_prevButton;
        [SerializeField] private Button m_nextButton;

        private string m_label;
        private string[] m_options = Array.Empty<string>();
        private string m_valueTextOverride = string.Empty;
        private int m_selectedIndex;
        private Action<int> m_onSelectionChanged;
        private bool m_isInitialized;

        private void Awake()
        {
            Initialize();
        }

        public void Setup(string label, string[] options, int selectedIndex, Action<int> onSelectionChanged)
        {
            Initialize();

            m_label = label;
            m_onSelectionChanged = onSelectionChanged;
            SetOptionsInternal(options);
            SetSelectedIndexInternal(selectedIndex);
            Refresh();
        }

        public void SetOptions(string[] options)
        {
            SetOptionsInternal(options);
            Refresh();
        }

        public void SetSelectedIndex(int selectedIndex)
        {
            SetSelectedIndexInternal(selectedIndex);
            Refresh();
        }

        public void SetInteractable(bool isInteractable)
        {
            if (m_prevButton != null)
            {
                m_prevButton.interactable = isInteractable;
            }

            if (m_nextButton != null)
            {
                m_nextButton.interactable = isInteractable;
            }
        }

        public void SetValueTextOverride(string valueTextOverride)
        {
            m_valueTextOverride = valueTextOverride ?? string.Empty;
            Refresh();
        }

        public void Refresh()
        {
            if (m_labelText != null)
            {
                m_labelText.text = m_label;
            }

            if (m_valueText != null)
            {
                m_valueText.text = string.IsNullOrEmpty(m_valueTextOverride) ? GetSelectedOptionText() : m_valueTextOverride;
            }
        }

        public void OnClickPrev()
        {
            if (m_options == null || m_options.Length == 0)
            {
                Refresh();
                return;
            }

            m_selectedIndex = GetPrevWrappedIndex(m_selectedIndex, m_options.Length);
            Refresh();
            m_onSelectionChanged?.Invoke(m_selectedIndex);
        }

        public void OnClickNext()
        {
            if (m_options == null || m_options.Length == 0)
            {
                Refresh();
                return;
            }

            m_selectedIndex = GetNextWrappedIndex(m_selectedIndex, m_options.Length);
            Refresh();
            m_onSelectionChanged?.Invoke(m_selectedIndex);
        }

        private void Initialize()
        {
            if (m_isInitialized)
            {
                return;
            }

            if (m_prevButton != null)
            {
                m_prevButton.onClick.RemoveListener(OnClickPrev);
                m_prevButton.onClick.AddListener(OnClickPrev);
            }

            if (m_nextButton != null)
            {
                m_nextButton.onClick.RemoveListener(OnClickNext);
                m_nextButton.onClick.AddListener(OnClickNext);
            }

            m_isInitialized = true;
        }

        private void SetOptionsInternal(string[] options)
        {
            m_options = options ?? Array.Empty<string>();
            m_selectedIndex = ClampSelectedIndex(m_selectedIndex);
        }

        private void SetSelectedIndexInternal(int selectedIndex)
        {
            m_selectedIndex = ClampSelectedIndex(selectedIndex);
        }

        private int ClampSelectedIndex(int selectedIndex)
        {
            if (m_options == null || m_options.Length == 0)
            {
                return 0;
            }

            if (selectedIndex < 0)
            {
                return 0;
            }

            if (selectedIndex >= m_options.Length)
            {
                return m_options.Length - 1;
            }

            return selectedIndex;
        }

        private string GetSelectedOptionText()
        {
            if (m_options == null || m_options.Length == 0)
            {
                return string.Empty;
            }

            int safeIndex = ClampSelectedIndex(m_selectedIndex);
            string option = m_options[safeIndex];
            return option ?? string.Empty;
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