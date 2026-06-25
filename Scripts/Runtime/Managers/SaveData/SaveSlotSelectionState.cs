using UnityEngine;

namespace KuroAka
{
    public static class SaveSlotSelectionState
    {
        private const string k_activeSlotIndexPlayerPrefsKey = "KuroAka.ActiveSaveSlotIndex";

        public static int ActiveSlotIndex
        {
            get
            {
                int storedSlotIndex = PlayerPrefs.GetInt(k_activeSlotIndexPlayerPrefsKey, 0);
                return IsValidSlotIndex(storedSlotIndex) ? storedSlotIndex : 0;
            }
        }

        public static bool HasActiveSlot
        {
            get { return IsValidSlotIndex(ActiveSlotIndex); }
        }

        public static void SetActiveSlotIndex(int slotIndex)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                throw new System.ArgumentOutOfRangeException(nameof(slotIndex), slotIndex, "Active slot index must be between 1 and 3.");
            }

            PlayerPrefs.SetInt(k_activeSlotIndexPlayerPrefsKey, slotIndex);
            PlayerPrefs.Save();
        }

        public static void ClearActiveSlot()
        {
            PlayerPrefs.DeleteKey(k_activeSlotIndexPlayerPrefsKey);
            PlayerPrefs.Save();
        }

        private static bool IsValidSlotIndex(int slotIndex)
        {
            return slotIndex >= 1 && slotIndex <= SaveSlotSaveService.SlotCount;
        }
    }
}
