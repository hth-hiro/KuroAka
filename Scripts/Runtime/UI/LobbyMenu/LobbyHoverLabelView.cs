using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KuroAka
{
    public class LobbyHoverLabelView : MonoBehaviour
    {
        [SerializeField] private RectTransform m_root;
        [SerializeField] private Image m_iconImage;
        [SerializeField] private TextMeshProUGUI m_titleText;
        [SerializeField] private TextMeshProUGUI m_descriptionText;
        [SerializeField] private RectTransform m_canvasRectTransform;
        [SerializeField] private Canvas m_canvas;

        private LobbyHoverTarget m_currentHoverTarget;
        private Graphic m_hitGraphic;
        private LobbyHoverLabelRelay m_relay;

        private void Awake()
        {
            CacheReferences();
            EnsureInteractionSetup();
            Hide();
        }

        public void Show(LobbyHoverTarget hoverTarget, RectTransform anchor, Vector2 offset, Sprite iconSprite, string titleText, string descriptionText)
        {
            CacheReferences();
            EnsureInteractionSetup();

            m_currentHoverTarget = hoverTarget;

            Camera eventCamera = null;
            if (m_canvas != null && m_canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                eventCamera = m_canvas.worldCamera;
            }

            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, anchor.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_canvasRectTransform, screenPoint, eventCamera, out Vector2 localPoint);

            m_root.anchoredPosition = localPoint + offset;

            if (m_iconImage != null)
            {
                bool hasIcon = iconSprite != null;
                m_iconImage.sprite = iconSprite;
                m_iconImage.gameObject.SetActive(hasIcon);
            }

            m_titleText.text = titleText;

            bool hasDescription = !string.IsNullOrWhiteSpace(descriptionText);
            if (m_descriptionText != null)
            {
                m_descriptionText.text = hasDescription ? descriptionText : string.Empty;
                m_descriptionText.gameObject.SetActive(hasDescription);
            }

            m_root.gameObject.SetActive(true);
            m_root.SetAsLastSibling();
        }

        public void Hide()
        {
            CacheReferences();
            m_currentHoverTarget = null;
            m_root.gameObject.SetActive(false);
        }

        public void HideIfOwner(LobbyHoverTarget hoverTarget)
        {
            if (m_currentHoverTarget != hoverTarget)
            {
                return;
            }

            Hide();
        }

        public bool IsPointerWithinLabel(PointerEventData eventData)
        {
            GameObject currentObject = eventData.pointerCurrentRaycast.gameObject;
            if (currentObject == null)
            {
                return false;
            }

            Transform currentTransform = currentObject.transform;
            return currentTransform == m_root || currentTransform.IsChildOf(m_root);
        }

        public void HandleRelayPointerEnter(PointerEventData eventData)
        {
            if (m_currentHoverTarget == null)
            {
                return;
            }

            m_currentHoverTarget.HandleHoverLabelEnter(eventData);
        }

        public void HandleRelayPointerExit(PointerEventData eventData)
        {
            if (m_currentHoverTarget == null)
            {
                return;
            }

            m_currentHoverTarget.HandleHoverLabelExit(eventData);
        }

        public void HandleRelayPointerClick(PointerEventData eventData)
        {
            if (m_currentHoverTarget == null)
            {
                return;
            }

            m_currentHoverTarget.HandleHoverLabelClick(eventData);
        }

        private void CacheReferences()
        {
            if (m_root == null)
            {
                m_root = transform as RectTransform;
            }

            if (m_canvas == null)
            {
                m_canvas = GetComponentInParent<Canvas>(true);
            }

            if (m_canvasRectTransform == null && m_canvas != null)
            {
                m_canvasRectTransform = m_canvas.transform as RectTransform;
            }

            if (m_iconImage == null)
            {
                Transform iconTransform = transform.Find("Icon");
                if (iconTransform != null)
                {
                    m_iconImage = iconTransform.GetComponent<Image>();
                }
            }

            if (m_titleText == null || m_descriptionText == null)
            {
                TextMeshProUGUI[] textComponents = GetComponentsInChildren<TextMeshProUGUI>(true);
                int textCount = textComponents.Length;
                for (int i = 0; i < textCount; i++)
                {
                    TextMeshProUGUI textComponent = textComponents[i];
                    if (m_titleText == null)
                    {
                        m_titleText = textComponent;
                        continue;
                    }

                    if (m_descriptionText == null && textComponent != m_titleText)
                    {
                        m_descriptionText = textComponent;
                        break;
                    }
                }
            }
        }

        private void EnsureInteractionSetup()
        {
            if (m_hitGraphic == null)
            {
                Image[] images = GetComponentsInChildren<Image>(true);
                int imageCount = images.Length;
                for (int i = 0; i < imageCount; i++)
                {
                    Image image = images[i];
                    if (image.transform == transform)
                    {
                        continue;
                    }

                    if (m_iconImage != null && image == m_iconImage)
                    {
                        continue;
                    }

                    m_hitGraphic = image;
                    break;
                }
            }

            Graphic[] graphics = GetComponentsInChildren<Graphic>(true);
            int graphicCount = graphics.Length;
            for (int i = 0; i < graphicCount; i++)
            {
                Graphic graphic = graphics[i];
                graphic.raycastTarget = graphic == m_hitGraphic;
            }

            if (m_hitGraphic == null)
            {
                return;
            }

            if (m_relay == null)
            {
                m_relay = m_hitGraphic.GetComponent<LobbyHoverLabelRelay>();
                if (m_relay == null)
                {
                    m_relay = m_hitGraphic.gameObject.AddComponent<LobbyHoverLabelRelay>();
                }
            }

            m_relay.Setup(this);
        }
    }
}
