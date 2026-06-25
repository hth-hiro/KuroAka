using UnityEngine;

namespace KuroAka
{
    public static class ShopGameplayInventoryProvider
    {
        private static ShopItemDatabase s_shopItemDatabase;
        private static ShopInventoryManager s_shopInventoryManager;
        private static ShopEquippedCharmInventory s_sharedCharmInventory;

        public static bool TryBindPlayerCharmController(PlayerCharmController playerCharmController)
        {
            if (playerCharmController == null)
            {
                return false;
            }

            ShopEquippedCharmInventory charmInventory = GetSharedCharmInventory();
            if (charmInventory == null)
            {
                return false;
            }

            playerCharmController.SetInventory(charmInventory);
            return true;
        }

        public static ShopEquippedCharmInventory GetSharedCharmInventory()
        {
            if (App.SaveDataManager == null)
            {
                return null;
            }

            ShopItemDatabase shopItemDatabase = LoadShopItemDatabase();
            if (shopItemDatabase == null)
            {
                return null;
            }

            ShopInventoryManager shopInventoryManager = App.SaveDataManager.ShopInventoryManager;
            if (s_sharedCharmInventory == null || !object.ReferenceEquals(s_shopInventoryManager, shopInventoryManager))
            {
                s_shopInventoryManager = shopInventoryManager;
                s_sharedCharmInventory = new ShopEquippedCharmInventory(shopInventoryManager, shopItemDatabase.ShopItemsById);
            }

            return s_sharedCharmInventory;
        }

        public static ShopItemDatabase LoadShopItemDatabase()
        {
            if (s_shopItemDatabase != null)
            {
                return s_shopItemDatabase;
            }

            s_shopItemDatabase = ShopItemDatabase.LoadRuntimeDatabase();
            return s_shopItemDatabase;
        }
    }
}
