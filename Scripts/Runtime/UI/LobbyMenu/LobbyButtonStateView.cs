using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KuroAka
{
    public class LobbyButtonStateView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private enum VisualState
        {
            Idle,
            Hover,
            Pressed,
            Disabled
        }

        [SerializeField] private Button m_button;
        [SerializeField] private RectTransform m_contentRoot;
        [SerializeField] private Graphic m_labelBackgroundGraphic;
        [SerializeField] private TextMeshProUGUI m_labelText;
        [SerializeField] private Graphic m_hoverAccentGraphic;
        [SerializeField] private float m_hoverScale = 1.04f;
        [SerializeField] private float m_pressedScale = 0.97f;
        [SerializeField] private float m_transitionSpeed = 18.0f;
        [SerializeField] private Color m_idleLabelBackgroundColor = new Color(0.06f, 0.09f, 0.14f, 0.88f);
        [SerializeField] private Color m_hoverLabelBackgroundColor = new Color(0.11f, 0.16f, 0.24f, 0.96f);
        [SerializeField] private Color m_pressedLabelBackgroundColor = new Color(0.04f, 0.07f, 0.11f, 0.98f);
        [SerializeField] private Color m_disabledLabelBackgroundColor = new Color(0.06f, 0.09f, 0.14f, 0.42f);
        [SerializeField] private Color m_idleLabelTextColor = new Color(0.92f, 0.95f, 1.0f, 1.0f);
        [SerializeField] private Color m_hoverLabelTextColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        [SerializeField] private Color m_pressedLabelTextColor = new Color(0.9f, 0.94f, 1.0f, 1.0f);
        [SerializeField] private Color m_disabledLabelTextColor = new Color(0.92f, 0.95f, 1.0f, 0.45f);
        [SerializeField] private Color m_idleAccentColor = new Color(0.35f, 0.63f, 1.0f, 0.0f);
        [SerializeField] private Color m_hoverAccentColor = new Color(0.35f, 0.63f, 1.0f, 0.85f);
        [SerializeField] private Color m_pressedAccentColor = new Color(0.35f, 0.63f, 1.0f, 0.45f);
        [SerializeField] private Color m_disabledAccentColor = new Color(0.35f, 0.63f, 1.0f, 0.0f);

        private bool m_isPointerOver;
        private bool m_isPointerDown;
        private Vector3 m_baseScale = Vector3.one;
        private Vector3 m_targetScale = Vector3.one;

        private void Awake()
        {
            CacheReferences();
            CacheBaseScale();
            ApplyVisualState(true);
        }

        private void OnEnable()
        {
            CacheReferences();
            CacheBaseScale();
            m_isPointerOver = false;
            m_isPointerDown = false;
            ApplyVisualState(true);
        }

        private void Update()
        {
            ApplyVisualState(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _ = eventData;
            m_isPointerOver = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _ = eventData;
            m_isPointerOver = false;
            m_isPointerDown = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            m_isPointerDown = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            m_isPointerDown = false;
        }

        private void CacheReferences()
        {
            if (m_button == null)
            {
                m_button = GetComponent<Button>();
            }

            if (m_contentRoot == null)
            {
                m_contentRoot = transform as RectTransform;
            }
        }

        private void CacheBaseScale()
        {
            if (m_contentRoot == null)
            {
                return;
            }

            if (m_baseScale == Vector3.zero)
            {
                m_baseScale = m_contentRoot.localScale;
            }

            if (m_targetScale == Vector3.zero)
            {
                m_targetScale = m_baseScale;
            }
        }

        private void ApplyVisualState(bool isImmediate)
        {
            VisualState visualState = ResolveVisualState();
            ApplyScale(visualState, isImmediate);
            ApplyGraphicColor(m_labelBackgroundGraphic, ResolveLabelBackgroundColor(visualState), isImmediate);
            ApplyTextColor(ResolveLabelTextColor(visualState), isImmediate);
            ApplyGraphicColor(m_hoverAccentGraphic, ResolveAccentColor(visualState), isImmediate);
        }

        private VisualState ResolveVisualState()
        {
            if (m_button != null && !m_button.IsInteractable())
            {
                return VisualState.Disabled;
            }

            if (m_isPointerDown)
            {
                return VisualState.Pressed;
            }

            if (m_isPointerOver)
            {
                return VisualState.Hover;
            }

            return VisualState.Idle;
        }

        private void ApplyScale(VisualState visualState, bool isImmediate)
        {
            if (m_contentRoot == null)
            {
                return;
            }

            float targetScaleMultiplier = 1.0f;
            if (visualState == VisualState.Hover)
            {
                targetScaleMultiplier = m_hoverScale;
            }
            else if (visualState == VisualState.Pressed)
            {
                targetScaleMultiplier = m_pressedScale;
            }
            else if (visualState == VisualState.Disabled)
            {
                targetScaleMultiplier = 1.0f;
            }

            Vector3 nextTargetScale = m_baseScale * targetScaleMultiplier;
            if (isImmediate)
            {
                m_targetScale = nextTargetScale;
                m_contentRoot.localScale = nextTargetScale;
                return;
            }

            float lerpFactor = 1.0f - Mathf.Exp(-m_transitionSpeed * Time.unscaledDeltaTime);
            m_targetScale = Vector3.Lerp(m_targetScale, nextTargetScale, lerpFactor);
            m_contentRoot.localScale = m_targetScale;
        }

        private void ApplyGraphicColor(Graphic targetGraphic, Color targetColor, bool isImmediate)
        {
            if (targetGraphic == null)
            {
                return;
            }

            if (isImmediate)
            {
                targetGraphic.color = targetColor;
                return;
            }

            float lerpFactor = 1.0f - Mathf.Exp(-m_transitionSpeed * Time.unscaledDeltaTime);
            targetGraphic.color = Color.Lerp(targetGraphic.color, targetColor, lerpFactor);
        }

        private void ApplyTextColor(Color targetColor, bool isImmediate)
        {
            if (m_labelText == null)
            {
                return;
            }

            if (isImmediate)
            {
                m_labelText.color = targetColor;
                return;
            }

            float lerpFactor = 1.0f - Mathf.Exp(-m_transitionSpeed * Time.unscaledDeltaTime);
            m_labelText.color = Color.Lerp(m_labelText.color, targetColor, lerpFactor);
        }

        private Color ResolveLabelBackgroundColor(VisualState visualState)
        {
            if (visualState == VisualState.Hover)
            {
                return m_hoverLabelBackgroundColor;
            }

            if (visualState == VisualState.Pressed)
            {
                return m_pressedLabelBackgroundColor;
            }

            if (visualState == VisualState.Disabled)
            {
                return m_disabledLabelBackgroundColor;
            }

            return m_idleLabelBackgroundColor;
        }

        private Color ResolveLabelTextColor(VisualState visualState)
        {
            if (visualState == VisualState.Hover)
            {
                return m_hoverLabelTextColor;
            }

            if (visualState == VisualState.Pressed)
            {
                return m_pressedLabelTextColor;
            }

            if (visualState == VisualState.Disabled)
            {
                return m_disabledLabelTextColor;
            }

            return m_idleLabelTextColor;
        }

        private Color ResolveAccentColor(VisualState visualState)
        {
            if (visualState == VisualState.Hover)
            {
                return m_hoverAccentColor;
            }

            if (visualState == VisualState.Pressed)
            {
                return m_pressedAccentColor;
            }

            if (visualState == VisualState.Disabled)
            {
                return m_disabledAccentColor;
            }

            return m_idleAccentColor;
        }
    }
}
