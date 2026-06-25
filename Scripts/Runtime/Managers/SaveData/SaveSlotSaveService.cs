using System;
using System.Collections.Generic;

namespace KuroAka
{
    public class SaveSlotSaveService
    {
        public const int SlotCount = 3;

        private const int k_firstSlotIndex = 1;
        private readonly JsonSaveFileService<SaveData>[] m_slotSaveFileServices = new JsonSaveFileService<SaveData>[SlotCount];

        public SaveSlotSaveService()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                int slotIndex = i + k_firstSlotIndex;
                m_slotSaveFileServices[i] = new JsonSaveFileService<SaveData>(
                    CreateFileName(slotIndex),
                    string.Format("SaveSlotSaveService[{0}]", slotIndex),
                    CreateDefaultData,
                    Sanitize);
            }
        }

        public SaveData Load(int slotIndex)
        {
            return GetSlotSaveFileService(slotIndex).Load();
        }

        public void Save(int slotIndex, SaveData saveData)
        {
            GetSlotSaveFileService(slotIndex).Save(saveData);
        }

        public bool Exists(int slotIndex)
        {
            return GetSlotSaveFileService(slotIndex).Exists();
        }

        public void Delete(int slotIndex)
        {
            GetSlotSaveFileService(slotIndex).Delete();
        }

        private JsonSaveFileService<SaveData> GetSlotSaveFileService(int slotIndex)
        {
            ValidateSlotIndex(slotIndex);
            return m_slotSaveFileServices[slotIndex - k_firstSlotIndex];
        }

        private void ValidateSlotIndex(int slotIndex)
        {
            if (slotIndex < k_firstSlotIndex || slotIndex > SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex), slotIndex, "Slot index must be between 1 and 3.");
            }
        }

        private static string CreateFileName(int slotIndex)
        {
            return string.Format("save-data-slot-{0:00}.json", slotIndex);
        }

        private static SaveData CreateDefaultData()
        {
            return new SaveData();
        }

        private static void Sanitize(SaveData saveData)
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

        private static void NormalizeStringList(List<string> values)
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
