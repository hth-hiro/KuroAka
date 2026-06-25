using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KuroAka
{
    public class DialoguePanel : MonoBehaviour
    {
        [Serializable]
        private sealed class DialogueEntry
        {
            [SerializeField] private string m_title;
            [SerializeField] private string m_subtitle;
            [SerializeField]
            [TextArea]
            private string m_description;
            [SerializeField] private Sprite m_portrait;
            [SerializeField] private bool m_isUnlocked = true;

            public string Title
            {
                get { return m_title; }
            }

            public string Name
            {
                get { return m_subtitle; }
            }

            public string Description
            {
                get { return m_description; }
            }

            public Sprite Portrait
            {
                get { return m_portrait; }
            }

            public bool IsUnlocked
            {
                get { return m_isUnlocked; }
            }
        }

        private const int k_noSelectionIndex = -1;

        [Header("Scene References")]
        [SerializeField] private RectTransform m_storyButtonsRoot;
        [SerializeField] private Button[] m_storyButtons;
        [SerializeField] private TextMeshProUGUI m_titleText;
        [SerializeField] private TextMeshProUGUI m_subtitleText;
        [SerializeField] private TextMeshProUGUI m_descriptionText;
        [SerializeField] private Image m_profileImage;

        [Header("View")]
        [SerializeField] private int m_defaultSelectedIndex;
        [SerializeField] private Color m_selectedButtonColor = Color.white;
        [SerializeField] private float m_selectedScaleMultiplier = 1.1f;

        [Header("Data")]
        [SerializeField] private DialogueEntry[] m_dialogueEntries;

        private int m_selectedIndex = k_noSelectionIndex;
        private UnityAction[] m_storyButtonActions;
        private Image[] m_storyButtonImages;
        private Color[] m_defaultButtonColors;
        private Vector3[] m_defaultButtonScales;
        private bool m_hasCachedDefaultButtonVisuals;

        private void Awake()
        {
            CacheSceneReferences();
            CacheStoryButtons();
        }

        private void OnEnable()
        {
            CacheSceneReferences();
            CacheStoryButtons();
            BindButtons();
            ResetSelection();
            RefreshView();
        }

        private void OnDisable()
        {
            UnbindButtons();
        }

        public void RefreshView()
        {
            RefreshStoryButtons();
            RefreshSelectedEntry();
            RefreshButtonVisuals();
        }

        private void BindButtons()
        {
            if (m_storyButtons == null)
            {
                return;
            }

            if (m_storyButtonActions == null || m_storyButtonActions.Length != m_storyButtons.Length)
            {
                m_storyButtonActions = new UnityAction[m_storyButtons.Length];
            }

            for (int i = 0; i < m_storyButtons.Length; i++)
            {
                Button storyButton = m_storyButtons[i];
                if (storyButton == null)
                {
                    continue;
                }

                int buttonIndex = i;
                UnityAction storyButtonAction = m_storyButtonActions[i];
                if (storyButtonAction != null)
                {
                    storyButton.onClick.RemoveListener(storyButtonAction);
                }

                storyButtonAction = delegate
                {
                    OnClickStoryButton(buttonIndex);
                };

                m_storyButtonActions[i] = storyButtonAction;
                storyButton.onClick.AddListener(storyButtonAction);
            }
        }

        private void UnbindButtons()
        {
            if (m_storyButtons == null)
            {
                return;
            }

            for (int i = 0; i < m_storyButtons.Length; i++)
            {
                if (m_storyButtons[i] != null && m_storyButtonActions != null && i < m_storyButtonActions.Length && m_storyButtonActions[i] != null)
                {
                    m_storyButtons[i].onClick.RemoveListener(m_storyButtonActions[i]);
                }
            }
        }

        private void CacheSceneReferences()
        {
            if (m_storyButtonsRoot == null)
            {
                m_storyButtonsRoot = FindChildComponent<RectTransform>("StoryButtons");
            }

            if (m_titleText == null)
            {
                m_titleText = FindTextComponent("Title");
            }

            if (m_subtitleText == null)
            {
                m_subtitleText = FindTextComponent("Name");
                if (m_subtitleText == null)
                {
                    m_subtitleText = FindTextComponent("StotySubtitleText");
                }
            }

            if (m_descriptionText == null)
            {
                m_descriptionText = FindTextComponent("Description");
            }

            if (m_profileImage == null)
            {
                m_profileImage = FindChildComponent<Image>("ProfileImage");
                if (m_profileImage == null)
                {
                    m_profileImage = FindChildComponent<Image>("Image");
                }
            }
        }

        private void CacheStoryButtons()
        {
            if (m_storyButtons == null || m_storyButtons.Length == 0)
            {
                if (m_storyButtonsRoot == null)
                {
                    m_storyButtons = Array.Empty<Button>();
                    m_storyButtonImages = Array.Empty<Image>();
                    m_defaultButtonColors = Array.Empty<Color>();
                    m_defaultButtonScales = Array.Empty<Vector3>();
                    return;
                }

                int childCount = m_storyButtonsRoot.childCount;
                m_storyButtons = new Button[childCount];
                for (int i = 0; i < childCount; i++)
                {
                    m_storyButtons[i] = m_storyButtonsRoot.GetChild(i).GetComponent<Button>();
                }
            }

            int buttonCount = m_storyButtons.Length;
            if (m_storyButtonImages == null || m_storyButtonImages.Length != buttonCount)
            {
                m_storyButtonImages = new Image[buttonCount];
                m_hasCachedDefaultButtonVisuals = false;
            }

            if (m_defaultButtonColors == null || m_defaultButtonColors.Length != buttonCount)
            {
                m_defaultButtonColors = new Color[buttonCount];
                m_hasCachedDefaultButtonVisuals = false;
            }

            if (m_defaultButtonScales == null || m_defaultButtonScales.Length != buttonCount)
            {
                m_defaultButtonScales = new Vector3[buttonCount];
                m_hasCachedDefaultButtonVisuals = false;
            }

            for (int i = 0; i < buttonCount; i++)
            {
                Button storyButton = m_storyButtons[i];
                if (storyButton == null)
                {
                    continue;
                }

                Image buttonImage = storyButton.targetGraphic as Image;
                m_storyButtonImages[i] = buttonImage;
                if (!m_hasCachedDefaultButtonVisuals)
                {
                    m_defaultButtonColors[i] = buttonImage != null ? buttonImage.color : Color.white;
                    m_defaultButtonScales[i] = storyButton.transform.localScale;
                }
            }

            m_hasCachedDefaultButtonVisuals = true;
        }

        private void ResetSelection()
        {
            if (CanSelectEntry(m_defaultSelectedIndex))
            {
                m_selectedIndex = m_defaultSelectedIndex;
                return;
            }

            m_selectedIndex = GetFirstSelectableEntryIndex();
        }

        private void RefreshStoryButtons()
        {
            if (m_storyButtons == null)
            {
                return;
            }

            for (int i = 0; i < m_storyButtons.Length; i++)
            {
                Button storyButton = m_storyButtons[i];
                if (storyButton == null)
                {
                    continue;
                }

                bool hasEntry = HasEntry(i);
                storyButton.gameObject.SetActive(hasEntry);
                if (!hasEntry)
                {
                    continue;
                }

                storyButton.interactable = IsEntryUnlocked(i);
            }

            if (!CanSelectEntry(m_selectedIndex))
            {
                m_selectedIndex = GetFirstSelectableEntryIndex();
            }
        }

        private void RefreshSelectedEntry()
        {
            DialogueEntry selectedEntry = GetEntry(m_selectedIndex);
            SetText(m_titleText, selectedEntry != null ? selectedEntry.Title : string.Empty);
            SetText(m_subtitleText, selectedEntry != null ? selectedEntry.Name : string.Empty);
            SetText(m_descriptionText, selectedEntry != null ? selectedEntry.Description : string.Empty);

            if (m_profileImage != null)
            {
                m_profileImage.sprite = selectedEntry != null ? selectedEntry.Portrait : null;
                m_profileImage.enabled = selectedEntry != null && selectedEntry.Portrait != null;
                m_profileImage.color = Color.white;
            }
        }

        private void RefreshButtonVisuals()
        {
            if (m_storyButtons == null)
            {
                return;
            }

            for (int i = 0; i < m_storyButtons.Length; i++)
            {
                Button storyButton = m_storyButtons[i];
                if (storyButton == null)
                {
                    continue;
                }

                if (m_defaultButtonScales != null && i < m_defaultButtonScales.Length)
                {
                    storyButton.transform.localScale = m_defaultButtonScales[i];
                }

                if (!HasEntry(i))
                {
                    continue;
                }

                if (!storyButton.interactable)
                {
                    continue;
                }

                Image buttonImage = m_storyButtonImages != null && i < m_storyButtonImages.Length ? m_storyButtonImages[i] : null;
                if (buttonImage != null && m_defaultButtonColors != null && i < m_defaultButtonColors.Length)
                {
                    buttonImage.color = i == m_selectedIndex ? m_selectedButtonColor : m_defaultButtonColors[i];
                }

                if (i == m_selectedIndex)
                {
                    storyButton.transform.localScale = GetSelectedButtonScale(i);
                }
            }
        }

        private void OnClickStoryButton(int buttonIndex)
        {
            if (!CanSelectEntry(buttonIndex))
            {
                return;
            }

            m_selectedIndex = buttonIndex;
            RefreshView();
        }

        private int GetFirstSelectableEntryIndex()
        {
            int visibleEntryCount = GetVisibleEntryCount();
            for (int i = 0; i < visibleEntryCount; i++)
            {
                if (CanSelectEntry(i))
                {
                    return i;
                }
            }

            return k_noSelectionIndex;
        }

        private int GetVisibleEntryCount()
        {
            if (m_dialogueEntries == null || m_storyButtons == null)
            {
                return 0;
            }

            return Mathf.Min(m_dialogueEntries.Length, m_storyButtons.Length);
        }

        private bool HasEntry(int entryIndex)
        {
            DialogueEntry entry = GetEntry(entryIndex);
            return entry != null;
        }

        private bool IsEntryUnlocked(int entryIndex)
        {
            DialogueEntry entry = GetEntry(entryIndex);
            return entry != null && entry.IsUnlocked;
        }

        private bool CanSelectEntry(int entryIndex)
        {
            return HasEntry(entryIndex) && IsEntryUnlocked(entryIndex);
        }

        private DialogueEntry GetEntry(int entryIndex)
        {
            if (m_dialogueEntries == null || entryIndex < 0 || entryIndex >= GetVisibleEntryCount())
            {
                return null;
            }

            return m_dialogueEntries[entryIndex];
        }

        private Vector3 GetSelectedButtonScale(int buttonIndex)
        {
            if (m_defaultButtonScales == null || buttonIndex < 0 || buttonIndex >= m_defaultButtonScales.Length)
            {
                return Vector3.one * m_selectedScaleMultiplier;
            }

            return m_defaultButtonScales[buttonIndex] * m_selectedScaleMultiplier;
        }

        private Transform FindChildTransform(string childName)
        {
            return FindChildTransformRecursive(transform, childName);
        }

        private Transform FindChildTransformRecursive(Transform parentTransform, string childName)
        {
            if (parentTransform.name == childName)
            {
                return parentTransform;
            }

            for (int i = 0; i < parentTransform.childCount; i++)
            {
                Transform matchingChildTransform = FindChildTransformRecursive(parentTransform.GetChild(i), childName);
                if (matchingChildTransform != null)
                {
                    return matchingChildTransform;
                }
            }

            return null;
        }

        private T FindChildComponent<T>(string childName) where T : Component
        {
            Transform childTransform = FindChildTransform(childName);
            return childTransform != null ? childTransform.GetComponent<T>() : null;
        }

        private TextMeshProUGUI FindTextComponent(string childName)
        {
            Transform childTransform = FindChildTransform(childName);
            return childTransform != null ? childTransform.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        }

        private void SetText(TextMeshProUGUI textComponent, string value)
        {
            if (textComponent != null)
            {
                textComponent.text = value;
            }
        }
    }
}
