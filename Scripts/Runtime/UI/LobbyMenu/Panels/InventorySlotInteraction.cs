using UnityEngine;
using UnityEngine.EventSystems;

namespace KuroAka
{
    public class InventorySlotInteraction : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        private Inventory m_inventory;
        private int m_slotIndex;
        private bool m_isPointerDown;
        private bool m_isDragging;
        private bool m_didDragThisPress;
        private float m_pointerDownTime;
        private float m_lastLeftClickTime = -1.0f;

        public void Initialize(Inventory inventory, int slotIndex)
        {
            m_inventory = inventory;
            m_slotIndex = slotIndex;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            m_isPointerDown = true;
            m_isDragging = false;
            m_didDragThisPress = false;
            m_pointerDownTime = Time.unscaledTime;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            m_inventory.HandleInventoryPointerEnter(m_slotIndex);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            m_inventory.HandleInventoryPointerExit(m_slotIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!m_isPointerDown)
            {
                return;
            }

            if (!m_isDragging)
            {
                if (Time.unscaledTime - m_pointerDownTime < m_inventory.LongPressSeconds)
                {
                    return;
                }

                m_isDragging = true;
                m_didDragThisPress = true;
                m_lastLeftClickTime = -1.0f;
                m_inventory.BeginInventoryDrag(m_slotIndex);
            }

            m_inventory.UpdateDrag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!m_didDragThisPress)
            {
                return;
            }

            m_inventory.NotifyDragPointerReleased();
            m_isPointerDown = false;
            m_isDragging = false;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            bool didDragThisPress = m_didDragThisPress;
            m_isPointerDown = false;
            m_isDragging = false;
            m_didDragThisPress = false;

            if (eventData.button == PointerEventData.InputButton.Right)
            {
                m_inventory.HandleInventoryPointerRightClick(m_slotIndex);
                return;
            }

            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (didDragThisPress)
            {
                m_inventory.NotifyDragPointerReleased();
                return;
            }

            float currentTime = Time.unscaledTime;
            bool isDoubleClick = m_lastLeftClickTime >= 0.0f && currentTime - m_lastLeftClickTime <= m_inventory.DoubleClickSeconds;
            if (isDoubleClick)
            {
                m_lastLeftClickTime = -1.0f;
                m_inventory.HandleInventoryPointerDoubleClick(m_slotIndex);
                return;
            }

            m_lastLeftClickTime = currentTime;
            m_inventory.HandleInventoryPointerClick(m_slotIndex);
        }

        public void OnDrop(PointerEventData eventData)
        {
            m_inventory.HandleDropOnInventorySlot(m_slotIndex);
        }
    }
}
