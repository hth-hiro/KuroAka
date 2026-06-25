using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    [Serializable]
    public class SaveData
    {
        [SerializeField] private int m_version = 1;
        [SerializeField] private string m_profileName = string.Empty;
        [SerializeField] private long m_createdAtTicksUtc;
        [SerializeField] private int m_totalPlayTimeSeconds;
        [SerializeField] private PlayRecordSaveData m_playRecord = new PlayRecordSaveData();
        [SerializeField] private CurrencyWalletData m_wallet = new CurrencyWalletData();
        [SerializeField] private WeaponUpgradeSaveData m_weaponUpgrade = new WeaponUpgradeSaveData();
        [SerializeField] private StageProgressSaveData m_stageProgress = new StageProgressSaveData();
        [SerializeField] private ShopInventorySaveData m_shopInventory = new ShopInventorySaveData();

        public int Version
        {
            get { return Mathf.Max(1, m_version); }
            set { m_version = Mathf.Max(1, value); }
        }

        public string ProfileName
        {
            get { return string.IsNullOrWhiteSpace(m_profileName) ? string.Empty : m_profileName.Trim(); }
            set { m_profileName = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim(); }
        }

        public long CreatedAtTicksUtc
        {
            get { return Math.Max(0L, m_createdAtTicksUtc); }
            set { m_createdAtTicksUtc = Math.Max(0L, value); }
        }

        public int TotalPlayTimeSeconds
        {
            get
            {
                int normalizedRootValue = Mathf.Max(0, m_totalPlayTimeSeconds);
                int normalizedRecordValue = PlayRecord.TotalPlayTimeSeconds;
                int normalizedValue = Mathf.Max(normalizedRootValue, normalizedRecordValue);
                m_totalPlayTimeSeconds = normalizedValue;
                PlayRecord.TotalPlayTimeSeconds = normalizedValue;
                return normalizedValue;
            }
            set
            {
                int normalizedValue = Mathf.Max(0, value);
                m_totalPlayTimeSeconds = normalizedValue;
                PlayRecord.TotalPlayTimeSeconds = normalizedValue;
            }
        }

        public PlayRecordSaveData PlayRecord
        {
            get
            {
                if (m_playRecord == null)
                {
                    m_playRecord = new PlayRecordSaveData();
                }

                return m_playRecord;
            }
            set
            {
                m_playRecord = value ?? new PlayRecordSaveData();
            }
        }

        public CurrencyWalletData Wallet
        {
            get
            {
                if (m_wallet == null)
                {
                    m_wallet = new CurrencyWalletData();
                }

                return m_wallet;
            }
            set
            {
                m_wallet = value ?? new CurrencyWalletData();
            }
        }

        public WeaponUpgradeSaveData WeaponUpgrade
        {
            get
            {
                if (m_weaponUpgrade == null)
                {
                    m_weaponUpgrade = new WeaponUpgradeSaveData();
                }

                return m_weaponUpgrade;
            }
            set
            {
                m_weaponUpgrade = value ?? new WeaponUpgradeSaveData();
            }
        }

        public StageProgressSaveData StageProgress
        {
            get
            {
                if (m_stageProgress == null)
                {
                    m_stageProgress = new StageProgressSaveData();
                }

                return m_stageProgress;
            }
            set
            {
                m_stageProgress = value ?? new StageProgressSaveData();
            }
        }

        public ShopInventorySaveData ShopInventory
        {
            get
            {
                if (m_shopInventory == null)
                {
                    m_shopInventory = new ShopInventorySaveData();
                }

                return m_shopInventory;
            }
            set
            {
                m_shopInventory = value ?? new ShopInventorySaveData();
            }
        }
    }

    [Serializable]
    public class PlayRecordSaveData
    {
        [SerializeField] private int m_totalPlayTimeSeconds;
        [SerializeField] private List<string> m_defeatedBossIds = new List<string>();
        [SerializeField] private List<string> m_unlockedBossSkillIds = new List<string>();

        public int TotalPlayTimeSeconds
        {
            get { return Mathf.Max(0, m_totalPlayTimeSeconds); }
            set { m_totalPlayTimeSeconds = Mathf.Max(0, value); }
        }

        public List<string> DefeatedBossIds
        {
            get
            {
                if (m_defeatedBossIds == null)
                {
                    m_defeatedBossIds = new List<string>();
                }

                return m_defeatedBossIds;
            }
            set
            {
                m_defeatedBossIds = value ?? new List<string>();
            }
        }

        public List<string> UnlockedBossSkillIds
        {
            get
            {
                if (m_unlockedBossSkillIds == null)
                {
                    m_unlockedBossSkillIds = new List<string>();
                }

                return m_unlockedBossSkillIds;
            }
            set
            {
                m_unlockedBossSkillIds = value ?? new List<string>();
            }
        }

        public bool HasDefeatedBoss(string bossId)
        {
            return ContainsNormalizedValue(DefeatedBossIds, bossId);
        }

        public bool AddDefeatedBoss(string bossId)
        {
            return AddNormalizedUniqueValue(DefeatedBossIds, bossId);
        }

        public bool HasUnlockedBossSkill(string skillId)
        {
            return ContainsNormalizedValue(UnlockedBossSkillIds, skillId);
        }

        public bool AddUnlockedBossSkill(string skillId)
        {
            return AddNormalizedUniqueValue(UnlockedBossSkillIds, skillId);
        }

        private static bool ContainsNormalizedValue(List<string> values, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string normalizedValue = value.Trim();
            for (int i = 0; i < values.Count; i++)
            {
                string entryValue = values[i];
                if (string.IsNullOrWhiteSpace(entryValue))
                {
                    continue;
                }

                if (string.Equals(entryValue.Trim(), normalizedValue, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool AddNormalizedUniqueValue(List<string> values, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string normalizedValue = value.Trim();
            if (ContainsNormalizedValue(values, normalizedValue))
            {
                return false;
            }

            values.Add(normalizedValue);
            return true;
        }
    }

    [Serializable]
    public class CurrencyWalletData
    {
        [SerializeField] private int m_currencyA;
        [SerializeField] private int m_currencyB;

        public int CurrencyA
        {
            get { return Mathf.Max(0, m_currencyA); }
            set { m_currencyA = Mathf.Max(0, value); }
        }

        public int CurrencyB
        {
            get { return Mathf.Max(0, m_currencyB); }
            set { m_currencyB = Mathf.Max(0, value); }
        }
    }

    [Serializable]
    public class WeaponUpgradeSaveData
    {
        [SerializeField] private List<WeaponUpgradeEntryData> m_upgrades = new List<WeaponUpgradeEntryData>();

        public List<WeaponUpgradeEntryData> Upgrades
        {
            get
            {
                if (m_upgrades == null)
                {
                    m_upgrades = new List<WeaponUpgradeEntryData>();
                }

                return m_upgrades;
            }
            set
            {
                m_upgrades = value ?? new List<WeaponUpgradeEntryData>();
            }
        }
    }

    [Serializable]
    public class WeaponUpgradeEntryData
    {
        [SerializeField] private string m_upgradeId;
        [SerializeField] private int m_currentLevel;
        [SerializeField] private int m_appliedColorSlotIndex;

        public string UpgradeId
        {
            get { return string.IsNullOrWhiteSpace(m_upgradeId) ? string.Empty : m_upgradeId.Trim(); }
            set { m_upgradeId = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim(); }
        }

        public int CurrentLevel
        {
            get { return Mathf.Max(0, m_currentLevel); }
            set { m_currentLevel = Mathf.Max(0, value); }
        }

        public int AppliedColorSlotIndex
        {
            get { return Mathf.Max(0, m_appliedColorSlotIndex); }
            set { m_appliedColorSlotIndex = Mathf.Max(0, value); }
        }
    }

    [Serializable]
    public class StageProgressSaveData
    {
        [SerializeField] private string m_currentStageId;
        [SerializeField] private List<string> m_unlockedStageIds = new List<string>();

        public string CurrentStageId
        {
            get { return string.IsNullOrWhiteSpace(m_currentStageId) ? string.Empty : m_currentStageId.Trim(); }
            set { m_currentStageId = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim(); }
        }

        public List<string> UnlockedStageIds
        {
            get
            {
                if (m_unlockedStageIds == null)
                {
                    m_unlockedStageIds = new List<string>();
                }

                return m_unlockedStageIds;
            }
            set
            {
                m_unlockedStageIds = value ?? new List<string>();
            }
        }

        public bool IsStageUnlocked(string stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId))
            {
                return false;
            }

            string normalizedStageId = stageId.Trim();
            List<string> unlockedStageIds = UnlockedStageIds;
            for (int i = 0; i < unlockedStageIds.Count; i++)
            {
                string unlockedStageId = unlockedStageIds[i];
                if (string.IsNullOrWhiteSpace(unlockedStageId))
                {
                    continue;
                }

                if (string.Equals(unlockedStageId.Trim(), normalizedStageId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public void UnlockStage(string stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId) || IsStageUnlocked(stageId))
            {
                return;
            }

            UnlockedStageIds.Add(stageId.Trim());
        }
    }

    [Serializable]
    public class ShopInventorySaveData
    {
        [SerializeField] private List<ShopInventoryEntryData> m_entries = new List<ShopInventoryEntryData>();
        [SerializeField] private List<ShopEquippedSlotData> m_equippedSlots = new List<ShopEquippedSlotData>();

        public List<ShopInventoryEntryData> Entries
        {
            get
            {
                if (m_entries == null)
                {
                    m_entries = new List<ShopInventoryEntryData>();
                }

                return m_entries;
            }
            set
            {
                m_entries = value ?? new List<ShopInventoryEntryData>();
            }
        }

        public List<ShopEquippedSlotData> EquippedSlots
        {
            get
            {
                if (m_equippedSlots == null)
                {
                    m_equippedSlots = new List<ShopEquippedSlotData>();
                }

                return m_equippedSlots;
            }
            set
            {
                m_equippedSlots = value ?? new List<ShopEquippedSlotData>();
            }
        }
    }

    [Serializable]
    public class ShopInventoryEntryData
    {
        [SerializeField] private string m_itemId;
        [SerializeField] private int m_count;

        public string ItemId
        {
            get { return string.IsNullOrWhiteSpace(m_itemId) ? string.Empty : m_itemId.Trim(); }
            set { m_itemId = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim(); }
        }

        public int Count
        {
            get { return Mathf.Max(0, m_count); }
            set { m_count = Mathf.Max(0, value); }
        }
    }

    [Serializable]
    public class ShopEquippedSlotData
    {
        [SerializeField] private string m_itemId;
        [SerializeField] private int m_count;

        public string ItemId
        {
            get { return string.IsNullOrWhiteSpace(m_itemId) ? string.Empty : m_itemId.Trim(); }
            set { m_itemId = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim(); }
        }

        public int Count
        {
            get { return Mathf.Max(0, m_count); }
            set { m_count = Mathf.Max(0, value); }
        }

        public bool IsEmpty
        {
            get { return string.IsNullOrEmpty(ItemId) || Count <= 0; }
        }

        public void Clear()
        {
            ItemId = string.Empty;
            Count = 0;
        }
    }
}
