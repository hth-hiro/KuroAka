namespace KuroAka
{
    public sealed class StubCharmInventory : ICharmInventory
    {
        private const int k_placeholderCount = 99;

        public event System.Action<int, int> OnSlotCountChanged;

        public int GetSlotCount(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= PlayerCharmController.SlotCount)
            {
                return 0;
            }

            return k_placeholderCount;
        }

        public bool TryConsume(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= PlayerCharmController.SlotCount)
            {
                return false;
            }

            OnSlotCountChanged?.Invoke(slotIndex, k_placeholderCount);
            return true;
        }
    }
}
