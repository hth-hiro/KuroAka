using UnityEngine;
using UnityEngine.EventSystems;

namespace KuroAka
{
    public class LobbyHoverLabelRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private LobbyHoverLabelView m_hoverLabelView;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (m_hoverLabelView == null)
            {
                return;
            }

            m_hoverLabelView.HandleRelayPointerEnter(eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (m_hoverLabelView == null)
            {
                return;
            }

            m_hoverLabelView.HandleRelayPointerExit(eventData);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (m_hoverLabelView == null)
            {
                return;
            }

            m_hoverLabelView.HandleRelayPointerClick(eventData);
        }

        public void Setup(LobbyHoverLabelView hoverLabelView)
        {
            m_hoverLabelView = hoverLabelView;
        }
    }
}
