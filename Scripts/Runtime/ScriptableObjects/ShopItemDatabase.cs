using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [CreateAssetMenu(fileName = "ShopItemDatabase", menuName = "KuroAka/Shop Item Database")]
    public class ShopItemDatabase : ScriptableObject
    {
        public const string RuntimeResourcePath = "App/ShopItemDatabase";

        [SerializeField] private ShopItem[] m_shopItems;

        private Dictionary<string, ShopItem> m_shopItemsById;

        public ShopItem[] ShopItems
        {
            get { return m_shopItems; }
        }

        public IReadOnlyDictionary<string, ShopItem> ShopItemsById
        {
            get
            {
                EnsureLookup();
                return m_shopItemsById;
            }
        }

        public static ShopItemDatabase LoadRuntimeDatabase()
        {
            return Resources.Load<ShopItemDatabase>(RuntimeResourcePath);
        }

        private void OnEnable()
        {
            RebuildLookup();
        }

        private void OnValidate()
        {
            RebuildLookup();
        }

        public bool TryGetShopItem(string itemId, out ShopItem shopItem)
        {
            shopItem = null;
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return false;
            }

            EnsureLookup();
            return m_shopItemsById.TryGetValue(itemId.Trim(), out shopItem) && shopItem != null;
        }

        private void EnsureLookup()
        {
            if (m_shopItemsById != null)
            {
                return;
            }

            RebuildLookup();
        }

        private void RebuildLookup()
        {
            m_shopItemsById = new Dictionary<string, ShopItem>(StringComparer.Ordinal);
            if (m_shopItems == null)
            {
                return;
            }

            for (int i = 0; i < m_shopItems.Length; i++)
            {
                ShopItem shopItem = m_shopItems[i];
                if (shopItem == null || string.IsNullOrWhiteSpace(shopItem.ItemId))
                {
                    continue;
                }

                m_shopItemsById[shopItem.ItemId] = shopItem;
            }
        }
    }
}
