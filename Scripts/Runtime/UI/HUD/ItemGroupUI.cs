using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class ItemGroupUI : MonoBehaviour
    {
        private const string k_iconChildName = "Icon";
        private const string k_skillIconChildName = "SkillIcon";
        private const string k_cooldownFillChildName = "CooldownFill";
        private const string k_cooldownTextChildName = "CooldownText";
        private const string k_amountTextChildName = "AmountText";

        private sealed class SlotUI
        {
            public RectTransform Root;
            public Image SkillIcon;
            public Image CooldownFill;
            public TextMeshProUGUI CooldownText;
            public TextMeshProUGUI AmountText;
        }

        [SerializeField] private RectTransform m_slotsRoot;
        [SerializeField] private bool m_showAmountTextWhenCountIsOne = true;

        private readonly SlotUI[] m_slotUIs = new SlotUI[PlayerCharmController.SlotCount];

        private IPlayerCharmReadModel m_readModel;
        private bool m_isBound;

        private void Awake()
        {
            CacheReferences();
            CacheSlotUIs();
        }

        private void OnEnable()
        {
            CacheReferences();
            CacheSlotUIs();
            TryBind();
            RefreshView();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Update()
        {
            if (!m_isBound)
            {
                TryBind();
                if (!m_isBound)
                {
                    return;
                }

                RefreshView();
            }

            RefreshCooldownVisuals();
        }

        private void CacheReferences()
        {
            if (m_slotsRoot == null)
            {
                m_slotsRoot = transform as RectTransform;
            }
        }

        private void CacheSlotUIs()
        {
            if (m_slotsRoot == null)
            {
                return;
            }

            for (int i = 0; i < m_slotUIs.Length; i++)
            {
                Transform slotTransform = i < m_slotsRoot.childCount ? m_slotsRoot.GetChild(i) : null;
                if (slotTransform == null)
                {
                    m_slotUIs[i] = null;
                    continue;
                }

                m_slotUIs[i] = CreateSlotUI(slotTransform as RectTransform);
            }
        }

        private SlotUI CreateSlotUI(RectTransform slotRoot)
        {
            SlotUI slotUI = new SlotUI();
            slotUI.Root = slotRoot;
            slotUI.SkillIcon = FindSlotIconImage(slotRoot);
            slotUI.CooldownFill = FindImageByName(slotRoot, k_cooldownFillChildName);
            slotUI.CooldownText = FindTextByName(slotRoot, k_cooldownTextChildName);
            slotUI.AmountText = FindTextByName(slotRoot, k_amountTextChildName);
            return slotUI;
        }

        private Image FindSlotIconImage(Transform rootTransform)
        {
            Image iconImage = FindImageByName(rootTransform, k_iconChildName);
            if (iconImage != null)
            {
                return iconImage;
            }

            return FindImageByName(rootTransform, k_skillIconChildName);
        }

        private void TryBind()
        {
            if (m_isBound)
            {
                return;
            }

            PlayerCharmController playerCharmController = PlayerCharmController.Instance;
            if (playerCharmController == null)
            {
                return;
            }

            m_readModel = playerCharmController;
            m_readModel.OnCharmStateChanged += HandleCharmStateChanged;
            m_isBound = true;
        }

        private void Unbind()
        {
            if (!m_isBound || m_readModel == null)
            {
                m_readModel = null;
                m_isBound = false;
                return;
            }

            m_readModel.OnCharmStateChanged -= HandleCharmStateChanged;
            m_readModel = null;
            m_isBound = false;
        }

        private void HandleCharmStateChanged()
        {
            RefreshView();
        }

        private void RefreshView()
        {
            RefreshSlotContents();
            RefreshCooldownVisuals();
        }

        private void RefreshSlotContents()
        {
            int slotCount = GetBoundSlotCount();
            for (int i = 0; i < slotCount; i++)
            {
                RefreshSlotContent(i);
            }

            for (int i = slotCount; i < m_slotUIs.Length; i++)
            {
                ClearSlotVisual(m_slotUIs[i]);
            }
        }

        private void RefreshSlotContent(int slotIndex)
        {
            SlotUI slotUI = m_slotUIs[slotIndex];
            if (slotUI == null)
            {
                return;
            }

            ShopItem shopItem = null;
            bool hasShopItem = m_readModel != null && m_readModel.TryGetSlotShopItem(slotIndex, out shopItem) && shopItem != null;
            int count = m_readModel != null ? m_readModel.GetSlotCount(slotIndex) : 0;
            if (!hasShopItem || count <= 0)
            {
                shopItem = null;
                count = 0;
            }

            if (slotUI.SkillIcon != null)
            {
                slotUI.SkillIcon.sprite = hasShopItem ? shopItem.Icon : null;
                slotUI.SkillIcon.enabled = hasShopItem && shopItem.Icon != null;
                slotUI.SkillIcon.color = Color.white;
            }

            if (slotUI.AmountText != null)
            {
                bool shouldShowAmount = count > 1 || (count == 1 && m_showAmountTextWhenCountIsOne);
                slotUI.AmountText.gameObject.SetActive(shouldShowAmount);
                slotUI.AmountText.text = shouldShowAmount ? string.Format("x{0}", count) : string.Empty;
            }
        }

        private void RefreshCooldownVisuals()
        {
            int slotCount = GetBoundSlotCount();
            for (int i = 0; i < slotCount; i++)
            {
                RefreshCooldownVisual(i);
            }

            for (int i = slotCount; i < m_slotUIs.Length; i++)
            {
                HideCooldownVisual(m_slotUIs[i]);
            }
        }

        private void RefreshCooldownVisual(int slotIndex)
        {
            SlotUI slotUI = m_slotUIs[slotIndex];
            if (slotUI == null)
            {
                return;
            }

            ShopItem shopItem = null;
            bool hasShopItem = m_readModel != null && m_readModel.TryGetSlotShopItem(slotIndex, out shopItem) && shopItem != null;
            bool isCooldownVisible = hasShopItem
                && m_readModel != null
                && m_readModel.IsSharedUseLocked
                && m_readModel.LastUsedSlotIndex == slotIndex
                && m_readModel.SharedUseDurationSeconds > 0f;

            if (slotUI.CooldownFill != null)
            {
                slotUI.CooldownFill.gameObject.SetActive(isCooldownVisible);
                if (isCooldownVisible)
                {
                    float fillAmount = Mathf.Clamp01(m_readModel.SharedUseRemainingSeconds / m_readModel.SharedUseDurationSeconds);
                    slotUI.CooldownFill.fillAmount = fillAmount;
                }
            }

            if (slotUI.CooldownText != null)
            {
                slotUI.CooldownText.gameObject.SetActive(isCooldownVisible);
                slotUI.CooldownText.text = isCooldownVisible
                    ? string.Format("{0:0.0}", Mathf.Max(0f, m_readModel.SharedUseRemainingSeconds))
                    : string.Empty;
            }
        }

        private Image FindImageByName(Transform rootTransform, string childName)
        {
            Transform childTransform = FindChildRecursive(rootTransform, childName);
            return childTransform != null ? childTransform.GetComponent<Image>() : null;
        }

        private TextMeshProUGUI FindTextByName(Transform rootTransform, string childName)
        {
            Transform childTransform = FindChildRecursive(rootTransform, childName);
            return childTransform != null ? childTransform.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        }

        private Transform FindChildRecursive(Transform parentTransform, string childName)
        {
            if (parentTransform == null)
            {
                return null;
            }

            if (parentTransform.name == childName)
            {
                return parentTransform;
            }

            for (int i = 0; i < parentTransform.childCount; i++)
            {
                Transform foundTransform = FindChildRecursive(parentTransform.GetChild(i), childName);
                if (foundTransform != null)
                {
                    return foundTransform;
                }
            }

            return null;
        }

        private int GetBoundSlotCount()
        {
            if (m_readModel == null)
            {
                return m_slotUIs.Length;
            }

            return Mathf.Min(m_slotUIs.Length, Mathf.Max(0, m_readModel.SlotCount));
        }

        private void ClearSlotVisual(SlotUI slotUI)
        {
            if (slotUI == null)
            {
                return;
            }

            if (slotUI.SkillIcon != null)
            {
                slotUI.SkillIcon.sprite = null;
                slotUI.SkillIcon.enabled = false;
                slotUI.SkillIcon.color = Color.white;
            }

            if (slotUI.AmountText != null)
            {
                slotUI.AmountText.gameObject.SetActive(false);
                slotUI.AmountText.text = string.Empty;
            }

            HideCooldownVisual(slotUI);
        }

        private void HideCooldownVisual(SlotUI slotUI)
        {
            if (slotUI == null)
            {
                return;
            }

            if (slotUI.CooldownFill != null)
            {
                slotUI.CooldownFill.gameObject.SetActive(false);
            }

            if (slotUI.CooldownText != null)
            {
                slotUI.CooldownText.gameObject.SetActive(false);
                slotUI.CooldownText.text = string.Empty;
            }
        }
    }
}
