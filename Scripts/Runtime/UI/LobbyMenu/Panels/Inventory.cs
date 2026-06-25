using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KuroAka
{
    public class Inventory : MonoBehaviour
    {
        private const string k_iconChildName = "Icon";
        private const string k_countTextChildName = "CountText";

        private sealed class SlotView
        {
            public RectTransform Root;
            public Image Background;
            public Image Icon;
            public TextMeshProUGUI CountText;
        }

        private enum DragSourceType
        {
            None,
            Inventory,
            Equip,
        }

        [Header("Scene References")]
        [SerializeField] private RectTransform m_inventoryRoot;
        [SerializeField] private RectTransform m_slotsRoot;
        [SerializeField] private EquipLimitBar m_equipLimitBar;
        [SerializeField] private GameObject m_equipLimitAmountRoot;
        [SerializeField] private GameObject m_buyRoot;
        [SerializeField] private TextMeshProUGUI m_itemNameText;
        [SerializeField] private TextMeshProUGUI m_itemDescriptionText;
        [SerializeField] private TextMeshProUGUI m_buyItemNameText;
        [SerializeField] private TextMeshProUGUI m_buyItemDescriptionText;
        [SerializeField] private TextMeshProUGUI m_buyGuideText;
        [SerializeField] private TextMeshProUGUI m_buyButtonLabelText;
        [SerializeField] private Button m_equipAmountUpButton;
        [SerializeField] private Button m_equipAmountDownButton;
        [SerializeField] private TextMeshProUGUI m_equipAmountText;

        [Header("Options")]
        [SerializeField] private bool m_showCountTextWhenCountIsOne;
        [SerializeField] private float m_longPressSeconds = 0.25f;
        [SerializeField] private float m_doubleClickSeconds = 0.25f;
        [SerializeField] private Color m_selectedInventorySlotColor = new Color(1.0f, 0.9f, 0.5f, 1.0f);
        [SerializeField] private Color m_unselectedInventorySlotColor = Color.white;
        [SerializeField] private Color m_selectedEquipSlotColor = new Color(0.55f, 0.95f, 1.0f, 1.0f);
        [SerializeField] private Color m_unselectedEquipSlotColor = Color.white;

        [Header("Sell Mode")]
        [SerializeField] private string m_sellGuideMessage = "판매할 개수를 입력하세요.";

        private readonly List<SlotView> m_inventorySlotViews = new List<SlotView>(18);
        private readonly List<SlotView> m_equipSlotViews = new List<SlotView>(ShopInventoryManager.EquipSlotCount);
        private readonly List<Color> m_equipColors = new List<Color>(ShopInventoryManager.MaxTotalEquippedCount);
        private readonly Dictionary<string, ShopItem> m_shopItemsById = new Dictionary<string, ShopItem>(StringComparer.Ordinal);

        private ShopEquippedCharmInventory m_charmInventory;
        private ShopPanel m_shopPanel;
        private Canvas m_rootCanvas;
        private Image m_dragVisual;
        private DragSourceType m_dragSourceType;
        private int m_dragSourceIndex = -1;
        private int m_selectedInventoryIndex = -1;
        private int m_selectedEquipIndex = -1;
        private int m_hoveredInventoryIndex = -1;
        private int m_hoveredEquipIndex = -1;
        private int m_pendingDragReleaseFrame = -1;
        private int m_pendingInventoryClickSlotIndex = -1;
        private int m_currentSellAmount = 1;
        private bool m_isDragReleasePending;
        private bool m_isDropHandledThisDrag;
        private bool m_wasDropHandled;
        private bool m_hasCachedBuyUiDefaults;
        private float m_pendingInventoryClickExpireTime = -1.0f;
        private string m_dragSourceItemId = string.Empty;
        private string m_defaultGuideText = string.Empty;
        private string m_defaultBuyButtonLabelText = string.Empty;

        public bool IsSellModeActive
        {
            get { return GetSelectedInventoryEntry() != null; }
        }

        public bool ShowCountTextWhenCountIsOne
        {
            get { return m_showCountTextWhenCountIsOne; }
            set
            {
                m_showCountTextWhenCountIsOne = value;
                RefreshView();
            }
        }

        public float LongPressSeconds
        {
            get { return Mathf.Max(0.05f, m_longPressSeconds); }
        }

        public float DoubleClickSeconds
        {
            get { return Mathf.Max(0.05f, m_doubleClickSeconds); }
        }

        private void Awake()
        {
            CacheReferences();
            CacheInventorySlots();
            CacheEquipSlots();
        }

        private void OnEnable()
        {
            CacheReferences();
            CacheInventorySlots();
            CacheEquipSlots();
            BindButtons();
            App.SaveDataManager.ShopInventoryManager.OnInventoryChanged -= HandleInventoryChanged;
            App.SaveDataManager.ShopInventoryManager.OnInventoryChanged += HandleInventoryChanged;
            EnsureCharmInventory();
            RefreshView();
        }

        private void OnDisable()
        {
            if (App.SaveDataManager != null)
            {
                App.SaveDataManager.ShopInventoryManager.OnInventoryChanged -= HandleInventoryChanged;
            }

            UnbindButtons();
            CancelPendingInventoryClick();
            EndDrag();
        }

        private void Update()
        {
            ResolvePendingFailedDrag();
        }

        public void SetShopItems(ShopItem[] shopItems)
        {
            m_shopItemsById.Clear();
            if (shopItems != null)
            {
                for (int i = 0; i < shopItems.Length; i++)
                {
                    ShopItem shopItem = shopItems[i];
                    if (shopItem == null || string.IsNullOrWhiteSpace(shopItem.ItemId))
                    {
                        continue;
                    }

                    m_shopItemsById[shopItem.ItemId] = shopItem;
                }
            }

            EnsureCharmInventory();
            RefreshView();
        }

        public void RefreshView()
        {
            ClampSelection();
            RefreshInventorySlots();
            RefreshEquipSlots();
            RefreshDetailTexts();
            RefreshEquipAmountControls();
            RefreshEquipLimitBar();
        }

        public void SelectInventorySlot(int slotIndex)
        {
            if (GetInventoryEntryAt(slotIndex) == null)
            {
                return;
            }

            m_selectedInventoryIndex = slotIndex;
            m_selectedEquipIndex = -1;
            ResetSellAmount();
            RefreshView();
            RefreshShopPanelView();
        }

        public void SelectEquipSlot(int slotIndex)
        {
            ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(slotIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty)
            {
                return;
            }

            m_selectedEquipIndex = slotIndex;
            m_selectedInventoryIndex = -1;
            RefreshView();
        }

        public void BeginInventoryDrag(int slotIndex)
        {
            ShopInventoryEntryData entry = GetInventoryEntryAt(slotIndex);
            if (entry == null)
            {
                return;
            }

            CancelPendingInventoryClick();
            m_hoveredInventoryIndex = -1;
            m_dragSourceType = DragSourceType.Inventory;
            m_dragSourceIndex = slotIndex;
            m_dragSourceItemId = entry.ItemId;
            m_pendingDragReleaseFrame = -1;
            m_isDragReleasePending = false;
            m_isDropHandledThisDrag = false;
            m_wasDropHandled = false;
            SetDragVisual(FindShopItem(entry.ItemId));
            RefreshView();
        }

        public void BeginEquipDrag(int slotIndex)
        {
            ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(slotIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty)
            {
                return;
            }

            CancelPendingInventoryClick();
            m_dragSourceType = DragSourceType.Equip;
            m_dragSourceIndex = slotIndex;
            m_dragSourceItemId = equippedSlot.ItemId;
            m_pendingDragReleaseFrame = -1;
            m_isDragReleasePending = false;
            m_isDropHandledThisDrag = false;
            m_wasDropHandled = false;
            SetDragVisual(FindShopItem(equippedSlot.ItemId));
            RefreshView();
        }

        public void UpdateDrag(Vector2 screenPosition)
        {
            if (m_dragVisual == null || !m_dragVisual.gameObject.activeSelf)
            {
                return;
            }

            RectTransform canvasTransform = m_rootCanvas.transform as RectTransform;
            Vector2 localPosition;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasTransform, screenPosition, m_rootCanvas.worldCamera, out localPosition))
            {
                m_dragVisual.rectTransform.anchoredPosition = localPosition;
            }
        }

        public void EndDrag()
        {
            CompleteDrag(false);
        }

        public void CompletePointerUpAfterDrag()
        {
            NotifyDragPointerReleased();
        }

        public void NotifyDragPointerReleased()
        {
            bool isDragVisualActive = m_dragVisual != null && m_dragVisual.gameObject.activeSelf;
            if (m_dragSourceType == DragSourceType.None && !isDragVisualActive)
            {
                return;
            }

            if (m_isDropHandledThisDrag)
            {
                return;
            }

            m_isDragReleasePending = true;
            m_pendingDragReleaseFrame = Time.frameCount;
        }

        public void HandleInventoryPointerClick(int slotIndex)
        {
            if (m_dragSourceType != DragSourceType.None)
            {
                return;
            }

            if (GetInventoryEntryAt(slotIndex) == null)
            {
                return;
            }

            CancelPendingInventoryClick();
            SelectInventorySlot(slotIndex);
        }

        public void HandleInventoryPointerEnter(int slotIndex)
        {
            ShopInventoryEntryData entry = GetInventoryEntryAt(slotIndex);
            if (entry == null)
            {
                return;
            }

            m_hoveredInventoryIndex = slotIndex;
            RefreshView();
        }

        public void HandleInventoryPointerExit(int slotIndex)
        {
            if (m_hoveredInventoryIndex != slotIndex)
            {
                return;
            }

            m_hoveredInventoryIndex = -1;
            RefreshView();
        }

        public void HandleInventoryPointerDoubleClick(int slotIndex)
        {
            if (m_dragSourceType != DragSourceType.None)
            {
                return;
            }

            if (GetInventoryEntryAt(slotIndex) == null)
            {
                return;
            }

            CancelPendingInventoryClick();
            HandleInventoryQuickEquipRequest(slotIndex);
        }

        public void HandleInventoryPointerRightClick(int slotIndex)
        {
            if (m_dragSourceType != DragSourceType.None)
            {
                return;
            }

            if (GetInventoryEntryAt(slotIndex) == null)
            {
                return;
            }

            CancelPendingInventoryClick();
            HandleInventoryQuickEquipRequest(slotIndex);
        }

        public void HandleEquipPointerClick(int slotIndex)
        {
            if (m_dragSourceType != DragSourceType.None)
            {
                return;
            }

            SelectEquipSlot(slotIndex);
        }

        public void HandleEquipPointerRightClick(int slotIndex)
        {
            if (m_dragSourceType != DragSourceType.None)
            {
                return;
            }

            ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(slotIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty)
            {
                return;
            }

            m_selectedEquipIndex = slotIndex;
            m_selectedInventoryIndex = -1;
            if (App.SaveDataManager.ShopInventoryManager.TryMoveEquipSlotToInventory(slotIndex, 1))
            {
                ShopEquippedSlotData updatedEquippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(slotIndex);
                if (updatedEquippedSlot == null || updatedEquippedSlot.IsEmpty)
                {
                    m_selectedEquipIndex = -1;
                    if (m_hoveredEquipIndex == slotIndex)
                    {
                        m_hoveredEquipIndex = -1;
                    }
                }

                RefreshView();
            }
        }

        public void HandleEquipPointerEnter(int slotIndex)
        {
            ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(slotIndex);
            m_hoveredEquipIndex = equippedSlot != null && !equippedSlot.IsEmpty ? slotIndex : -1;
            RefreshView();
        }

        public void HandleEquipPointerExit(int slotIndex)
        {
            if (m_hoveredEquipIndex != slotIndex)
            {
                return;
            }

            m_hoveredEquipIndex = -1;
            RefreshView();
        }

        public void ClearEquipSelectionForShopInteraction()
        {
            bool hasEquipSelection = m_selectedEquipIndex >= 0;
            bool hasEquipHover = m_hoveredEquipIndex >= 0;
            if (!hasEquipSelection && !hasEquipHover)
            {
                return;
            }

            m_selectedEquipIndex = -1;
            m_hoveredEquipIndex = -1;
            RefreshView();
        }

        public void HandleShopInteractionStarted()
        {
            bool hasStateToClear = m_selectedEquipIndex >= 0
                || m_hoveredEquipIndex >= 0
                || m_selectedInventoryIndex >= 0
                || m_hoveredInventoryIndex >= 0;

            if (!hasStateToClear)
            {
                return;
            }

            m_selectedEquipIndex = -1;
            m_hoveredEquipIndex = -1;
            m_selectedInventoryIndex = -1;
            m_hoveredInventoryIndex = -1;
            ResetSellAmount();
            CancelPendingInventoryClick();
            RefreshView();
            RefreshShopPanelView();
        }

        public int GetSellAmount()
        {
            ShopInventoryEntryData selectedEntry = GetSelectedInventoryEntry();
            if (selectedEntry == null)
            {
                return 1;
            }

            return Mathf.Clamp(m_currentSellAmount, 1, selectedEntry.Count);
        }

        public int GetSellTotalPrice()
        {
            ShopItem selectedItem = GetSelectedInventoryItem();
            return selectedItem != null ? selectedItem.SellPrice * GetSellAmount() : 0;
        }

        public bool CanIncreaseSellAmount()
        {
            ShopInventoryEntryData selectedEntry = GetSelectedInventoryEntry();
            return selectedEntry != null && GetSellAmount() < selectedEntry.Count;
        }

        public bool CanDecreaseSellAmount()
        {
            return GetSelectedInventoryEntry() != null && GetSellAmount() > 1;
        }

        public bool CanSellSelectedItem()
        {
            ShopItem selectedItem = GetSelectedInventoryItem();
            return selectedItem != null && App.SaveDataManager.ShopInventoryManager.CanSell(selectedItem, GetSellAmount());
        }

        public void IncreaseSellAmount()
        {
            if (!CanIncreaseSellAmount())
            {
                return;
            }

            m_currentSellAmount++;
            RefreshView();
            RefreshShopPanelView();
        }

        public void DecreaseSellAmount()
        {
            if (!CanDecreaseSellAmount())
            {
                return;
            }

            m_currentSellAmount--;
            RefreshView();
            RefreshShopPanelView();
        }

        public bool TrySellSelectedItem()
        {
            ShopItem selectedItem = GetSelectedInventoryItem();
            if (selectedItem == null)
            {
                return false;
            }

            int sellAmount = GetSellAmount();
            bool wasSold = App.SaveDataManager.ShopInventoryManager.TrySell(selectedItem, sellAmount);
            if (!wasSold)
            {
                return false;
            }

            ResetSellAmount();
            RefreshShopPanelView();
            return true;
        }

        public void HandleDropOnInventorySlot(int slotIndex)
        {
            bool wasHandled = false;
            if (m_dragSourceType == DragSourceType.Inventory)
            {
                if (GetInventoryEntryAt(slotIndex) == null)
                {
                    wasHandled = App.SaveDataManager.ShopInventoryManager.TryMoveInventoryEntryToSlot(m_dragSourceIndex, slotIndex);
                }
                else
                {
                    ShopInventoryEntryData sourceEntry = GetInventoryEntryAt(m_dragSourceIndex);
                    ShopInventoryEntryData targetEntry = GetInventoryEntryAt(slotIndex);
                    bool canMergeSameItem = sourceEntry != null
                        && targetEntry != null
                        && string.Equals(sourceEntry.ItemId, targetEntry.ItemId, StringComparison.Ordinal);

                    wasHandled = canMergeSameItem
                        ? App.SaveDataManager.ShopInventoryManager.TryMergeInventoryEntries(m_dragSourceIndex, slotIndex)
                        : App.SaveDataManager.ShopInventoryManager.TrySwapInventoryEntries(m_dragSourceIndex, slotIndex);
                }
            }
            else if (m_dragSourceType == DragSourceType.Equip)
            {
                if (GetInventoryEntryAt(slotIndex) == null)
                {
                    wasHandled = App.SaveDataManager.ShopInventoryManager.TryMoveEquipSlotToInventorySlot(m_dragSourceIndex, 1, slotIndex);
                }
                else
                {
                    ShopInventoryEntryData inventoryEntry = GetInventoryEntryAt(slotIndex);
                    ShopItem inventoryShopItem = inventoryEntry != null ? FindShopItem(inventoryEntry.ItemId) : null;
                    ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(m_dragSourceIndex);
                    bool canMergeSameItem = equippedSlot != null
                        && inventoryEntry != null
                        && string.Equals(equippedSlot.ItemId, inventoryEntry.ItemId, StringComparison.Ordinal);

                    wasHandled = canMergeSameItem
                        ? App.SaveDataManager.ShopInventoryManager.TryMergeEquipSlotToInventoryEntry(m_dragSourceIndex, 1, slotIndex)
                        : App.SaveDataManager.ShopInventoryManager.TrySwapEquipSlotWithInventoryEntry(m_dragSourceIndex, slotIndex, inventoryShopItem);
                }
            }

            m_wasDropHandled = wasHandled;
            if (wasHandled)
            {
                m_isDropHandledThisDrag = true;
                CompleteDrag(true);
            }
        }

        public void HandleDropOnEquipSlot(int slotIndex)
        {
            bool wasHandled = false;
            if (m_dragSourceType == DragSourceType.Inventory)
            {
                ShopInventoryEntryData entry = GetInventoryEntryAt(m_dragSourceIndex);
                if (entry != null)
                {
                    ShopItem shopItem = FindShopItem(entry.ItemId);
                    if (CanEquipShopItem(shopItem))
                    {
                        wasHandled = App.SaveDataManager.ShopInventoryManager.TryMoveInventoryToEquipSlotOrSwap(m_dragSourceIndex, slotIndex, 1);
                    }
                }
            }
            else if (m_dragSourceType == DragSourceType.Equip)
            {
                ShopEquippedSlotData sourceSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(m_dragSourceIndex);
                ShopEquippedSlotData targetSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(slotIndex);
                if (sourceSlot != null && targetSlot != null)
                {
                    if (targetSlot.IsEmpty || string.Equals(sourceSlot.ItemId, targetSlot.ItemId, StringComparison.Ordinal))
                    {
                        wasHandled = App.SaveDataManager.ShopInventoryManager.TryMoveEquipSlotToEquipSlot(m_dragSourceIndex, slotIndex, 1);
                    }
                    else
                    {
                        wasHandled = App.SaveDataManager.ShopInventoryManager.TrySwapEquipSlots(m_dragSourceIndex, slotIndex);
                    }
                }
            }

            m_wasDropHandled = wasHandled;
            if (wasHandled)
            {
                m_isDropHandledThisDrag = true;
                CompleteDrag(true);
            }
        }

        private void CacheReferences()
        {
            if (m_inventoryRoot == null)
            {
                m_inventoryRoot = transform as RectTransform;
            }

            if (m_slotsRoot == null && transform.parent != null)
            {
                Transform slotsTransform = transform.parent.Find("Slots");
                m_slotsRoot = slotsTransform as RectTransform;
            }

            if (m_equipLimitBar == null && transform.parent != null)
            {
                Transform equipLimitBarTransform = transform.parent.Find("EquipLimitBar");
                if (equipLimitBarTransform != null)
                {
                    m_equipLimitBar = equipLimitBarTransform.GetComponent<EquipLimitBar>();
                }
            }

            if (m_itemNameText == null && transform.parent != null)
            {
                m_itemNameText = FindTextFromParent("ItemName");
            }

            if (m_itemDescriptionText == null && transform.parent != null)
            {
                m_itemDescriptionText = FindTextFromParent("ItemDescription");
            }

            if (m_equipAmountUpButton == null && transform.parent != null)
            {
                m_equipAmountUpButton = FindButtonFromParent("EquipAmountUp");
            }

            if (m_equipAmountDownButton == null && transform.parent != null)
            {
                m_equipAmountDownButton = FindButtonFromParent("EquipAmountDown");
            }

            if (m_equipAmountText == null && transform.parent != null)
            {
                m_equipAmountText = FindTextFromParent("EquipAmountText");
            }

            if (m_equipLimitAmountRoot == null && transform.parent != null)
            {
                Transform equipLimitAmountTransform = FindChildRecursive(transform.parent, "EquipLimitAmount");
                m_equipLimitAmountRoot = equipLimitAmountTransform != null ? equipLimitAmountTransform.gameObject : null;
            }

            if (m_buyRoot == null && transform.parent != null)
            {
                Transform buyTransform = FindChildRecursive(transform.parent, "Buy");
                m_buyRoot = buyTransform != null ? buyTransform.gameObject : null;
            }

            if (m_buyItemNameText == null && m_buyRoot != null)
            {
                m_buyItemNameText = FindTextFromChildRoot(m_buyRoot.transform, "ItemName");
            }

            if (m_buyItemDescriptionText == null && m_buyRoot != null)
            {
                m_buyItemDescriptionText = FindTextFromChildRoot(m_buyRoot.transform, "ItemDescription");
            }

            if (m_buyGuideText == null && m_buyRoot != null)
            {
                m_buyGuideText = FindTextFromChildRoot(m_buyRoot.transform, "GuideText");
            }

            if (m_buyButtonLabelText == null)
            {
                Button buyButton = FindButtonFromParent("BuyButton");
                if (buyButton != null)
                {
                    m_buyButtonLabelText = buyButton.GetComponentInChildren<TextMeshProUGUI>(true);
                }
            }

            if (m_shopPanel == null)
            {
                m_shopPanel = GetComponentInParent<ShopPanel>();
            }

            if (m_rootCanvas == null)
            {
                m_rootCanvas = GetComponentInParent<Canvas>();
            }

            CacheBuyUiDefaults();
        }

        private void CacheInventorySlots()
        {
            m_inventorySlotViews.Clear();
            if (m_inventoryRoot == null)
            {
                return;
            }

            for (int i = 0; i < m_inventoryRoot.childCount; i++)
            {
                RectTransform slotTransform = m_inventoryRoot.GetChild(i) as RectTransform;
                InventorySlotInteraction interaction = slotTransform.GetComponent<InventorySlotInteraction>();
                if (interaction == null)
                {
                    interaction = slotTransform.gameObject.AddComponent<InventorySlotInteraction>();
                }

                interaction.Initialize(this, i);
                m_inventorySlotViews.Add(CreateSlotView(slotTransform));
            }
        }

        private void CacheEquipSlots()
        {
            m_equipSlotViews.Clear();
            if (m_slotsRoot == null)
            {
                return;
            }

            for (int i = 0; i < m_slotsRoot.childCount; i++)
            {
                RectTransform slotTransform = m_slotsRoot.GetChild(i) as RectTransform;
                EquipSlotInteraction interaction = slotTransform.GetComponent<EquipSlotInteraction>();
                if (interaction == null)
                {
                    interaction = slotTransform.gameObject.AddComponent<EquipSlotInteraction>();
                }

                interaction.Initialize(this, i);
                m_equipSlotViews.Add(CreateSlotView(slotTransform));
            }
        }

        private SlotView CreateSlotView(RectTransform slotTransform)
        {
            Button slotButton = slotTransform.GetComponent<Button>();
            Image background = slotButton != null ? slotButton.targetGraphic as Image : slotTransform.GetComponent<Image>();
            Image icon = FindIconImage(slotTransform, background);
            TextMeshProUGUI countText = FindCountText(slotTransform);
            return new SlotView
            {
                Root = slotTransform,
                Background = background,
                Icon = icon,
                CountText = countText,
            };
        }

        private void BindButtons()
        {
            if (m_equipAmountUpButton != null)
            {
                m_equipAmountUpButton.onClick.RemoveListener(OnClickEquipAmountUp);
                m_equipAmountUpButton.onClick.AddListener(OnClickEquipAmountUp);
            }

            if (m_equipAmountDownButton != null)
            {
                m_equipAmountDownButton.onClick.RemoveListener(OnClickEquipAmountDown);
                m_equipAmountDownButton.onClick.AddListener(OnClickEquipAmountDown);
            }
        }

        private void UnbindButtons()
        {
            if (m_equipAmountUpButton != null)
            {
                m_equipAmountUpButton.onClick.RemoveListener(OnClickEquipAmountUp);
            }

            if (m_equipAmountDownButton != null)
            {
                m_equipAmountDownButton.onClick.RemoveListener(OnClickEquipAmountDown);
            }
        }

        private void RefreshInventorySlots()
        {
            for (int i = 0; i < m_inventorySlotViews.Count; i++)
            {
                SlotView slotView = m_inventorySlotViews[i];
                ShopInventoryEntryData entry = GetInventoryEntryAt(i);
                ShopItem shopItem = entry != null ? FindShopItem(entry.ItemId) : null;
                int count = entry != null ? entry.Count : 0;
                if (IsDraggingSourceSlot(DragSourceType.Inventory, i))
                {
                    shopItem = null;
                    count = 0;
                }

                RefreshSlotView(slotView, shopItem, count, i == m_selectedInventoryIndex, m_selectedInventorySlotColor, m_unselectedInventorySlotColor);
            }
        }

        private void RefreshEquipSlots()
        {
            IReadOnlyList<ShopEquippedSlotData> equippedSlots = App.SaveDataManager.ShopInventoryManager.EquippedSlots;
            for (int i = 0; i < m_equipSlotViews.Count; i++)
            {
                SlotView slotView = m_equipSlotViews[i];
                ShopEquippedSlotData equippedSlot = i < equippedSlots.Count ? equippedSlots[i] : null;
                ShopItem shopItem = equippedSlot != null && !equippedSlot.IsEmpty ? FindShopItem(equippedSlot.ItemId) : null;
                int count = equippedSlot != null ? equippedSlot.Count : 0;
                if (IsDraggingSourceSlot(DragSourceType.Equip, i))
                {
                    shopItem = null;
                    count = 0;
                }

                RefreshSlotView(slotView, shopItem, count, i == m_selectedEquipIndex, m_selectedEquipSlotColor, m_unselectedEquipSlotColor);
            }
        }

        private void RefreshSlotView(SlotView slotView, ShopItem shopItem, int count, bool isSelected, Color selectedColor, Color unselectedColor)
        {
            if (slotView == null)
            {
                return;
            }

            if (slotView.Background != null)
            {
                slotView.Background.color = isSelected ? selectedColor : unselectedColor;
            }

            if (slotView.Icon != null)
            {
                slotView.Icon.sprite = shopItem != null ? shopItem.Icon : null;
                slotView.Icon.enabled = shopItem != null && shopItem.Icon != null;
                slotView.Icon.color = Color.white;
            }

            if (slotView.CountText != null)
            {
                bool shouldShow = count > 1 || (count == 1 && m_showCountTextWhenCountIsOne);
                slotView.CountText.gameObject.SetActive(shouldShow);
                slotView.CountText.text = shouldShow ? string.Format("x{0}", count) : string.Empty;
            }
        }

        private void RefreshDetailTexts()
        {
            ShopItem displayedEquipItem = GetDisplayedEquipDetailItem();
            if (displayedEquipItem != null)
            {
                SetText(m_itemNameText, displayedEquipItem.ItemName);
                SetText(m_itemDescriptionText, displayedEquipItem.Description);
                RefreshDetailPanelVisibility(true);
                return;
            }

            SetText(m_itemNameText, string.Empty);
            SetText(m_itemDescriptionText, string.Empty);
            RefreshDetailPanelVisibility(false);
            RefreshBuyDetailTexts();
            RefreshBuyModeTexts();
        }

        private void RefreshEquipAmountControls()
        {
            bool canAdjustSelectedEquipAmount = CanAdjustSelectedEquipAmount();
            if (m_equipAmountText != null)
            {
                int equippedCount = canAdjustSelectedEquipAmount ? App.SaveDataManager.ShopInventoryManager.GetEquippedCount(m_selectedEquipIndex) : 0;
                m_equipAmountText.text = equippedCount > 0 ? equippedCount.ToString() : string.Empty;
            }

            if (m_equipAmountUpButton != null)
            {
                m_equipAmountUpButton.interactable = canAdjustSelectedEquipAmount && App.SaveDataManager.ShopInventoryManager.GetAvailableEquipIncreaseCount(m_selectedEquipIndex) > 0;
            }

            if (m_equipAmountDownButton != null)
            {
                m_equipAmountDownButton.interactable = canAdjustSelectedEquipAmount && App.SaveDataManager.ShopInventoryManager.GetEquippedCount(m_selectedEquipIndex) > 1;
            }
        }

        private void RefreshEquipLimitBar()
        {
            m_equipColors.Clear();
            IReadOnlyList<ShopEquippedSlotData> equippedSlots = App.SaveDataManager.ShopInventoryManager.EquippedSlots;
            for (int i = 0; i < equippedSlots.Count; i++)
            {
                ShopEquippedSlotData equippedSlot = equippedSlots[i];
                if (equippedSlot == null || equippedSlot.IsEmpty)
                {
                    continue;
                }

                ShopItem shopItem = FindShopItem(equippedSlot.ItemId);
                if (shopItem == null)
                {
                    continue;
                }

                for (int j = 0; j < equippedSlot.Count; j++)
                {
                    m_equipColors.Add(shopItem.ItemColor);
                }
            }

            if (m_equipLimitBar != null)
            {
                m_equipLimitBar.SetEquippedColors(m_equipColors);
            }
        }

        private void OnClickEquipAmountUp()
        {
            if (m_selectedEquipIndex < 0)
            {
                return;
            }

            App.SaveDataManager.ShopInventoryManager.TryChangeEquipSlotCount(m_selectedEquipIndex, 1);
        }

        private void OnClickEquipAmountDown()
        {
            if (m_selectedEquipIndex < 0)
            {
                return;
            }

            App.SaveDataManager.ShopInventoryManager.TryChangeEquipSlotCount(m_selectedEquipIndex, -1);
        }

        private void HandleInventoryChanged()
        {
            RefreshView();
            RefreshShopPanelView();
        }

        private void ClampSelection()
        {
            if (GetInventoryEntryAt(m_selectedInventoryIndex) == null)
            {
                m_selectedInventoryIndex = -1;
            }

            ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(m_selectedEquipIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty)
            {
                m_selectedEquipIndex = -1;
            }

            if (GetInventoryEntryAt(m_hoveredInventoryIndex) == null)
            {
                m_hoveredInventoryIndex = -1;
            }

            ShopEquippedSlotData hoveredEquipSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(m_hoveredEquipIndex);
            if (hoveredEquipSlot == null || hoveredEquipSlot.IsEmpty)
            {
                m_hoveredEquipIndex = -1;
            }

            ClampSellAmount();
        }

        private ShopInventoryEntryData GetInventoryEntryAt(int index)
        {
            IReadOnlyList<ShopInventoryEntryData> entries = App.SaveDataManager.ShopInventoryManager.Entries;
            if (index < 0 || index >= entries.Count)
            {
                return null;
            }

            ShopInventoryEntryData entry = entries[index];
            if (entry == null || string.IsNullOrWhiteSpace(entry.ItemId) || entry.Count <= 0)
            {
                return null;
            }

            return entry;
        }

        private ShopItem GetSelectedItem()
        {
            if (m_selectedEquipIndex >= 0)
            {
                ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(m_selectedEquipIndex);
                return equippedSlot != null ? FindShopItem(equippedSlot.ItemId) : null;
            }

            return GetSelectedInventoryItem();
        }

        private ShopItem GetDisplayedEquipDetailItem()
        {
            if (m_hoveredEquipIndex >= 0)
            {
                ShopEquippedSlotData hoveredEquipSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(m_hoveredEquipIndex);
                if (hoveredEquipSlot != null && !hoveredEquipSlot.IsEmpty)
                {
                    return FindShopItem(hoveredEquipSlot.ItemId);
                }
            }

            if (m_selectedEquipIndex >= 0)
            {
                ShopEquippedSlotData selectedEquipSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(m_selectedEquipIndex);
                if (selectedEquipSlot != null && !selectedEquipSlot.IsEmpty)
                {
                    return FindShopItem(selectedEquipSlot.ItemId);
                }
            }

            return null;
        }

        private ShopItem GetHoveredInventoryItem()
        {
            ShopInventoryEntryData hoveredEntry = GetInventoryEntryAt(m_hoveredInventoryIndex);
            return hoveredEntry != null ? FindShopItem(hoveredEntry.ItemId) : null;
        }

        private ShopInventoryEntryData GetSelectedInventoryEntry()
        {
            return GetInventoryEntryAt(m_selectedInventoryIndex);
        }

        private ShopItem GetSelectedInventoryItem()
        {
            ShopInventoryEntryData selectedEntry = GetSelectedInventoryEntry();
            return selectedEntry != null ? FindShopItem(selectedEntry.ItemId) : null;
        }

        private bool CanAdjustSelectedEquipAmount()
        {
            if (m_selectedEquipIndex < 0)
            {
                return false;
            }

            if (m_hoveredEquipIndex >= 0 && m_hoveredEquipIndex != m_selectedEquipIndex)
            {
                return false;
            }

            ShopEquippedSlotData selectedEquipSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(m_selectedEquipIndex);
            return selectedEquipSlot != null && !selectedEquipSlot.IsEmpty;
        }

        private void RefreshDetailPanelVisibility(bool hasDisplayedItem)
        {
            bool shouldShowEquipLimitAmount = hasDisplayedItem;
            if (m_equipLimitAmountRoot != null)
            {
                m_equipLimitAmountRoot.SetActive(shouldShowEquipLimitAmount);
            }

            if (m_buyRoot != null)
            {
                m_buyRoot.SetActive(!shouldShowEquipLimitAmount);
            }
        }

        private void RefreshBuyDetailTexts()
        {
            ShopItem selectedInventoryItem = GetSelectedInventoryItem();
            if (selectedInventoryItem != null)
            {
                SetText(m_buyItemNameText, selectedInventoryItem.ItemName);
                SetText(m_buyItemDescriptionText, selectedInventoryItem.Description);
                return;
            }

            ShopItem hoveredInventoryItem = GetHoveredInventoryItem();
            if (hoveredInventoryItem != null)
            {
                SetText(m_buyItemNameText, hoveredInventoryItem.ItemName);
                SetText(m_buyItemDescriptionText, hoveredInventoryItem.Description);
                return;
            }

            if (m_shopPanel != null)
            {
                m_shopPanel.RefreshDisplayedItemTextsForExternalRequest();
            }
        }

        private void RefreshBuyModeTexts()
        {
            if (!m_hasCachedBuyUiDefaults)
            {
                CacheBuyUiDefaults();
            }

            if (IsSellModeActive)
            {
                SetText(m_buyGuideText, m_sellGuideMessage);
                SetText(m_buyButtonLabelText, "판매");
                return;
            }

            SetText(m_buyGuideText, m_defaultGuideText);
            SetText(m_buyButtonLabelText, m_defaultBuyButtonLabelText);
        }

        private void CacheBuyUiDefaults()
        {
            if (m_hasCachedBuyUiDefaults)
            {
                return;
            }

            if (m_buyGuideText == null && m_buyButtonLabelText == null)
            {
                return;
            }

            m_defaultGuideText = m_buyGuideText != null ? m_buyGuideText.text : string.Empty;
            m_defaultBuyButtonLabelText = m_buyButtonLabelText != null ? m_buyButtonLabelText.text : string.Empty;
            m_hasCachedBuyUiDefaults = true;
        }

        private TextMeshProUGUI FindTextFromChildRoot(Transform rootTransform, string childName)
        {
            if (rootTransform == null)
            {
                return null;
            }

            Transform childTransform = FindChildRecursive(rootTransform, childName);
            return childTransform != null ? childTransform.GetComponent<TextMeshProUGUI>() : null;
        }

        private void SetText(TextMeshProUGUI textComponent, string value)
        {
            if (textComponent == null)
            {
                return;
            }

            textComponent.text = value ?? string.Empty;
        }

        private ShopItem FindShopItem(string itemId)
        {
            ShopItem shopItem;
            return !string.IsNullOrWhiteSpace(itemId) && m_shopItemsById.TryGetValue(itemId, out shopItem) ? shopItem : null;
        }

        private bool IsDraggingSourceSlot(DragSourceType sourceType, int slotIndex)
        {
            return m_dragSourceType == sourceType && m_dragSourceIndex == slotIndex && !string.IsNullOrWhiteSpace(m_dragSourceItemId);
        }

        private bool CanEquipShopItem(ShopItem shopItem)
        {
            return App.SaveDataManager.ShopInventoryManager.CanEquipShopItem(shopItem);
        }

        private void EnsureCharmInventory()
        {
            ShopEquippedCharmInventory sharedCharmInventory = ShopGameplayInventoryProvider.GetSharedCharmInventory();
            if (sharedCharmInventory != null)
            {
                m_charmInventory = sharedCharmInventory;
            }
            else if (m_charmInventory == null)
            {
                m_charmInventory = new ShopEquippedCharmInventory(App.SaveDataManager.ShopInventoryManager, m_shopItemsById);
            }

            if (PlayerCharmController.Instance != null)
            {
                PlayerCharmController.Instance.SetInventory(m_charmInventory);
            }
        }

        private void QueuePendingInventoryClick(int slotIndex)
        {
            m_pendingInventoryClickSlotIndex = slotIndex;
            m_pendingInventoryClickExpireTime = Time.unscaledTime + DoubleClickSeconds;
        }

        private void CancelPendingInventoryClick()
        {
            m_pendingInventoryClickSlotIndex = -1;
            m_pendingInventoryClickExpireTime = -1.0f;
        }

        private void ResolvePendingInventoryClick()
        {
            if (m_pendingInventoryClickSlotIndex < 0)
            {
                return;
            }

            if (Time.unscaledTime < m_pendingInventoryClickExpireTime)
            {
                return;
            }

            int slotIndex = m_pendingInventoryClickSlotIndex;
            CancelPendingInventoryClick();
            SelectInventorySlot(slotIndex);
        }

        private void RefreshShopPanelView()
        {
            if (m_shopPanel != null && m_shopPanel.isActiveAndEnabled)
            {
                m_shopPanel.RefreshView();
            }
        }

        private void ResetSellAmount()
        {
            m_currentSellAmount = 1;
        }

        private void ClampSellAmount()
        {
            ShopInventoryEntryData selectedEntry = GetSelectedInventoryEntry();
            if (selectedEntry == null)
            {
                ResetSellAmount();
                return;
            }

            m_currentSellAmount = Mathf.Clamp(m_currentSellAmount, 1, selectedEntry.Count);
        }

        private void HandleInventoryQuickEquipRequest(int slotIndex)
        {
            int targetSlotIndex = FindQuickEquipTargetSlot(slotIndex);
            if (targetSlotIndex < 0)
            {
                return;
            }

            bool wasMoved = TryQuickEquipToPreferredSlot(slotIndex, targetSlotIndex);
            if (!wasMoved)
            {
                return;
            }

            m_selectedInventoryIndex = -1;
            m_selectedEquipIndex = targetSlotIndex;
            RefreshView();
        }

        private bool TryQuickEquipToPreferredSlot(int inventorySlotIndex, int equipSlotIndex)
        {
            ShopInventoryEntryData entry = GetInventoryEntryAt(inventorySlotIndex);
            if (entry == null)
            {
                return false;
            }

            ShopItem shopItem = FindShopItem(entry.ItemId);
            if (!CanEquipShopItem(shopItem))
            {
                return false;
            }

            ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(equipSlotIndex);
            if (equippedSlot == null)
            {
                return false;
            }

            if (equippedSlot.IsEmpty || string.Equals(equippedSlot.ItemId, entry.ItemId, StringComparison.Ordinal))
            {
                return App.SaveDataManager.ShopInventoryManager.TryMoveInventoryToEquipSlot(inventorySlotIndex, equipSlotIndex, 1);
            }

            return false;
        }

        private int FindQuickEquipTargetSlot(int inventorySlotIndex)
        {
            ShopInventoryEntryData entry = GetInventoryEntryAt(inventorySlotIndex);
            if (entry == null)
            {
                return -1;
            }

            ShopItem shopItem = FindShopItem(entry.ItemId);
            if (!CanEquipShopItem(shopItem))
            {
                return -1;
            }

            for (int i = 0; i < ShopInventoryManager.EquipSlotCount; i++)
            {
                ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(i);
                if (equippedSlot != null && string.Equals(equippedSlot.ItemId, entry.ItemId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            for (int i = 0; i < ShopInventoryManager.EquipSlotCount; i++)
            {
                ShopEquippedSlotData equippedSlot = App.SaveDataManager.ShopInventoryManager.GetEquippedSlot(i);
                if (equippedSlot != null && equippedSlot.IsEmpty)
                {
                    return i;
                }
            }

            return -1;
        }

        private void SetDragVisual(ShopItem shopItem)
        {
            if (m_rootCanvas == null || shopItem == null || shopItem.Icon == null)
            {
                return;
            }

            if (m_dragVisual == null)
            {
                GameObject dragVisualObject = new GameObject("InventoryDragVisual");
                RectTransform dragVisualTransform = dragVisualObject.AddComponent<RectTransform>();
                dragVisualTransform.SetParent(m_rootCanvas.transform, false);
                dragVisualTransform.sizeDelta = new Vector2(96.0f, 96.0f);
                m_dragVisual = dragVisualObject.AddComponent<Image>();
                m_dragVisual.raycastTarget = false;
            }

            m_dragVisual.sprite = shopItem.Icon;
            m_dragVisual.color = Color.white;
            m_dragVisual.enabled = true;
            m_dragVisual.gameObject.SetActive(true);
        }

        private void HideDragVisual()
        {
            if (m_dragVisual != null)
            {
                m_dragVisual.gameObject.SetActive(false);
            }
        }

        private void ClearDragState()
        {
            m_dragSourceType = DragSourceType.None;
            m_dragSourceIndex = -1;
            m_dragSourceItemId = string.Empty;
            m_pendingDragReleaseFrame = -1;
            m_isDragReleasePending = false;
            m_isDropHandledThisDrag = false;
            m_wasDropHandled = false;
        }

        private void CompleteDrag(bool wasDropHandled)
        {
            bool wasDragging = m_dragSourceType != DragSourceType.None || m_dragVisual != null && m_dragVisual.gameObject.activeSelf;
            m_wasDropHandled = wasDropHandled;
            HideDragVisual();
            ClearDragState();

            if (wasDragging && isActiveAndEnabled)
            {
                RefreshView();
            }
        }

        private void ResolvePendingFailedDrag()
        {
            if (!m_isDragReleasePending)
            {
                return;
            }

            if (Time.frameCount <= m_pendingDragReleaseFrame)
            {
                return;
            }

            if (m_isDropHandledThisDrag)
            {
                m_isDragReleasePending = false;
                m_pendingDragReleaseFrame = -1;
                return;
            }

            CompleteDrag(false);
        }

        private Image FindIconImage(Transform slotTransform, Image background)
        {
            Transform iconTransform = FindChildRecursive(slotTransform, k_iconChildName);
            if (iconTransform != null)
            {
                Image iconImage = iconTransform.GetComponent<Image>();
                ConfigureIconImage(iconImage);
                return iconImage;
            }

            Image[] images = slotTransform.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image != null && image != background)
                {
                    ConfigureIconImage(image);
                    return image;
                }
            }

            return null;
        }

        private TextMeshProUGUI FindCountText(Transform slotTransform)
        {
            Transform countTextTransform = FindChildRecursive(slotTransform, k_countTextChildName);
            TextMeshProUGUI countText = countTextTransform != null ? countTextTransform.GetComponent<TextMeshProUGUI>() : null;
            if (countText != null)
            {
                ConfigureCountText(countText);
            }

            return countText;
        }

        private void ConfigureCountText(TextMeshProUGUI countText)
        {
            countText.text = string.Empty;
            countText.raycastTarget = false;
            countText.alignment = TextAlignmentOptions.BottomRight;
            countText.textWrappingMode = TextWrappingModes.NoWrap;
            countText.overflowMode = TextOverflowModes.Overflow;
            countText.fontSize = 24.0f;
            countText.color = Color.white;
        }

        private void ConfigureIconImage(Image iconImage)
        {
            if (iconImage == null)
            {
                return;
            }

            iconImage.raycastTarget = false;
        }

        private Button FindButtonFromParent(string childName)
        {
            if (transform.parent == null)
            {
                return null;
            }

            Transform childTransform = FindChildRecursive(transform.parent, childName);
            return childTransform != null ? childTransform.GetComponent<Button>() : null;
        }

        private TextMeshProUGUI FindTextFromParent(string childName)
        {
            if (transform.parent == null)
            {
                return null;
            }

            Transform childTransform = FindChildRecursive(transform.parent, childName);
            return childTransform != null ? childTransform.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        }

        private Transform FindChildRecursive(Transform parentTransform, string childName)
        {
            if (parentTransform.name == childName)
            {
                return parentTransform;
            }

            for (int i = 0; i < parentTransform.childCount; i++)
            {
                Transform childTransform = FindChildRecursive(parentTransform.GetChild(i), childName);
                if (childTransform != null)
                {
                    return childTransform;
                }
            }

            return null;
        }
    }
}
