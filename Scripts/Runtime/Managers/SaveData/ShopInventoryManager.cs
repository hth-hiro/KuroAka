using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public class ShopInventoryManager
    {
        public const int EquipSlotCount = 3;
        public const int MaxTotalEquippedCount = 10;

        private readonly SaveDataManager m_saveDataManager;
        private readonly CurrencyManager m_currencyManager;
        private readonly int m_maxStackCount;

        public ShopInventoryManager(SaveDataManager saveDataManager, CurrencyManager currencyManager, int maxStackCount)
        {
            m_saveDataManager = saveDataManager;
            m_currencyManager = currencyManager;
            m_maxStackCount = Mathf.Max(1, maxStackCount);
        }

        public event Action OnInventoryChanged;

        public int MaxStackCount
        {
            get { return m_maxStackCount; }
        }

        public IReadOnlyList<ShopInventoryEntryData> Entries
        {
            get { return m_saveDataManager.CurrentData.ShopInventory.Entries; }
        }

        public IReadOnlyList<ShopEquippedSlotData> EquippedSlots
        {
            get { return m_saveDataManager.CurrentData.ShopInventory.EquippedSlots; }
        }

        public void EnsureDataIntegrity()
        {
            ShopInventorySaveData shopInventory = m_saveDataManager.CurrentData.ShopInventory;
            shopInventory.Entries = shopInventory.Entries ?? new List<ShopInventoryEntryData>();
            shopInventory.EquippedSlots = shopInventory.EquippedSlots ?? new List<ShopEquippedSlotData>();

            List<ShopInventoryEntryData> entries = shopInventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                ShopInventoryEntryData entry = entries[i];
                if (entry == null)
                {
                    entries[i] = CreateEmptyInventoryEntry();
                    continue;
                }

                entry.ItemId = entry.ItemId;
                entry.Count = Mathf.Min(entry.Count, m_maxStackCount);
                if (IsEmptyInventoryEntry(entry))
                {
                    entries[i] = CreateEmptyInventoryEntry();
                }
            }

            List<ShopEquippedSlotData> equippedSlots = shopInventory.EquippedSlots;
            while (equippedSlots.Count < EquipSlotCount)
            {
                equippedSlots.Add(new ShopEquippedSlotData());
            }

            while (equippedSlots.Count > EquipSlotCount)
            {
                equippedSlots.RemoveAt(equippedSlots.Count - 1);
            }

            for (int i = 0; i < equippedSlots.Count; i++)
            {
                ShopEquippedSlotData equippedSlot = equippedSlots[i];
                if (equippedSlot == null)
                {
                    equippedSlots[i] = new ShopEquippedSlotData();
                    continue;
                }

                equippedSlot.ItemId = equippedSlot.ItemId;
                equippedSlot.Count = Mathf.Max(0, equippedSlot.Count);
                if (equippedSlot.IsEmpty)
                {
                    equippedSlot.Clear();
                }
            }

            CleanupTrailingEmptyInventorySlots();

            int overflow = Mathf.Max(0, GetTotalEquippedCount() - MaxTotalEquippedCount);
            if (overflow <= 0)
            {
                return;
            }

            for (int i = equippedSlots.Count - 1; i >= 0 && overflow > 0; i--)
            {
                ShopEquippedSlotData equippedSlot = equippedSlots[i];
                if (equippedSlot == null || equippedSlot.IsEmpty)
                {
                    continue;
                }

                int removableCount = Mathf.Min(overflow, equippedSlot.Count);
                TryReturnToInventory(equippedSlot.ItemId, removableCount, entries.Count);
                equippedSlot.Count -= removableCount;
                overflow -= removableCount;
                if (equippedSlot.Count <= 0)
                {
                    equippedSlot.Clear();
                }
            }
        }

        public int GetOwnedCount(string itemId)
        {
            ShopInventoryEntryData entry = FindEntry(itemId);
            return entry != null ? entry.Count : 0;
        }

        public int GetEquippedCount(int slotIndex)
        {
            ShopEquippedSlotData equippedSlot = GetEquippedSlot(slotIndex);
            return equippedSlot != null ? equippedSlot.Count : 0;
        }

        public int GetTotalEquippedCount()
        {
            List<ShopEquippedSlotData> equippedSlots = m_saveDataManager.CurrentData.ShopInventory.EquippedSlots;
            int totalEquippedCount = 0;
            for (int i = 0; i < equippedSlots.Count; i++)
            {
                ShopEquippedSlotData equippedSlot = equippedSlots[i];
                if (equippedSlot == null)
                {
                    continue;
                }

                totalEquippedCount += Mathf.Max(0, equippedSlot.Count);
            }

            return totalEquippedCount;
        }

        public int GetAvailableEquipIncreaseCount(int slotIndex)
        {
            ShopEquippedSlotData equippedSlot = GetEquippedSlot(slotIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty)
            {
                return 0;
            }

            int availableInventoryCount = GetOwnedCount(equippedSlot.ItemId);
            int availableCapacity = Mathf.Max(0, MaxTotalEquippedCount - GetTotalEquippedCount());
            return Mathf.Min(availableInventoryCount, availableCapacity);
        }

        public bool CanEquipShopItem(ShopItem shopItem)
        {
            return shopItem != null
                && !string.IsNullOrWhiteSpace(NormalizeItemId(shopItem.ItemId))
                && shopItem.EffectType != ShopItemEffectType.None;
        }

        public bool CanPurchase(ShopItem shopItem)
        {
            return CanPurchase(shopItem, 1);
        }

        public int GetMaxSellableAmount(ShopItem shopItem)
        {
            if (shopItem == null)
            {
                return 0;
            }

            string itemId = NormalizeItemId(shopItem.ItemId);
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            ShopInventoryEntryData entry = FindEntry(itemId);
            return entry != null ? entry.Count : 0;
        }

        public bool CanSell(ShopItem shopItem, int amount)
        {
            if (amount <= 0)
            {
                return false;
            }

            return amount <= GetMaxSellableAmount(shopItem);
        }

        public bool TryPurchase(ShopItem shopItem)
        {
            return TryPurchase(shopItem, 1);
        }

        public int GetMaxPurchasableAmount(ShopItem shopItem)
        {
            if (shopItem == null)
            {
                return 0;
            }

            string itemId = NormalizeItemId(shopItem.ItemId);
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            ShopInventoryEntryData existingEntry = FindEntry(itemId);
            int remainingStackSpace = existingEntry != null
                ? Mathf.Max(0, m_maxStackCount - existingEntry.Count)
                : m_maxStackCount;

            if (remainingStackSpace <= 0)
            {
                return 0;
            }

            int itemPrice = shopItem.Price;
            if (itemPrice <= 0)
            {
                return remainingStackSpace;
            }

            int ownedCurrency = m_currencyManager.GetAmount(CurrencyType.ShopCurrency);
            int affordableAmount = ownedCurrency / itemPrice;
            return Mathf.Min(remainingStackSpace, affordableAmount);
        }

        public bool CanPurchase(ShopItem shopItem, int amount)
        {
            if (amount <= 0)
            {
                return false;
            }

            return amount <= GetMaxPurchasableAmount(shopItem);
        }

        public bool TryPurchase(ShopItem shopItem, int amount)
        {
            if (shopItem == null)
            {
                return false;
            }

            string itemId = NormalizeItemId(shopItem.ItemId);
            if (string.IsNullOrEmpty(itemId) || !CanPurchase(shopItem, amount))
            {
                return false;
            }

            int totalPrice = shopItem.Price * amount;
            if (totalPrice > 0 && !m_currencyManager.TrySpend(CurrencyType.ShopCurrency, totalPrice))
            {
                return false;
            }

            AddToInventory(itemId, amount, m_saveDataManager.CurrentData.ShopInventory.Entries.Count);
            NotifyInventoryChanged();
            return true;
        }

        public bool TrySell(ShopItem shopItem, int amount)
        {
            if (shopItem == null || !CanSell(shopItem, amount))
            {
                return false;
            }

            string normalizedItemId = NormalizeItemId(shopItem.ItemId);
            ShopInventoryEntryData entry = FindEntry(normalizedItemId);
            if (entry == null || entry.Count < amount)
            {
                return false;
            }

            entry.Count -= amount;
            if (entry.Count <= 0)
            {
                int inventoryIndex = m_saveDataManager.CurrentData.ShopInventory.Entries.IndexOf(entry);
                if (inventoryIndex >= 0)
                {
                    m_saveDataManager.CurrentData.ShopInventory.Entries[inventoryIndex] = CreateEmptyInventoryEntry();
                }
            }

            int totalSellPrice = shopItem.SellPrice * amount;
            if (totalSellPrice > 0)
            {
                m_currencyManager.Add(CurrencyType.ShopCurrency, totalSellPrice);
            }

            CleanupTrailingEmptyInventorySlots();
            NotifyInventoryChanged();
            return true;
        }

        public bool TrySwapInventoryEntries(int fromIndex, int toIndex)
        {
            List<ShopInventoryEntryData> entries = m_saveDataManager.CurrentData.ShopInventory.Entries;
            if (!IsValidOccupiedInventoryIndex(fromIndex) || toIndex < 0 || fromIndex == toIndex)
            {
                return false;
            }

            EnsureInventorySlotCapacity(toIndex);
            ShopInventoryEntryData cachedEntry = entries[fromIndex];
            entries[fromIndex] = entries[toIndex];
            entries[toIndex] = cachedEntry;
            CleanupTrailingEmptyInventorySlots();
            NotifyInventoryChanged();
            return true;
        }

        public bool TryMergeInventoryEntries(int fromIndex, int toIndex)
        {
            if (!IsValidOccupiedInventoryIndex(fromIndex) || !IsValidOccupiedInventoryIndex(toIndex) || fromIndex == toIndex)
            {
                return false;
            }

            List<ShopInventoryEntryData> entries = m_saveDataManager.CurrentData.ShopInventory.Entries;
            ShopInventoryEntryData sourceEntry = entries[fromIndex];
            ShopInventoryEntryData targetEntry = entries[toIndex];
            if (sourceEntry == null || targetEntry == null)
            {
                return false;
            }

            if (!string.Equals(sourceEntry.ItemId, targetEntry.ItemId, StringComparison.Ordinal))
            {
                return false;
            }

            int movableCount = Mathf.Min(sourceEntry.Count, Mathf.Max(0, m_maxStackCount - targetEntry.Count));
            if (movableCount <= 0)
            {
                return false;
            }

            targetEntry.Count += movableCount;
            sourceEntry.Count -= movableCount;
            if (sourceEntry.Count <= 0)
            {
                entries[fromIndex] = CreateEmptyInventoryEntry();
            }

            CleanupTrailingEmptyInventorySlots();
            NotifyInventoryChanged();
            return true;
        }

        public bool TryMoveInventoryEntryToSlot(int fromIndex, int targetSlotIndex)
        {
            List<ShopInventoryEntryData> entries = m_saveDataManager.CurrentData.ShopInventory.Entries;
            if (!IsValidOccupiedInventoryIndex(fromIndex) || targetSlotIndex < 0 || fromIndex == targetSlotIndex)
            {
                return false;
            }

            EnsureInventorySlotCapacity(targetSlotIndex);
            ShopInventoryEntryData movingEntry = entries[fromIndex];
            ShopInventoryEntryData targetEntry = entries[targetSlotIndex];
            entries[targetSlotIndex] = movingEntry;
            entries[fromIndex] = IsEmptyInventoryEntry(targetEntry) ? CreateEmptyInventoryEntry() : targetEntry;
            CleanupTrailingEmptyInventorySlots();
            NotifyInventoryChanged();
            return true;
        }

        public bool TryMoveInventoryToEquipSlot(int inventoryIndex, int equipSlotIndex, int amount)
        {
            if (amount <= 0 || !IsValidEquipSlotIndex(equipSlotIndex))
            {
                return false;
            }

            ShopInventoryEntryData entry = GetEntryAt(inventoryIndex);
            if (entry == null || entry.Count < amount)
            {
                return false;
            }

            if (GetTotalEquippedCount() + amount > MaxTotalEquippedCount)
            {
                return false;
            }

            ShopEquippedSlotData equippedSlot = GetEquippedSlot(equipSlotIndex);
            string itemId = entry.ItemId;
            if (!equippedSlot.IsEmpty && !string.Equals(equippedSlot.ItemId, itemId, StringComparison.Ordinal))
            {
                return false;
            }

            equippedSlot.ItemId = itemId;
            equippedSlot.Count += amount;
            entry.Count -= amount;
            if (entry.Count <= 0)
            {
                m_saveDataManager.CurrentData.ShopInventory.Entries[inventoryIndex] = CreateEmptyInventoryEntry();
            }

            CleanupTrailingEmptyInventorySlots();
            NotifyInventoryChanged();
            return true;
        }

        public bool TryMoveInventoryToEquipSlotOrSwap(int inventoryIndex, int equipSlotIndex, int amount)
        {
            if (amount <= 0 || !IsValidEquipSlotIndex(equipSlotIndex))
            {
                return false;
            }

            ShopInventoryEntryData entry = GetEntryAt(inventoryIndex);
            if (entry == null || entry.Count < amount)
            {
                return false;
            }

            ShopEquippedSlotData equippedSlot = GetEquippedSlot(equipSlotIndex);
            if (equippedSlot == null)
            {
                return false;
            }

            if (equippedSlot.IsEmpty || string.Equals(equippedSlot.ItemId, entry.ItemId, StringComparison.Ordinal))
            {
                return TryMoveInventoryToEquipSlot(inventoryIndex, equipSlotIndex, amount);
            }

            int newTotalEquippedCount = GetTotalEquippedCount() - equippedSlot.Count + amount;
            if (newTotalEquippedCount > MaxTotalEquippedCount)
            {
                return false;
            }

            int preferredInventoryIndex = entry.Count - amount <= 0 ? inventoryIndex : m_saveDataManager.CurrentData.ShopInventory.Entries.Count;
            if (!TryReturnToInventory(equippedSlot.ItemId, equippedSlot.Count, preferredInventoryIndex))
            {
                return false;
            }

            string nextItemId = entry.ItemId;
            entry.Count -= amount;
            if (entry.Count <= 0)
            {
                m_saveDataManager.CurrentData.ShopInventory.Entries[inventoryIndex] = CreateEmptyInventoryEntry();
            }

            equippedSlot.ItemId = nextItemId;
            equippedSlot.Count = amount;
            CleanupTrailingEmptyInventorySlots();
            NotifyInventoryChanged();
            return true;
        }

        public bool TryMoveEquipSlotToInventory(int equipSlotIndex, int amount)
        {
            return TryMoveEquipSlotToInventory(equipSlotIndex, amount, m_saveDataManager.CurrentData.ShopInventory.Entries.Count);
        }

        public bool TryMoveEquipSlotToInventory(int equipSlotIndex, int amount, int preferredInventoryIndex)
        {
            if (amount <= 0 || !IsValidEquipSlotIndex(equipSlotIndex))
            {
                return false;
            }

            ShopEquippedSlotData equippedSlot = GetEquippedSlot(equipSlotIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty || equippedSlot.Count < amount)
            {
                return false;
            }

            if (!TryReturnToInventory(equippedSlot.ItemId, amount, preferredInventoryIndex))
            {
                return false;
            }

            equippedSlot.Count -= amount;
            if (equippedSlot.Count <= 0)
            {
                equippedSlot.Clear();
            }

            NotifyInventoryChanged();
            return true;
        }

        public bool TryMoveEquipSlotToInventorySlot(int equipSlotIndex, int amount, int targetInventoryIndex)
        {
            if (amount <= 0 || !IsValidEquipSlotIndex(equipSlotIndex) || targetInventoryIndex < 0)
            {
                return false;
            }

            ShopEquippedSlotData equippedSlot = GetEquippedSlot(equipSlotIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty || equippedSlot.Count < amount)
            {
                return false;
            }

            if (amount > m_maxStackCount)
            {
                return false;
            }

            List<ShopInventoryEntryData> entries = m_saveDataManager.CurrentData.ShopInventory.Entries;
            EnsureInventorySlotCapacity(targetInventoryIndex);

            ShopInventoryEntryData targetEntry = entries[targetInventoryIndex];
            if (!IsEmptyInventoryEntry(targetEntry))
            {
                return false;
            }

            entries[targetInventoryIndex] = new ShopInventoryEntryData
            {
                ItemId = equippedSlot.ItemId,
                Count = amount,
            };

            equippedSlot.Count -= amount;
            if (equippedSlot.Count <= 0)
            {
                equippedSlot.Clear();
            }

            CleanupTrailingEmptyInventorySlots();
            NotifyInventoryChanged();
            return true;
        }

        public bool TryMergeEquipSlotToInventoryEntry(int equipSlotIndex, int amount, int targetInventoryIndex)
        {
            if (amount <= 0 || !IsValidEquipSlotIndex(equipSlotIndex) || !IsValidOccupiedInventoryIndex(targetInventoryIndex))
            {
                return false;
            }

            ShopEquippedSlotData equippedSlot = GetEquippedSlot(equipSlotIndex);
            ShopInventoryEntryData targetEntry = GetEntryAt(targetInventoryIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty || targetEntry == null || equippedSlot.Count < amount)
            {
                return false;
            }

            if (!string.Equals(equippedSlot.ItemId, targetEntry.ItemId, StringComparison.Ordinal))
            {
                return false;
            }

            int movableCount = Mathf.Min(amount, Mathf.Max(0, m_maxStackCount - targetEntry.Count));
            if (movableCount <= 0)
            {
                return false;
            }

            targetEntry.Count += movableCount;
            equippedSlot.Count -= movableCount;
            if (equippedSlot.Count <= 0)
            {
                equippedSlot.Clear();
            }

            NotifyInventoryChanged();
            return true;
        }

        public bool TrySwapEquipSlotWithInventoryEntry(int equipSlotIndex, int inventoryIndex, ShopItem inventoryShopItem)
        {
            if (!IsValidEquipSlotIndex(equipSlotIndex) || !IsValidOccupiedInventoryIndex(inventoryIndex))
            {
                return false;
            }

            if (!CanEquipShopItem(inventoryShopItem))
            {
                return false;
            }

            ShopEquippedSlotData equippedSlot = GetEquippedSlot(equipSlotIndex);
            ShopInventoryEntryData inventoryEntry = GetEntryAt(inventoryIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty || inventoryEntry == null)
            {
                return false;
            }

            int newTotalEquippedCount = GetTotalEquippedCount() - equippedSlot.Count + inventoryEntry.Count;
            if (newTotalEquippedCount > MaxTotalEquippedCount)
            {
                return false;
            }

            string cachedEquipItemId = equippedSlot.ItemId;
            int cachedEquipCount = equippedSlot.Count;
            equippedSlot.ItemId = inventoryEntry.ItemId;
            equippedSlot.Count = inventoryEntry.Count;
            inventoryEntry.ItemId = cachedEquipItemId;
            inventoryEntry.Count = cachedEquipCount;
            NotifyInventoryChanged();
            return true;
        }

        public bool TryMoveEquipSlotToEquipSlot(int fromSlotIndex, int toSlotIndex, int amount)
        {
            if (amount <= 0 || fromSlotIndex == toSlotIndex || !IsValidEquipSlotIndex(fromSlotIndex) || !IsValidEquipSlotIndex(toSlotIndex))
            {
                return false;
            }

            ShopEquippedSlotData sourceSlot = GetEquippedSlot(fromSlotIndex);
            ShopEquippedSlotData targetSlot = GetEquippedSlot(toSlotIndex);
            if (sourceSlot == null || sourceSlot.IsEmpty || sourceSlot.Count < amount)
            {
                return false;
            }

            if (!targetSlot.IsEmpty && !string.Equals(targetSlot.ItemId, sourceSlot.ItemId, StringComparison.Ordinal))
            {
                return false;
            }

            targetSlot.ItemId = sourceSlot.ItemId;
            targetSlot.Count += amount;
            sourceSlot.Count -= amount;
            if (sourceSlot.Count <= 0)
            {
                sourceSlot.Clear();
            }

            NotifyInventoryChanged();
            return true;
        }

        public bool TrySwapEquipSlots(int fromSlotIndex, int toSlotIndex)
        {
            if (fromSlotIndex == toSlotIndex || !IsValidEquipSlotIndex(fromSlotIndex) || !IsValidEquipSlotIndex(toSlotIndex))
            {
                return false;
            }

            List<ShopEquippedSlotData> equippedSlots = m_saveDataManager.CurrentData.ShopInventory.EquippedSlots;
            ShopEquippedSlotData cachedSlot = equippedSlots[fromSlotIndex];
            equippedSlots[fromSlotIndex] = equippedSlots[toSlotIndex];
            equippedSlots[toSlotIndex] = cachedSlot;
            NotifyInventoryChanged();
            return true;
        }

        public bool TryConsumeEquippedSlot(int equipSlotIndex)
        {
            if (!IsValidEquipSlotIndex(equipSlotIndex))
            {
                return false;
            }

            ShopEquippedSlotData equippedSlot = GetEquippedSlot(equipSlotIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty || equippedSlot.Count <= 0)
            {
                return false;
            }

            equippedSlot.Count--;
            if (equippedSlot.Count <= 0)
            {
                equippedSlot.Clear();
            }

            NotifyInventoryChanged();
            return true;
        }

        public bool TryChangeEquipSlotCount(int equipSlotIndex, int delta)
        {
            if (delta == 0 || !IsValidEquipSlotIndex(equipSlotIndex))
            {
                return false;
            }

            if (delta > 0)
            {
                ShopEquippedSlotData equippedSlot = GetEquippedSlot(equipSlotIndex);
                if (equippedSlot == null || equippedSlot.IsEmpty)
                {
                    return false;
                }

                ShopInventoryEntryData inventoryEntry = FindEntry(equippedSlot.ItemId);
                if (inventoryEntry == null)
                {
                    return false;
                }

                int moveCount = Mathf.Min(delta, inventoryEntry.Count, MaxTotalEquippedCount - GetTotalEquippedCount());
                if (moveCount <= 0)
                {
                    return false;
                }

                equippedSlot.Count += moveCount;
                inventoryEntry.Count -= moveCount;
                if (inventoryEntry.Count <= 0)
                {
                    int inventoryIndex = m_saveDataManager.CurrentData.ShopInventory.Entries.IndexOf(inventoryEntry);
                    if (inventoryIndex >= 0)
                    {
                        m_saveDataManager.CurrentData.ShopInventory.Entries[inventoryIndex] = CreateEmptyInventoryEntry();
                    }
                }

                CleanupTrailingEmptyInventorySlots();
                NotifyInventoryChanged();
                return true;
            }

            return TryMoveEquipSlotToInventory(equipSlotIndex, -delta);
        }

        public bool ValidateEquippedSlotsForGameplay(IReadOnlyDictionary<string, ShopItem> shopItemsById)
        {
            if (shopItemsById == null)
            {
                return false;
            }

            bool hasChanges = false;
            List<ShopEquippedSlotData> equippedSlots = m_saveDataManager.CurrentData.ShopInventory.EquippedSlots;
            for (int i = 0; i < equippedSlots.Count; i++)
            {
                ShopEquippedSlotData equippedSlot = equippedSlots[i];
                if (equippedSlot == null || equippedSlot.IsEmpty)
                {
                    continue;
                }

                ShopItem shopItem;
                bool hasShopItem = shopItemsById.TryGetValue(equippedSlot.ItemId, out shopItem);
                if (hasShopItem && CanEquipShopItem(shopItem))
                {
                    continue;
                }

                if (!TryReturnToInventory(equippedSlot.ItemId, equippedSlot.Count, m_saveDataManager.CurrentData.ShopInventory.Entries.Count))
                {
                    continue;
                }

                equippedSlot.Clear();
                hasChanges = true;
            }

            if (!hasChanges)
            {
                return false;
            }

            CleanupTrailingEmptyInventorySlots();
            NotifyInventoryChanged();
            return true;
        }

        public ShopEquippedSlotData GetEquippedSlot(int slotIndex)
        {
            if (!IsValidEquipSlotIndex(slotIndex))
            {
                return null;
            }

            return m_saveDataManager.CurrentData.ShopInventory.EquippedSlots[slotIndex];
        }

        private ShopInventoryEntryData GetEntryAt(int inventoryIndex)
        {
            if (!IsValidInventoryIndex(inventoryIndex))
            {
                return null;
            }

            ShopInventoryEntryData entry = m_saveDataManager.CurrentData.ShopInventory.Entries[inventoryIndex];
            return IsEmptyInventoryEntry(entry) ? null : entry;
        }

        private bool IsValidInventoryIndex(int inventoryIndex)
        {
            return inventoryIndex >= 0 && inventoryIndex < m_saveDataManager.CurrentData.ShopInventory.Entries.Count;
        }

        private bool IsValidOccupiedInventoryIndex(int inventoryIndex)
        {
            return GetEntryAt(inventoryIndex) != null;
        }

        private bool IsValidEquipSlotIndex(int equipSlotIndex)
        {
            return equipSlotIndex >= 0 && equipSlotIndex < EquipSlotCount;
        }

        private ShopInventoryEntryData FindEntry(string itemId)
        {
            string normalizedItemId = NormalizeItemId(itemId);
            if (string.IsNullOrEmpty(normalizedItemId))
            {
                return null;
            }

            List<ShopInventoryEntryData> entries = m_saveDataManager.CurrentData.ShopInventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                ShopInventoryEntryData entry = entries[i];
                if (IsEmptyInventoryEntry(entry))
                {
                    continue;
                }

                if (string.Equals(entry.ItemId, normalizedItemId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        private void AddToInventory(string itemId, int amount, int insertIndex)
        {
            string normalizedItemId = NormalizeItemId(itemId);
            if (string.IsNullOrEmpty(normalizedItemId) || amount <= 0)
            {
                return;
            }

            ShopInventoryEntryData existingEntry = FindEntry(normalizedItemId);
            if (existingEntry != null)
            {
                existingEntry.Count += amount;
                return;
            }

            ShopInventoryEntryData newEntry = new ShopInventoryEntryData
            {
                ItemId = normalizedItemId,
                Count = amount,
            };

            List<ShopInventoryEntryData> entries = m_saveDataManager.CurrentData.ShopInventory.Entries;
            if (insertIndex >= 0 && insertIndex < entries.Count && IsEmptyInventoryEntry(entries[insertIndex]))
            {
                entries[insertIndex] = newEntry;
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (IsEmptyInventoryEntry(entries[i]))
                {
                    entries[i] = newEntry;
                    return;
                }
            }

            int clampedIndex = Mathf.Clamp(insertIndex, 0, entries.Count);
            entries.Insert(clampedIndex, newEntry);
        }

        private bool TryReturnToInventory(string itemId, int amount, int insertIndex)
        {
            string normalizedItemId = NormalizeItemId(itemId);
            if (string.IsNullOrEmpty(normalizedItemId) || amount <= 0)
            {
                return false;
            }

            ShopInventoryEntryData existingEntry = FindEntry(normalizedItemId);
            if (existingEntry != null)
            {
                if (existingEntry.Count + amount > m_maxStackCount)
                {
                    return false;
                }

                existingEntry.Count += amount;
                return true;
            }

            if (amount > m_maxStackCount)
            {
                return false;
            }

            AddToInventory(normalizedItemId, amount, insertIndex);
            return true;
        }

        private void EnsureInventorySlotCapacity(int targetSlotIndex)
        {
            List<ShopInventoryEntryData> entries = m_saveDataManager.CurrentData.ShopInventory.Entries;
            while (entries.Count <= targetSlotIndex)
            {
                entries.Add(CreateEmptyInventoryEntry());
            }
        }

        private void CleanupTrailingEmptyInventorySlots()
        {
            List<ShopInventoryEntryData> entries = m_saveDataManager.CurrentData.ShopInventory.Entries;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (!IsEmptyInventoryEntry(entries[i]))
                {
                    break;
                }

                entries.RemoveAt(i);
            }
        }

        private bool IsEmptyInventoryEntry(ShopInventoryEntryData entry)
        {
            return entry == null || string.IsNullOrWhiteSpace(entry.ItemId) || entry.Count <= 0;
        }

        private ShopInventoryEntryData CreateEmptyInventoryEntry()
        {
            return new ShopInventoryEntryData
            {
                ItemId = string.Empty,
                Count = 0,
            };
        }

        private string NormalizeItemId(string itemId)
        {
            return string.IsNullOrWhiteSpace(itemId) ? string.Empty : itemId.Trim();
        }

        private void NotifyInventoryChanged()
        {
            EnsureDataIntegrity();
            m_saveDataManager.Save();
            OnInventoryChanged?.Invoke();
        }
    }
}
