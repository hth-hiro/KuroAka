using System;
using System.Collections.Generic;

namespace KuroAka
{
    public sealed class ShopEquippedCharmInventory : ICharmInventory, ICharmSlotItemProvider
    {
        private readonly ShopInventoryManager m_shopInventoryManager;
        private readonly IReadOnlyDictionary<string, ShopItem> m_shopItemsById;
        private bool m_isRefreshingInventory;

        public ShopEquippedCharmInventory(ShopInventoryManager shopInventoryManager, IReadOnlyDictionary<string, ShopItem> shopItemsById)
        {
            m_shopInventoryManager = shopInventoryManager;
            m_shopItemsById = shopItemsById;
            m_shopInventoryManager.OnInventoryChanged += HandleInventoryChanged;
            EnsureGameplayValidInventory();
        }

        public event Action<int, int> OnSlotCountChanged;

        public int GetSlotCount(int slotIndex)
        {
            return m_shopInventoryManager.GetEquippedCount(slotIndex);
        }

        public bool TryConsume(int slotIndex)
        {
            EnsureGameplayValidInventory();
            if (!m_shopInventoryManager.TryConsumeEquippedSlot(slotIndex))
            {
                return false;
            }

            RaiseSlotCountChanged(slotIndex);
            return true;
        }

        public bool TryGetSlotItem(int slotIndex, out ShopItem shopItem)
        {
            shopItem = null;
            EnsureGameplayValidInventory();
            ShopEquippedSlotData equippedSlot = m_shopInventoryManager.GetEquippedSlot(slotIndex);
            if (equippedSlot == null || equippedSlot.IsEmpty)
            {
                return false;
            }

            return m_shopItemsById.TryGetValue(equippedSlot.ItemId, out shopItem) && shopItem != null;
        }

        private void HandleInventoryChanged()
        {
            if (m_isRefreshingInventory)
            {
                return;
            }

            m_isRefreshingInventory = true;
            EnsureGameplayValidInventory();
            for (int i = 0; i < ShopInventoryManager.EquipSlotCount; i++)
            {
                RaiseSlotCountChanged(i);
            }

            m_isRefreshingInventory = false;
        }

        private void RaiseSlotCountChanged(int slotIndex)
        {
            OnSlotCountChanged?.Invoke(slotIndex, GetSlotCount(slotIndex));
        }

        private void EnsureGameplayValidInventory()
        {
            m_shopInventoryManager.ValidateEquippedSlotsForGameplay(m_shopItemsById);
        }
    }
}
