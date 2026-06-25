namespace KuroAka
{
    public interface ICharmSlotItemProvider
    {
        bool TryGetSlotItem(int slotIndex, out ShopItem shopItem);
    }
}
