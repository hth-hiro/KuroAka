using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class ShopPanel : MonoBehaviour
    {
        private const int k_minPurchaseAmount = 1;
        private const int k_noSelectionIndex = -1;

        [Header("Scene References")]
        [SerializeField] private RectTransform m_sellsRoot;
        [SerializeField] private GameObject m_inventoryRoot;
        [SerializeField] private Button m_buyButton;
        [SerializeField] private Button m_amountUpButton;
        [SerializeField] private Button m_amountDownButton;
        [SerializeField] private TextMeshProUGUI m_itemNameText;
        [SerializeField] private TextMeshProUGUI m_itemDescriptionText;
        [SerializeField] private TextMeshProUGUI m_itemAmountText;
        [SerializeField] private TextMeshProUGUI m_itemTotalPriceText;
        [SerializeField] private TextMeshProUGUI m_ownedCurrencyText;
        [SerializeField] private Inventory m_inventory;

        [Header("Debug")]
        [SerializeField] private bool m_showDebugShopCurrencyControlsInEditor = true;
        [SerializeField] private int m_debugShopCurrencyStep = 100;

        [Header("Data")]
        [SerializeField] private ShopItemDatabase m_shopItemDatabase;
        [SerializeField] private ShopItem[] m_shopItems;
        [SerializeField] private int m_defaultSelectedIndex;
        [SerializeField] private Color m_selectedSlotColor = Color.white;
        [SerializeField] private Color m_unselectedSlotColor = new Color(0.65f, 0.65f, 0.65f, 1.0f);

        private Button[] m_sellButtons;
        private Image[] m_sellIconImages;
        private ShopSellButtonInteraction[] m_sellButtonInteractions;
        private int m_selectedItemIndex = k_noSelectionIndex;
        private int m_hoveredItemIndex = k_noSelectionIndex;
        private int m_currentPurchaseAmount = k_minPurchaseAmount;
#if UNITY_EDITOR
        private string m_debugShopCurrencyInput = string.Empty;
#endif

        private void Awake()
        {
            CacheDataReferences();
            CacheSceneReferences();
            CacheSellButtons();
        }

        private void OnEnable()
        {
            CacheDataReferences();
            CacheSceneReferences();
            CacheSellButtons();
            BindButtons();
            SubscribeInventoryEvents();
            ResetSelection();
#if UNITY_EDITOR
            SyncDebugShopCurrencyInput();
#endif
            RefreshView();
        }

        private void OnDisable()
        {
            UnbindButtons();
            UnsubscribeInventoryEvents();
            m_hoveredItemIndex = k_noSelectionIndex;
        }

#if UNITY_EDITOR
        private void OnGUI()
        {
            if (!Application.isPlaying || !m_showDebugShopCurrencyControlsInEditor || !isActiveAndEnabled || !gameObject.activeInHierarchy)
            {
                return;
            }

            Rect debugArea = new Rect(Screen.width - 240.0f, 16.0f, 224.0f, 132.0f);
            GUILayout.BeginArea(debugArea, GUI.skin.box);
            GUILayout.Label("Shop Currency Debug");

            int currentAmount = App.SaveDataManager.CurrencyManager.GetAmount(CurrencyType.ShopCurrency);
            GUILayout.Label(string.Format("Current: {0}", currentAmount));

            int stepAmount = Mathf.Max(1, m_debugShopCurrencyStep);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(string.Format("-{0}", stepAmount)))
            {
                AdjustDebugShopCurrency(-stepAmount);
            }

            if (GUILayout.Button(string.Format("+{0}", stepAmount)))
            {
                AdjustDebugShopCurrency(stepAmount);
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Set", GUILayout.Width(24.0f));
            m_debugShopCurrencyInput = GUILayout.TextField(m_debugShopCurrencyInput);
            if (GUILayout.Button("Apply", GUILayout.Width(56.0f)))
            {
                ApplyDebugShopCurrency(m_debugShopCurrencyInput);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
#endif

        public void RefreshView()
        {
            ShopItem[] shopItems = GetShopItems();
            RefreshOwnedCurrencyText();
            RefreshSellButtons();
            ClampPurchaseAmount();
            RefreshDisplayedItemTexts();
            RefreshPurchaseAmountText();
            RefreshTotalPriceText();
            RefreshSellButtonVisuals();
            RefreshAmountButtons();
            RefreshBuyButton();
            if (m_inventory != null)
            {
                m_inventory.SetShopItems(shopItems);
            }
        }

        public void RefreshDisplayedItemTextsForExternalRequest()
        {
            RefreshDisplayedItemTexts();
        }

        public void HandleSellButtonPointerEnter(int itemIndex)
        {
            if (!HasItemDefinition(itemIndex))
            {
                return;
            }

            if (m_inventory != null)
            {
                m_inventory.HandleShopInteractionStarted();
            }

            m_hoveredItemIndex = itemIndex;
            RefreshView();
        }

        public void HandleSellButtonPointerExit(int itemIndex)
        {
            if (m_hoveredItemIndex != itemIndex)
            {
                return;
            }

            m_hoveredItemIndex = k_noSelectionIndex;
            RefreshView();
        }

        public void HandleSellButtonPointerClick(int itemIndex)
        {
            if (!HasItemDefinition(itemIndex))
            {
                return;
            }

            if (m_inventory != null)
            {
                m_inventory.HandleShopInteractionStarted();
            }

            m_selectedItemIndex = itemIndex;
            ResetPurchaseAmount();
            RefreshView();
        }

        private void BindButtons()
        {
            if (m_buyButton != null)
            {
                m_buyButton.onClick.RemoveListener(OnClickBuy);
                m_buyButton.onClick.AddListener(OnClickBuy);
            }

            if (m_amountUpButton != null)
            {
                m_amountUpButton.onClick.RemoveListener(OnClickAmountUp);
                m_amountUpButton.onClick.AddListener(OnClickAmountUp);
            }

            if (m_amountDownButton != null)
            {
                m_amountDownButton.onClick.RemoveListener(OnClickAmountDown);
                m_amountDownButton.onClick.AddListener(OnClickAmountDown);
            }

            if (m_sellButtonInteractions == null)
            {
                return;
            }

            for (int i = 0; i < m_sellButtonInteractions.Length; i++)
            {
                if (m_sellButtonInteractions[i] != null)
                {
                    m_sellButtonInteractions[i].Initialize(this, i);
                }
            }
        }

        private void UnbindButtons()
        {
            if (m_buyButton != null)
            {
                m_buyButton.onClick.RemoveListener(OnClickBuy);
            }

            if (m_amountUpButton != null)
            {
                m_amountUpButton.onClick.RemoveListener(OnClickAmountUp);
            }

            if (m_amountDownButton != null)
            {
                m_amountDownButton.onClick.RemoveListener(OnClickAmountDown);
            }
        }

        private void SubscribeInventoryEvents()
        {
            App.SaveDataManager.ShopInventoryManager.OnInventoryChanged -= HandleInventoryChanged;
            App.SaveDataManager.ShopInventoryManager.OnInventoryChanged += HandleInventoryChanged;
        }

        private void UnsubscribeInventoryEvents()
        {
            if (App.SaveDataManager != null)
            {
                App.SaveDataManager.ShopInventoryManager.OnInventoryChanged -= HandleInventoryChanged;
            }
        }

        private void CacheSceneReferences()
        {
            if (m_sellsRoot == null)
            {
                m_sellsRoot = FindChildComponent<RectTransform>("Sells");
            }

            if (m_inventoryRoot == null)
            {
                Transform inventoryTransform = FindChildTransform("Inventory");
                m_inventoryRoot = inventoryTransform != null ? inventoryTransform.gameObject : null;
            }

            if (m_buyButton == null)
            {
                m_buyButton = FindChildComponent<Button>("BuyButton");
            }

            if (m_amountUpButton == null)
            {
                m_amountUpButton = FindChildComponent<Button>("AmountUp");
            }

            if (m_amountDownButton == null)
            {
                m_amountDownButton = FindChildComponent<Button>("AmountDown");
            }

            if (m_itemNameText == null)
            {
                m_itemNameText = FindTextComponent("ItemName");
            }

            if (m_itemDescriptionText == null)
            {
                m_itemDescriptionText = FindTextComponent("ItemDescription");
            }

            if (m_itemAmountText == null)
            {
                m_itemAmountText = FindTextComponent("ItemAmount");
            }

            if (m_itemTotalPriceText == null)
            {
                m_itemTotalPriceText = FindTextComponent("ItemTotalPrice");
            }

            if (m_ownedCurrencyText == null)
            {
                m_ownedCurrencyText = FindTextComponent("OwnedCurrency");
                if (m_ownedCurrencyText == null)
                {
                    m_ownedCurrencyText = FindTextComponent("ValueText");
                }
            }

            if (m_inventory == null && m_inventoryRoot != null)
            {
                m_inventory = m_inventoryRoot.GetComponent<Inventory>();
                if (m_inventory == null)
                {
                    m_inventory = m_inventoryRoot.AddComponent<Inventory>();
                }
            }
        }

        private void CacheSellButtons()
        {
            if (m_sellsRoot == null)
            {
                m_sellButtons = System.Array.Empty<Button>();
                m_sellIconImages = System.Array.Empty<Image>();
                m_sellButtonInteractions = System.Array.Empty<ShopSellButtonInteraction>();
                return;
            }

            int childCount = m_sellsRoot.childCount;
            m_sellButtons = new Button[childCount];
            m_sellIconImages = new Image[childCount];
            m_sellButtonInteractions = new ShopSellButtonInteraction[childCount];
            for (int i = 0; i < childCount; i++)
            {
                Transform childTransform = m_sellsRoot.GetChild(i);
                Button sellButton = childTransform.GetComponent<Button>();
                Image iconImage = FindSellIconImage(childTransform, sellButton);
                ShopSellButtonInteraction interaction = childTransform.GetComponent<ShopSellButtonInteraction>();
                if (interaction == null)
                {
                    interaction = childTransform.gameObject.AddComponent<ShopSellButtonInteraction>();
                }

                m_sellButtons[i] = sellButton;
                m_sellIconImages[i] = iconImage;
                m_sellButtonInteractions[i] = interaction;
            }
        }

        private void ResetSelection()
        {
            m_selectedItemIndex = HasItemDefinition(m_defaultSelectedIndex) ? m_defaultSelectedIndex : GetFirstValidItemIndex();
            m_hoveredItemIndex = k_noSelectionIndex;
            ResetPurchaseAmount();
        }

        private void ResetPurchaseAmount()
        {
            m_currentPurchaseAmount = k_minPurchaseAmount;
        }

        private void RefreshSellButtons()
        {
            for (int i = 0; i < m_sellButtons.Length; i++)
            {
                bool hasItemDefinition = HasItemDefinition(i);
                m_sellButtons[i].gameObject.SetActive(hasItemDefinition);
                if (!hasItemDefinition)
                {
                    continue;
                }

                RefreshSellButtonIcon(m_sellIconImages[i], GetShopItemAt(i));
                m_sellButtons[i].interactable = true;
            }
        }

        private void RefreshDisplayedItemTexts()
        {
            ShopItem displayedItemDefinition = GetDisplayedItemDefinition();
            SetText(m_itemNameText, displayedItemDefinition != null ? displayedItemDefinition.ItemName : string.Empty);
            SetText(m_itemDescriptionText, displayedItemDefinition != null ? displayedItemDefinition.Description : string.Empty);
        }

        private void RefreshPurchaseAmountText()
        {
            if (m_inventory != null && m_inventory.IsSellModeActive)
            {
                SetText(m_itemAmountText, m_inventory.GetSellAmount().ToString());
                return;
            }

            SetText(m_itemAmountText, GetSelectedItemDefinition() != null ? m_currentPurchaseAmount.ToString() : string.Empty);
        }

        private void RefreshTotalPriceText()
        {
            if (m_inventory != null && m_inventory.IsSellModeActive)
            {
                SetText(m_itemTotalPriceText, m_inventory.GetSellTotalPrice().ToString());
                return;
            }

            ShopItem selectedItemDefinition = GetSelectedItemDefinition();
            SetText(m_itemTotalPriceText, selectedItemDefinition != null ? (selectedItemDefinition.Price * m_currentPurchaseAmount).ToString() : string.Empty);
        }

        private void RefreshSellButtonVisuals()
        {
            int highlightedItemIndex = HasItemDefinition(m_hoveredItemIndex) ? m_hoveredItemIndex : m_selectedItemIndex;
            for (int i = 0; i < m_sellButtons.Length; i++)
            {
                Image sellButtonImage = m_sellButtons[i] != null ? m_sellButtons[i].targetGraphic as Image : null;
                if (sellButtonImage != null)
                {
                    sellButtonImage.color = i == highlightedItemIndex ? m_selectedSlotColor : m_unselectedSlotColor;
                }
            }
        }

        private void RefreshOwnedCurrencyText()
        {
            SetText(m_ownedCurrencyText, App.SaveDataManager.CurrencyManager.GetAmount(CurrencyType.ShopCurrency).ToString());
        }

        private void RefreshAmountButtons()
        {
            if (m_inventory != null && m_inventory.IsSellModeActive)
            {
                if (m_amountDownButton != null)
                {
                    m_amountDownButton.interactable = m_inventory.CanDecreaseSellAmount();
                }

                if (m_amountUpButton != null)
                {
                    m_amountUpButton.interactable = m_inventory.CanIncreaseSellAmount();
                }

                return;
            }

            ShopItem selectedItemDefinition = GetSelectedItemDefinition();
            int maxPurchasableAmount = selectedItemDefinition != null ? App.SaveDataManager.ShopInventoryManager.GetMaxPurchasableAmount(selectedItemDefinition) : 0;
            if (m_amountDownButton != null)
            {
                m_amountDownButton.interactable = selectedItemDefinition != null && m_currentPurchaseAmount > k_minPurchaseAmount;
            }

            if (m_amountUpButton != null)
            {
                m_amountUpButton.interactable = selectedItemDefinition != null && maxPurchasableAmount > 0 && m_currentPurchaseAmount < maxPurchasableAmount;
            }
        }

        private void RefreshBuyButton()
        {
            if (m_buyButton == null)
            {
                return;
            }

            if (m_inventory != null && m_inventory.IsSellModeActive)
            {
                m_buyButton.interactable = m_inventory.CanSellSelectedItem();
                return;
            }

            ShopItem selectedItemDefinition = GetSelectedItemDefinition();
            m_buyButton.interactable = selectedItemDefinition != null && App.SaveDataManager.ShopInventoryManager.CanPurchase(selectedItemDefinition, m_currentPurchaseAmount);
        }

        private void OnClickBuy()
        {
            if (m_inventory != null && m_inventory.IsSellModeActive)
            {
                if (m_inventory.TrySellSelectedItem())
                {
                    RefreshView();
                }

                return;
            }

            ShopItem selectedItemDefinition = GetSelectedItemDefinition();
            if (selectedItemDefinition == null)
            {
                return;
            }

            if (App.SaveDataManager.ShopInventoryManager.TryPurchase(selectedItemDefinition, m_currentPurchaseAmount))
            {
                ResetPurchaseAmount();
                RefreshView();
            }
        }

        private void OnClickAmountUp()
        {
            if (m_inventory != null && m_inventory.IsSellModeActive)
            {
                m_inventory.IncreaseSellAmount();
                return;
            }

            ShopItem selectedItemDefinition = GetSelectedItemDefinition();
            if (selectedItemDefinition == null)
            {
                return;
            }

            int maxPurchasableAmount = App.SaveDataManager.ShopInventoryManager.GetMaxPurchasableAmount(selectedItemDefinition);
            if (maxPurchasableAmount > 0 && m_currentPurchaseAmount < maxPurchasableAmount)
            {
                m_currentPurchaseAmount++;
                RefreshView();
            }
        }

        private void OnClickAmountDown()
        {
            if (m_inventory != null && m_inventory.IsSellModeActive)
            {
                m_inventory.DecreaseSellAmount();
                return;
            }

            if (m_currentPurchaseAmount > k_minPurchaseAmount)
            {
                m_currentPurchaseAmount--;
                RefreshView();
            }
        }

        private void ClampPurchaseAmount()
        {
            ShopItem selectedItemDefinition = GetSelectedItemDefinition();
            if (selectedItemDefinition == null)
            {
                m_currentPurchaseAmount = k_minPurchaseAmount;
                return;
            }

            int maxPurchasableAmount = App.SaveDataManager.ShopInventoryManager.GetMaxPurchasableAmount(selectedItemDefinition);
            m_currentPurchaseAmount = maxPurchasableAmount > 0
                ? Mathf.Clamp(m_currentPurchaseAmount, k_minPurchaseAmount, maxPurchasableAmount)
                : k_minPurchaseAmount;
        }

        private int GetFirstValidItemIndex()
        {
            int visibleItemCount = GetVisibleItemCount();
            for (int i = 0; i < visibleItemCount; i++)
            {
                if (GetShopItemAt(i) != null)
                {
                    return i;
                }
            }

            return k_noSelectionIndex;
        }

        private int GetVisibleItemCount()
        {
            ShopItem[] shopItems = GetShopItems();
            if (shopItems == null)
            {
                return 0;
            }

            return m_sellButtons == null ? shopItems.Length : Mathf.Min(shopItems.Length, m_sellButtons.Length);
        }

        private bool HasItemDefinition(int itemIndex)
        {
            int visibleItemCount = GetVisibleItemCount();
            return itemIndex >= 0 && itemIndex < visibleItemCount && GetShopItemAt(itemIndex) != null;
        }

        private ShopItem GetDisplayedItemDefinition()
        {
            int displayedItemIndex = HasItemDefinition(m_hoveredItemIndex) ? m_hoveredItemIndex : m_selectedItemIndex;
            return HasItemDefinition(displayedItemIndex) ? GetShopItemAt(displayedItemIndex) : null;
        }

        private ShopItem GetSelectedItemDefinition()
        {
            return HasItemDefinition(m_selectedItemIndex) ? GetShopItemAt(m_selectedItemIndex) : null;
        }

        private ShopItem[] GetShopItems()
        {
            if (m_shopItemDatabase != null && m_shopItemDatabase.ShopItems != null && m_shopItemDatabase.ShopItems.Length > 0)
            {
                return m_shopItemDatabase.ShopItems;
            }

            return m_shopItems;
        }

        private ShopItem GetShopItemAt(int itemIndex)
        {
            ShopItem[] shopItems = GetShopItems();
            if (shopItems == null || itemIndex < 0 || itemIndex >= shopItems.Length)
            {
                return null;
            }

            return shopItems[itemIndex];
        }

        private Image FindSellIconImage(Transform sellButtonTransform, Button sellButton)
        {
            for (int i = 0; i < sellButtonTransform.childCount; i++)
            {
                Image childImage = sellButtonTransform.GetChild(i).GetComponent<Image>();
                if (childImage != null)
                {
                    return childImage;
                }
            }

            return sellButton != null ? sellButton.targetGraphic as Image : null;
        }

        private void RefreshSellButtonIcon(Image iconImage, ShopItem itemDefinition)
        {
            if (iconImage == null)
            {
                return;
            }

            iconImage.sprite = itemDefinition != null ? itemDefinition.Icon : null;
            iconImage.enabled = itemDefinition != null && itemDefinition.Icon != null;
            iconImage.color = Color.white;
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

#if UNITY_EDITOR
        private void AdjustDebugShopCurrency(int amountDelta)
        {
            CurrencyManager currencyManager = App.SaveDataManager.CurrencyManager;
            currencyManager.SetAmount(CurrencyType.ShopCurrency, currencyManager.GetAmount(CurrencyType.ShopCurrency) + amountDelta);
            App.SaveDataManager.Save();
            SyncDebugShopCurrencyInput();
            RefreshView();
        }

        private void ApplyDebugShopCurrency(string inputValue)
        {
            int parsedAmount;
            if (!int.TryParse(inputValue, out parsedAmount))
            {
                return;
            }

            App.SaveDataManager.CurrencyManager.SetAmount(CurrencyType.ShopCurrency, parsedAmount);
            App.SaveDataManager.Save();
            SyncDebugShopCurrencyInput();
            RefreshView();
        }

        private void SyncDebugShopCurrencyInput()
        {
            m_debugShopCurrencyInput = App.SaveDataManager.CurrencyManager.GetAmount(CurrencyType.ShopCurrency).ToString();
        }
#endif

        private void HandleInventoryChanged()
        {
            RefreshView();
        }
    
        private void CacheDataReferences()
        {
            if (m_shopItemDatabase == null)
            {
                m_shopItemDatabase = ShopItemDatabase.LoadRuntimeDatabase();
            }
        }
    }
}
