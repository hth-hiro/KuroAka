using UnityEngine;
using UnityEngine.EventSystems;

namespace KuroAka
{
    public class ShopSellButtonInteraction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private ShopPanel m_shopPanel;
        private int m_itemIndex;

        public void Initialize(ShopPanel shopPanel, int itemIndex)
        {
            m_shopPanel = shopPanel;
            m_itemIndex = itemIndex;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            m_shopPanel.HandleSellButtonPointerEnter(m_itemIndex);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            m_shopPanel.HandleSellButtonPointerExit(m_itemIndex);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            m_shopPanel.HandleSellButtonPointerClick(m_itemIndex);
        }
    }
}