using UnityEngine;

namespace KuroAka
{
    public enum ShopItemEffectType
    {
        None = 0,
        Heal = 1,
        MoveSpeedMultiplier = 2,
        AttackSpeedMultiplier = 3,
    }

    [CreateAssetMenu(fileName = "NewShopItem", menuName = "KuroAka/Shop Item")]
    public class ShopItem : ScriptableObject
    {
        [SerializeField] private string m_itemId;
        [SerializeField] private string m_itemName;

        [SerializeField]
        [TextArea]
        private string m_description;

        [SerializeField] private int m_price;
        [SerializeField] private int m_sellPrice;
        [SerializeField] private Color m_itemColor = Color.white;
        [SerializeField] private Sprite m_icon;
        [SerializeField] private ShopItemEffectType m_effectType;
        [SerializeField] private float m_effectValue;
        [SerializeField] private float m_effectDuration;

        public string ItemId
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(m_itemId))
                {
                    return m_itemId.Trim();
                }

                return string.IsNullOrWhiteSpace(m_itemName) ? string.Empty : m_itemName.Trim();
            }
        }

        public string ItemName
        {
            get { return m_itemName; }
        }

        public string Description
        {
            get { return m_description; }
        }

        public int Price
        {
            get { return Mathf.Max(0, m_price); }
        }

        public int SellPrice
        {
            get { return Mathf.Max(0, m_sellPrice); }
        }

        public Color ItemColor
        {
            get { return m_itemColor; }
        }

        public Sprite Icon
        {
            get { return m_icon; }
        }

        public ShopItemEffectType EffectType
        {
            get { return m_effectType; }
        }

        public float EffectValue
        {
            get { return m_effectValue; }
        }

        public float EffectDuration
        {
            get { return Mathf.Max(0f, m_effectDuration); }
        }
    }
}
