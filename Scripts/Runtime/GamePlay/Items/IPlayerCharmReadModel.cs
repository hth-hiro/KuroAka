using System;

namespace KuroAka
{
    public interface IPlayerCharmReadModel
    {
        int SlotCount { get; }
        int LastUsedSlotIndex { get; }

        CharmId GetSlotCharmId(int slotIndex);
        int GetSlotCount(int slotIndex);
        bool TryGetSlotShopItem(int slotIndex, out ShopItem shopItem);

        bool IsSharedUseLocked { get; }
        float SharedUseRemainingSeconds { get; }
        float SharedUseDurationSeconds { get; }

        bool IsBuffActive(CharmId charmId);
        float GetBuffRemainingSeconds(CharmId charmId);

        event Action OnCharmStateChanged;
    }
}
