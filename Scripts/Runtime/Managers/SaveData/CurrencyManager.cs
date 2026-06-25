using UnityEngine;

namespace KuroAka
{
    public class CurrencyManager
    {
        private readonly SaveDataManager m_saveDataManager;

        public CurrencyManager(SaveDataManager saveDataManager)
        {
            m_saveDataManager = saveDataManager;
        }

        public int GetAmount(CurrencyType currencyType)
        {
            CurrencyWalletData wallet = m_saveDataManager.CurrentData.Wallet;

            switch (currencyType)
            {
                case CurrencyType.ShopCurrency:
                    return wallet.CurrencyB;
                case CurrencyType.WeaponUpgradeCurrency:
                default:
                    return wallet.CurrencyA;
            }
        }

        public void SetAmount(CurrencyType currencyType, int amount)
        {
            CurrencyWalletData wallet = m_saveDataManager.CurrentData.Wallet;
            int clampedAmount = Mathf.Max(0, amount);

            switch (currencyType)
            {
                case CurrencyType.ShopCurrency:
                    wallet.CurrencyB = clampedAmount;
                    break;
                case CurrencyType.WeaponUpgradeCurrency:
                default:
                    wallet.CurrencyA = clampedAmount;
                    break;
            }
        }

        public void Add(CurrencyType currencyType, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrencyWalletData wallet = m_saveDataManager.CurrentData.Wallet;

            switch (currencyType)
            {
                case CurrencyType.ShopCurrency:
                    wallet.CurrencyB += amount;
                    break;
                case CurrencyType.WeaponUpgradeCurrency:
                default:
                    wallet.CurrencyA += amount;
                    break;
            }
        }

        public bool CanSpend(CurrencyType currencyType, int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            return GetAmount(currencyType) >= amount;
        }

        public bool TrySpend(CurrencyType currencyType, int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (!CanSpend(currencyType, amount))
            {
                return false;
            }

            CurrencyWalletData wallet = m_saveDataManager.CurrentData.Wallet;

            switch (currencyType)
            {
                case CurrencyType.ShopCurrency:
                    wallet.CurrencyB = Mathf.Max(0, wallet.CurrencyB - amount);
                    return true;
                case CurrencyType.WeaponUpgradeCurrency:
                default:
                    wallet.CurrencyA = Mathf.Max(0, wallet.CurrencyA - amount);
                    return true;
            }
        }
    }
}