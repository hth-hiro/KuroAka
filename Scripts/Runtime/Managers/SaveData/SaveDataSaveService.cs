using System;
using System.Collections.Generic;

namespace KuroAka
{
    public class SaveDataSaveService
    {
        private readonly JsonSaveFileService<SaveData> m_saveFileService;

        public SaveDataSaveService()
        {
            m_saveFileService = new JsonSaveFileService<SaveData>(
                "save-data.json",
                "SaveDataSaveService",
                CreateDefaultData,
                Sanitize);
        }

        public SaveData Load()
        {
            return m_saveFileService.Load();
        }

        public void Save(SaveData saveData)
        {
            m_saveFileService.Save(saveData);
        }

        public bool Exists()
        {
            return m_saveFileService.Exists();
        }

        public void Delete()
        {
            m_saveFileService.Delete();
        }

        private SaveData CreateDefaultData()
        {
            return new SaveData();
        }

        private void Sanitize(SaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            saveData.Version = saveData.Version;
            saveData.ProfileName = saveData.ProfileName;
            saveData.CreatedAtTicksUtc = saveData.CreatedAtTicksUtc;
            saveData.TotalPlayTimeSeconds = saveData.TotalPlayTimeSeconds;
            saveData.PlayRecord = saveData.PlayRecord;
            saveData.Wallet = saveData.Wallet;
            saveData.WeaponUpgrade = saveData.WeaponUpgrade;
            saveData.StageProgress = saveData.StageProgress;
            saveData.ShopInventory = saveData.ShopInventory;
            saveData.PlayRecord.TotalPlayTimeSeconds = saveData.PlayRecord.TotalPlayTimeSeconds;
            saveData.Wallet.CurrencyA = saveData.Wallet.CurrencyA;
            saveData.Wallet.CurrencyB = saveData.Wallet.CurrencyB;
            saveData.WeaponUpgrade.Upgrades = saveData.WeaponUpgrade.Upgrades ?? new List<WeaponUpgradeEntryData>();
            saveData.StageProgress.UnlockedStageIds = saveData.StageProgress.UnlockedStageIds ?? new List<string>();
            saveData.ShopInventory.Entries = saveData.ShopInventory.Entries ?? new List<ShopInventoryEntryData>();
            saveData.ShopInventory.EquippedSlots = saveData.ShopInventory.EquippedSlots ?? new List<ShopEquippedSlotData>();
            NormalizeStringList(saveData.PlayRecord.DefeatedBossIds);
            NormalizeStringList(saveData.PlayRecord.UnlockedBossSkillIds);
        }

        private void NormalizeStringList(List<string> values)
        {
            if (values == null)
            {
                return;
            }

            HashSet<string> normalizedValues = new HashSet<string>(StringComparer.Ordinal);
            for (int i = values.Count - 1; i >= 0; i--)
            {
                string value = values[i];
                if (string.IsNullOrWhiteSpace(value))
                {
                    values.RemoveAt(i);
                    continue;
                }

                string normalizedValue = value.Trim();
                if (!normalizedValues.Add(normalizedValue))
                {
                    values.RemoveAt(i);
                    continue;
                }

                values[i] = normalizedValue;
            }
        }
    }
}
