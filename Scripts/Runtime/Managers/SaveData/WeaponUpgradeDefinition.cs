using System;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class WeaponUpgradeCostData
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

        public WeaponUpgradeCostData()
        {
        }

        public WeaponUpgradeCostData(CurrencyType currencyType, int amount)
        {
            m_currencyType = currencyType;
            m_amount = Mathf.Max(0, amount);
        }
    }

    [CreateAssetMenu(fileName = "WeaponUpgradeDefinition", menuName = "KuroAka/Weapon Upgrade Definition")]
    public class WeaponUpgradeDefinition : ScriptableObject
    {
        [SerializeField] private WeaponUpgradeType m_upgradeType;
        [SerializeField] private int m_maxLevel = 3;
        [SerializeField] private WeaponUpgradeCostData[] m_levelCosts;
        [SerializeField] private float[] m_levelIncreaseValues;

        public WeaponUpgradeType UpgradeType
        {
            get { return m_upgradeType; }
        }

        public int MaxLevel
        {
            get { return Mathf.Max(1, m_maxLevel); }
        }

        public WeaponUpgradeCostData[] LevelCosts
        {
            get { return m_levelCosts; }
        }

        public float[] LevelIncreaseValues
        {
            get { return m_levelIncreaseValues; }
        }
    }

    [CreateAssetMenu(fileName = "WeaponUpgradeDefinitionDatabase", menuName = "KuroAka/Weapon Upgrade Definition Database")]
    public class WeaponUpgradeDefinitionDatabase : ScriptableObject
    {
        [SerializeField] private WeaponUpgradeDefinition[] m_definitions;

        public WeaponUpgradeDefinition GetDefinition(WeaponUpgradeType upgradeType)
        {
            if (m_definitions == null)
            {
                return null;
            }

            for (int i = 0; i < m_definitions.Length; i++)
            {
                WeaponUpgradeDefinition definition = m_definitions[i];
                if (definition != null && definition.UpgradeType == upgradeType)
                {
                    return definition;
                }
            }

            return null;
        }
    }
}