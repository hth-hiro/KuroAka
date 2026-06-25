using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KuroAka
{
    public class EnemyProfilePanel : MonoBehaviour
    {
        [Serializable]
        private class ThumbnailItem
        {
            [SerializeField] private Button m_button;
            [SerializeField] private RectTransform m_root;
            [SerializeField] private Image m_thumbnailImage;
            [SerializeField] private Graphic m_highlightTarget;
            [SerializeField] private GameObject m_selectedStateObject;

            public Button Button
            {
                get { return m_button; }
            }

            public RectTransform Root
            {
                get { return m_root; }
            }

            public Image ThumbnailImage
            {
                get { return m_thumbnailImage; }
            }

            public Graphic HighlightTarget
            {
                get { return m_highlightTarget; }
            }

            public GameObject SelectedStateObject
            {
                get { return m_selectedStateObject; }
            }
        }

        [Header("Navigation Buttons")]
        [SerializeField] private Button m_previousButton;
        [SerializeField] private Button m_nextButton;

        [Header("Enemy Tabs")]
        [SerializeField] private GameObject[] m_tabRoots;
        [SerializeField] private int m_defaultTabIndex;

        [Header("Thumbnail Preview")]
        [SerializeField] private ThumbnailItem[] m_thumbnailItems;
        [SerializeField] private RectTransform[] m_thumbnailSlots;
        [SerializeField] private int m_centerSlotIndex = 1;
        [SerializeField] private bool m_hideThumbnailsOutsideVisibleSlots = true;
        [SerializeField] private Color m_thumbnailNormalColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        [SerializeField] private Color m_thumbnailSelectedColor = Color.white;

        private int m_currentTabIndex = -1;
        private UnityAction[] m_thumbnailClickActions;
        private Image[] m_profileImages;

        public int CurrentTabIndex
        {
            get { return m_currentTabIndex; }
        }

        private void OnEnable()
        {
            BindButtons();
            SyncThumbnailSprites();
            ResetToDefaultTab();
        }

        private void OnDisable()
        {
            UnbindButtons();
        }

        public void ShowNextTab()
        {
            if (!HasAnyTab())
            {
                return;
            }

            ShowTab(m_currentTabIndex + 1);
        }

        public void ShowPreviousTab()
        {
            if (!HasAnyTab())
            {
                return;
            }

            ShowTab(m_currentTabIndex - 1);
        }

        public void ShowTab(int tabIndex)
        {
            if (!HasAnyTab())
            {
                m_currentTabIndex = -1;
                RefreshNavigationButtons();
                RefreshThumbnails();
                return;
            }

            m_currentTabIndex = NormalizeTabIndex(tabIndex);
            RefreshTabs();
            RefreshNavigationButtons();
            RefreshThumbnails();
        }

        public void ResetToDefaultTab()
        {
            if (!HasAnyTab())
            {
                m_currentTabIndex = -1;
                RefreshNavigationButtons();
                RefreshThumbnails();
                KuLogger.LogWarning("EnemyProfileTabController: No enemy tabs are configured.");
                return;
            }

            ShowTab(m_defaultTabIndex);
        }

        public void SyncThumbnailSprites()
        {
            CacheProfileImages();

            if (m_thumbnailItems == null)
            {
                return;
            }

            for (int i = 0; i < m_thumbnailItems.Length; i++)
            {
                ThumbnailItem thumbnailItem = m_thumbnailItems[i];
                if (thumbnailItem == null)
                {
                    continue;
                }

                Image thumbnailImage = GetThumbnailImage(thumbnailItem);
                if (thumbnailImage == null)
                {
                    continue;
                }

                Image profileImage = GetProfileImage(i);
                thumbnailImage.sprite = profileImage != null ? profileImage.sprite : null;
            }
        }

        private void BindButtons()
        {
            m_previousButton.onClick.RemoveListener(ShowPreviousTab);
            m_previousButton.onClick.AddListener(ShowPreviousTab);
            m_nextButton.onClick.RemoveListener(ShowNextTab);
            m_nextButton.onClick.AddListener(ShowNextTab);
            BindThumbnailButtons();
        }

        private void UnbindButtons()
        {
            m_previousButton.onClick.RemoveListener(ShowPreviousTab);
            m_nextButton.onClick.RemoveListener(ShowNextTab);
            UnbindThumbnailButtons();
        }

        private void RefreshTabs()
        {
            for (int i = 0; i < m_tabRoots.Length; i++)
            {
                bool isActive = i == m_currentTabIndex;
                m_tabRoots[i].SetActive(isActive);
            }
        }

        private void RefreshNavigationButtons()
        {
            bool isInteractable = m_tabRoots != null && m_tabRoots.Length > 1;
            m_previousButton.interactable = isInteractable;
            m_nextButton.interactable = isInteractable;
        }

        private void RefreshThumbnails()
        {
            if (m_thumbnailItems == null)
            {
                return;
            }

            for (int i = 0; i < m_thumbnailItems.Length; i++)
            {
                ThumbnailItem thumbnailItem = m_thumbnailItems[i];
                if (thumbnailItem == null)
                {
                    continue;
                }

                bool isSelected = i == m_currentTabIndex;
                Graphic highlightTarget = GetHighlightTarget(thumbnailItem);
                if (highlightTarget != null)
                {
                    highlightTarget.color = isSelected ? m_thumbnailSelectedColor : m_thumbnailNormalColor;
                }

                if (thumbnailItem.SelectedStateObject != null)
                {
                    thumbnailItem.SelectedStateObject.SetActive(isSelected);
                }
            }

            RefreshThumbnailCarouselLayout();
        }

        private void RefreshThumbnailCarouselLayout()
        {
            if (!HasAnyTab())
            {
                return;
            }

            if (m_thumbnailItems == null || m_thumbnailSlots == null || m_thumbnailSlots.Length == 0)
            {
                return;
            }

            int slotCount = m_thumbnailSlots.Length;
            int centerSlotIndex = Mathf.Clamp(m_centerSlotIndex, 0, slotCount - 1);
            int leftVisibleCount = centerSlotIndex;
            int rightVisibleCount = slotCount - centerSlotIndex - 1;

            for (int i = 0; i < m_thumbnailItems.Length; i++)
            {
                ThumbnailItem thumbnailItem = m_thumbnailItems[i];
                if (thumbnailItem == null || thumbnailItem.Root == null)
                {
                    continue;
                }

                int slotIndex = GetSlotIndexForThumbnail(i, centerSlotIndex, leftVisibleCount, rightVisibleCount);
                if (slotIndex < 0 || slotIndex >= slotCount)
                {
                    if (m_hideThumbnailsOutsideVisibleSlots)
                    {
                        thumbnailItem.Root.gameObject.SetActive(false);
                    }
                    continue;
                }

                thumbnailItem.Root.gameObject.SetActive(true);
                ApplyThumbnailToSlot(thumbnailItem.Root, m_thumbnailSlots[slotIndex]);
                thumbnailItem.Root.SetSiblingIndex(slotIndex);
            }

            ThumbnailItem currentThumbnailItem = GetThumbnailItem(m_currentTabIndex);
            if (currentThumbnailItem != null && currentThumbnailItem.Root != null)
            {
                currentThumbnailItem.Root.SetAsLastSibling();
            }
        }

        private void BindThumbnailButtons()
        {
            UnbindThumbnailButtons();

            if (m_thumbnailItems == null)
            {
                return;
            }

            m_thumbnailClickActions = new UnityAction[m_thumbnailItems.Length];
            for (int i = 0; i < m_thumbnailItems.Length; i++)
            {
                ThumbnailItem thumbnailItem = m_thumbnailItems[i];
                if (thumbnailItem == null || thumbnailItem.Button == null)
                {
                    continue;
                }

                int tabIndex = i;
                UnityAction clickAction = () => ShowTab(tabIndex);
                m_thumbnailClickActions[i] = clickAction;
                thumbnailItem.Button.onClick.AddListener(clickAction);
            }

            ValidateThumbnailConfiguration();
        }

        private void UnbindThumbnailButtons()
        {
            if (m_thumbnailItems == null || m_thumbnailClickActions == null)
            {
                return;
            }

            int count = Mathf.Min(m_thumbnailItems.Length, m_thumbnailClickActions.Length);
            for (int i = 0; i < count; i++)
            {
                ThumbnailItem thumbnailItem = m_thumbnailItems[i];
                UnityAction clickAction = m_thumbnailClickActions[i];
                if (thumbnailItem == null || thumbnailItem.Button == null || clickAction == null)
                {
                    continue;
                }

                thumbnailItem.Button.onClick.RemoveListener(clickAction);
            }

            m_thumbnailClickActions = null;
        }

        private void ValidateThumbnailConfiguration()
        {
            if (m_thumbnailItems == null || m_thumbnailItems.Length == 0)
            {
                return;
            }

            if (m_tabRoots == null || m_thumbnailItems.Length != m_tabRoots.Length)
            {
                int tabCount = m_tabRoots == null ? 0 : m_tabRoots.Length;
                KuLogger.LogWarning(string.Format(
                    "EnemyProfileTabController: Tab count ({0}) and thumbnail count ({1}) do not match.",
                    tabCount,
                    m_thumbnailItems.Length));
            }

            if (m_thumbnailSlots == null || m_thumbnailSlots.Length == 0)
            {
                KuLogger.LogWarning("EnemyProfileTabController: Thumbnail slots are not configured.");
            }
        }

        private void CacheProfileImages()
        {
            if (m_tabRoots == null)
            {
                m_profileImages = null;
                return;
            }

            if (m_profileImages == null || m_profileImages.Length != m_tabRoots.Length)
            {
                m_profileImages = new Image[m_tabRoots.Length];
            }

            for (int i = 0; i < m_tabRoots.Length; i++)
            {
                m_profileImages[i] = FindProfileImage(m_tabRoots[i]);
            }
        }

        private bool HasAnyTab()
        {
            return m_tabRoots != null && m_tabRoots.Length > 0;
        }

        private Image GetProfileImage(int tabIndex)
        {
            if (m_profileImages == null || tabIndex < 0 || tabIndex >= m_profileImages.Length)
            {
                return null;
            }

            return m_profileImages[tabIndex];
        }

        private ThumbnailItem GetThumbnailItem(int tabIndex)
        {
            if (m_thumbnailItems == null || tabIndex < 0 || tabIndex >= m_thumbnailItems.Length)
            {
                return null;
            }

            return m_thumbnailItems[tabIndex];
        }

        private Image GetThumbnailImage(ThumbnailItem thumbnailItem)
        {
            if (thumbnailItem.ThumbnailImage != null)
            {
                return thumbnailItem.ThumbnailImage;
            }

            if (thumbnailItem.Button == null)
            {
                return null;
            }

            return thumbnailItem.Button.targetGraphic as Image;
        }

        private Graphic GetHighlightTarget(ThumbnailItem thumbnailItem)
        {
            if (thumbnailItem.HighlightTarget != null)
            {
                return thumbnailItem.HighlightTarget;
            }

            if (thumbnailItem.Button == null)
            {
                return null;
            }

            return thumbnailItem.Button.targetGraphic;
        }

        private Image FindProfileImage(GameObject tabRoot)
        {
            if (tabRoot == null)
            {
                return null;
            }

            Image[] images = tabRoot.GetComponentsInChildren<Image>(true);
            Image fallbackImage = null;

            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image == null)
                {
                    continue;
                }

                if (image.gameObject.name == "ProfileImage")
                {
                    return image;
                }

                if (fallbackImage == null && image.sprite != null)
                {
                    fallbackImage = image;
                }
            }

            return fallbackImage;
        }

        private void ApplyThumbnailToSlot(RectTransform thumbnailRoot, RectTransform slot)
        {
            RectTransform parentRectTransform = thumbnailRoot.parent as RectTransform;
            RectTransform slotParentRectTransform = slot.parent as RectTransform;
            if (parentRectTransform != null && slotParentRectTransform != null && parentRectTransform == slotParentRectTransform)
            {
                thumbnailRoot.anchoredPosition = slot.anchoredPosition;
                thumbnailRoot.localScale = slot.localScale;
                thumbnailRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, slot.rect.width);
                thumbnailRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, slot.rect.height);
                return;
            }

            if (parentRectTransform != null)
            {
                Vector3 localPosition = parentRectTransform.InverseTransformPoint(slot.position);
                thumbnailRoot.localPosition = localPosition;
                thumbnailRoot.localRotation = Quaternion.identity;
                thumbnailRoot.localScale = slot.localScale;
                thumbnailRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, slot.rect.width);
                thumbnailRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, slot.rect.height);
                return;
            }

            thumbnailRoot.position = slot.position;
            thumbnailRoot.rotation = slot.rotation;
            thumbnailRoot.localScale = slot.localScale;
        }

        private int GetSlotIndexForThumbnail(int thumbnailIndex, int centerSlotIndex, int leftVisibleCount, int rightVisibleCount)
        {
            if (thumbnailIndex == m_currentTabIndex)
            {
                return centerSlotIndex;
            }

            int previousDistance = GetWrappedPreviousDistance(thumbnailIndex);
            if (previousDistance > 0 && previousDistance <= leftVisibleCount)
            {
                return centerSlotIndex - previousDistance;
            }

            int nextDistance = GetWrappedNextDistance(thumbnailIndex);
            if (nextDistance > 0 && nextDistance <= rightVisibleCount)
            {
                return centerSlotIndex + nextDistance;
            }

            return -1;
        }

        private int GetWrappedPreviousDistance(int thumbnailIndex)
        {
            int tabCount = m_tabRoots.Length;
            return (m_currentTabIndex - thumbnailIndex + tabCount) % tabCount;
        }

        private int GetWrappedNextDistance(int thumbnailIndex)
        {
            int tabCount = m_tabRoots.Length;
            return (thumbnailIndex - m_currentTabIndex + tabCount) % tabCount;
        }

        private int NormalizeTabIndex(int tabIndex)
        {
            int tabCount = m_tabRoots.Length;
            int normalizedIndex = tabIndex % tabCount;
            if (normalizedIndex < 0)
            {
                normalizedIndex += tabCount;
            }

            return normalizedIndex;
        }
    }
}