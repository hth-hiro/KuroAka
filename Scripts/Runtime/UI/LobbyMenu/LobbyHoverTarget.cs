using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KuroAka
{
    public class LobbyHoverTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Sprite m_iconSprite;
        [SerializeField] private string m_titleText;
        [SerializeField] private string m_descriptionText;
        [SerializeField] private Vector2 m_offset = new Vector2(140.0f, 0.0f);

        private LobbyHoverLabelView m_hoverLabelView;
        private RectTransform m_rectTransform;
        private Button m_button;
        private bool m_isPointerOverTarget;
        private bool m_isPointerOverHoverLabel;

        private void Awake()
        {
            m_rectTransform = transform as RectTransform;
            m_button = GetComponent<Button>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _ = eventData;

            if (!CanShowHover())
            {
                m_isPointerOverTarget = false;
                m_isPointerOverHoverLabel = false;

                if (m_hoverLabelView != null)
                {
                    m_hoverLabelView.HideIfOwner(this);
                }

                return;
            }

            ShowHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            m_isPointerOverTarget = false;

            if (m_hoverLabelView == null)
            {
                return;
            }

            if (m_hoverLabelView.IsPointerWithinLabel(eventData))
            {
                m_isPointerOverHoverLabel = true;
                if (m_button != null)
                {
                    m_button.OnPointerEnter(eventData);
                }
                return;
            }

            if (!m_isPointerOverHoverLabel)
            {
                if (m_button != null)
                {
                    m_button.OnPointerExit(eventData);
                }

                m_hoverLabelView.HideIfOwner(this);
            }
        }

        public void SetupHoverLabelView(LobbyHoverLabelView hoverLabelView)
        {
            m_hoverLabelView = hoverLabelView;
        }

        public void RestoreHover()
        {
            if (!CanShowHover())
            {
                return;
            }

            ShowHover();
        }

        public void HandleHoverLabelEnter(PointerEventData eventData)
        {
            if (!CanShowHover())
            {
                m_isPointerOverHoverLabel = false;
                m_hoverLabelView.HideIfOwner(this);
                return;
            }

            m_isPointerOverHoverLabel = true;

            if (m_button != null)
            {
                m_button.OnPointerEnter(eventData);
            }
        }

        public void HandleHoverLabelExit(PointerEventData eventData)
        {
            m_isPointerOverHoverLabel = false;

            if (IsPointerWithinTarget(eventData))
            {
                m_isPointerOverTarget = true;
                return;
            }

            if (!m_isPointerOverTarget)
            {
                if (m_button != null)
                {
                    m_button.OnPointerExit(eventData);
                }

                m_hoverLabelView.HideIfOwner(this);
            }
        }

        public void HandleHoverLabelClick(PointerEventData eventData)
        {
            if (!CanShowHover())
            {
                return;
            }

            if (m_button != null)
            {
                m_button.OnPointerClick(eventData);
                return;
            }

            Button fallbackButton = GetComponent<Button>();
            if (fallbackButton != null)
            {
                fallbackButton.onClick.Invoke();
            }
        }

        private void ShowHover()
        {
            if (m_rectTransform == null)
            {
                m_rectTransform = transform as RectTransform;
            }

            m_isPointerOverTarget = true;

            if (m_hoverLabelView == null || string.IsNullOrWhiteSpace(m_titleText))
            {
                return;
            }

            m_hoverLabelView.Show(this, m_rectTransform, m_offset, m_iconSprite, m_titleText, m_descriptionText);
        }

        private bool CanShowHover()
        {
            GameStateManager gameStateManager = App.GameStateManager;
            if (gameStateManager == null)
            {
                return false;
            }

            if (gameStateManager.IsInputLocked)
            {
                return false;
            }

            return gameStateManager.IsState(GameState.Lobby);
        }

        private bool IsPointerWithinTarget(PointerEventData eventData)
        {
            GameObject currentObject = eventData.pointerCurrentRaycast.gameObject;
            if (currentObject == null)
            {
                return false;
            }

            Transform currentTransform = currentObject.transform;
            return currentTransform == transform || currentTransform.IsChildOf(transform);
        }
    }
}



