using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace KuroAka
{
    public class EquipLimitBar : MonoBehaviour
    {
        [System.Serializable]
        public class EquipColorValue
        {
            public Color color;
            public int value;
        }

        [FormerlySerializedAs("maxLimit")]
        [SerializeField] private int m_maxEquippedCount = 3;
        [FormerlySerializedAs("segmentParent")]
        [SerializeField] private Transform m_slotRoot;
        [SerializeField] private Image[] m_slotImages;
        [FormerlySerializedAs("emptyColor")]
        [SerializeField] private Color m_emptyColor = new Color(0.2f, 0.2f, 0.2f, 1.0f);

        private void Awake()
        {
            CacheSlotImages();
            RefreshView(0, null);
        }

        private void OnValidate()
        {
            CacheSlotImages();
            RefreshView(0, null);
        }

        public void SetEquippedColors(List<Color> equippedColors)
        {
            int equippedCount = equippedColors != null ? equippedColors.Count : 0;
            RefreshView(equippedCount, equippedColors);
        }

        public void SetValues(List<EquipColorValue> items)
        {
            CacheSlotImages();
            if (items == null || items.Count == 0)
            {
                RefreshView(0, null);
                return;
            }

            int slotCount = GetSlotCount();
            Color[] equippedColors = new Color[slotCount];
            int equippedColorCount = 0;
            for (int i = 0; i < items.Count && equippedColorCount < slotCount; i++)
            {
                EquipColorValue item = items[i];
                if (item == null || item.value <= 0)
                {
                    continue;
                }

                int colorCount = Mathf.Min(item.value, slotCount - equippedColorCount);
                for (int j = 0; j < colorCount; j++)
                {
                    equippedColors[equippedColorCount] = item.color;
                    equippedColorCount++;
                }
            }

            RefreshView(equippedColorCount, equippedColors);
        }

        private void CacheSlotImages()
        {
            if (m_slotRoot == null)
            {
                return;
            }

            int childCount = m_slotRoot.childCount;
            if (childCount <= 0)
            {
                m_slotImages = null;
                return;
            }

            if (m_slotImages != null && m_slotImages.Length == childCount)
            {
                bool hasAllSlotsAssigned = true;
                for (int i = 0; i < m_slotImages.Length; i++)
                {
                    if (m_slotImages[i] != null)
                    {
                        continue;
                    }

                    hasAllSlotsAssigned = false;
                    break;
                }

                if (hasAllSlotsAssigned)
                {
                    return;
                }
            }

            m_slotImages = new Image[childCount];
            for (int i = 0; i < childCount; i++)
            {
                Transform child = m_slotRoot.GetChild(i);
                m_slotImages[i] = child.GetComponent<Image>();
            }
        }

        private int GetSlotCount()
        {
            int configuredSlotCount = Mathf.Max(0, m_maxEquippedCount);
            if (m_slotImages == null || m_slotImages.Length == 0)
            {
                return configuredSlotCount;
            }

            return Mathf.Min(configuredSlotCount, m_slotImages.Length);
        }

        private void RefreshView(int equippedCount, IList<Color> equippedColors)
        {
            CacheSlotImages();
            if (m_slotImages == null)
            {
                return;
            }

            int slotCount = GetSlotCount();
            int clampedEquippedCount = Mathf.Clamp(equippedCount, 0, slotCount);
            for (int i = 0; i < m_slotImages.Length; i++)
            {
                Image slotImage = m_slotImages[i];
                if (slotImage == null)
                {
                    continue;
                }

                bool isEquippedSlot = i < clampedEquippedCount;
                if (isEquippedSlot && equippedColors != null && i < equippedColors.Count)
                {
                    slotImage.color = equippedColors[i];
                    continue;
                }

                slotImage.color = m_emptyColor;
            }
        }

    }
}
