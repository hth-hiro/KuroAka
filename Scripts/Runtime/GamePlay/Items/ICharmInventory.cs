using System;

namespace KuroAka
{
    public interface ICharmInventory
    {
        event Action<int, int> OnSlotCountChanged;

        int GetSlotCount(int slotIndex);
        bool TryConsume(int slotIndex);
    }
}
