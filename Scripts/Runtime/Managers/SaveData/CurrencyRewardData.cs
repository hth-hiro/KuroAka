using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class CurrencyRewardData
    {
        [SerializeField] private CurrencyType m_currencyType = CurrencyType.WeaponUpgradeCurrency;
        [SerializeField] private int m_amount;

        public CurrencyType CurrencyType
        {
            get { return m_currencyType; }
        }

        public int Amount
        {
            get { return Mathf.Max(0, m_amount); }
        }

        public CurrencyRewardData()
        {
        }

        public CurrencyRewardData(CurrencyType currencyType, int amount)
        {
            m_currencyType = currencyType;
            m_amount = Mathf.Max(0, amount);
        }
    }
}