using UnityEngine;
using UnityEngine.UI;
namespace KuroAka
{
    public class CrosshairUI : MonoBehaviour
    {
        private const float k_defaultThickness = 2.0f;
        private const float k_defaultLength = 8.0f;
        private const float k_defaultOpacity = 1.0f;
        private const float k_defaultGap = 4.0f;
        private const float k_defaultCenterDotSize = 3.0f;
        private const float k_defaultCenterDotOpacity = 1.0f;
        private const float k_defaultHitMarkerSize = 48.0f;
        private const float k_maxThickness = 20.0f;
        private const float k_maxLength = 40.0f;
        private const float k_maxGap = 100.0f;
        private const float k_maxCenterDotSize = 20.0f;
        private const string k_squareVariantName = "SquareDotImage";
        private const string k_heartVariantName = "HeartDotImage";
        private const string k_ringVariantName = "RingDotImage";
        private const string k_circleVariantName = "CircleDotImage";
        private const string k_hitMarkerOverlayName = "HitMarkerOverlay";
        [SerializeField] private Image m_topLine;
        [SerializeField] private Image m_bottomLine;
        [SerializeField] private Image m_leftLine;
        [SerializeField] private Image m_rightLine;
        [SerializeField] private Image m_centerDot;
        [SerializeField] private Material m_heartCenterDotMaterial;
        [SerializeField] private Material m_donutCenterDotMaterial;
        [SerializeField] private Material m_circleCrosshairMaterial;
        [Header("Hit Marker")]
        [SerializeField] private Image m_hitMarkerImage;
        [SerializeField] private Sprite m_hitMarkerSprite;
        [SerializeField] private Color m_bodyHitMarkerColor = new Color(1.0f, 1.0f, 1.0f, 0.9f);
        [SerializeField] private Color m_headshotHitMarkerColor = new Color(1.0f, 0.2f, 0.2f, 1.0f);
        [SerializeField] private float m_bodyHitMarkerDuration = 0.12f;
        [SerializeField] private float m_headshotHitMarkerDuration = 0.16f;
        [SerializeField] private float m_bodyHitMarkerScaleMultiplier = 1.0f;
        [SerializeField] private float m_headshotHitMarkerScaleMultiplier = 1.2f;
        [SerializeField] private float m_hitMarkerMaxAlpha = 1.0f;
        private bool m_isVisible = true;
        private CrosshairViewData.CrosshairType m_currentType = CrosshairViewData.CrosshairType.Cross;
        private Color m_currentColor = Color.white;
        private float m_currentThickness = k_defaultThickness;
        private float m_currentLength = k_defaultLength;
        private float m_currentOpacity = k_defaultOpacity;
        private float m_gap = k_defaultGap;
        private float m_currentSpread;
        private PlaySettingsData.CenterDotShapeOption m_centerDotShape = PlaySettingsData.CenterDotShapeOption.Circle;
        private float m_centerDotSize = k_defaultCenterDotSize;
        private float m_centerDotOpacity = k_defaultCenterDotOpacity;
        private Material m_defaultCenterDotMaterial;
        private Image m_squareDotImage;
        private Image m_heartDotImage;
        private Image m_ringDotImage;
        private Image m_circleDotImage;
        private Image m_activeDotImage;
        private Vector2 m_hitMarkerBaseSize = new Vector2(k_defaultHitMarkerSize, k_defaultHitMarkerSize);
        private Color m_hitMarkerActiveColor;
        private float m_hitMarkerDuration;
        private float m_hitMarkerRemaining;
        private float m_hitMarkerScaleMultiplier = 1.0f;
        public bool HasPreviewShaderMaterials => m_heartCenterDotMaterial != null
            && m_donutCenterDotMaterial != null
            && m_circleCrosshairMaterial != null;
        private void Awake()
        {
            EnsureDotVariants();
            EnsureHitMarkerImage();
            CacheHitMarkerBaseSize();
            StopHitMarker();
        }
        private void Update()
        {
            if (m_hitMarkerRemaining <= 0.0f)
            {
                return;
            }
            m_hitMarkerRemaining = Mathf.Max(0.0f, m_hitMarkerRemaining - Time.unscaledDeltaTime);
            if (m_hitMarkerRemaining <= 0.0f)
            {
                StopHitMarker();
                return;
            }
            UpdateHitMarkerVisual();
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            ValidateEditorReferences();
        }
#endif
        public void ApplyViewData(CrosshairViewData viewData)
        {
            EnsureDotVariants();
            EnsureHitMarkerImage();
            m_isVisible = viewData.IsVisible;
            m_currentType = viewData.Type;
            m_currentColor = viewData.Color;
            m_currentThickness = ClampThickness(viewData.Thickness);
            m_currentLength = ClampLength(viewData.Length);
            m_currentOpacity = ClampOpacity(viewData.Opacity);
            m_gap = ClampGap(viewData.Gap);
            m_currentSpread = ClampGap(viewData.Spread);
            m_centerDotShape = viewData.CenterDotShape;
            m_centerDotSize = ClampCenterDotSize(viewData.CenterDotSize);
            m_centerDotOpacity = ClampCenterDotOpacity(viewData.CenterDotOpacity);
            Refresh();
        }
        public void Refresh()
        {
            EnsureDotVariants();
            EnsureHitMarkerImage();
            UpdateVisibility();
            UpdateShape();
            UpdateColor();
            UpdateSize();
            UpdatePosition();
            RefreshHitMarkerState();
        }
        public void Clear()
        {
            ApplyViewData(CrosshairViewData.Default);
            StopHitMarker();
            SetVisible(false);
        }
        public void SetVisible(bool isVisible)
        {
            m_isVisible = isVisible;
            if (!m_isVisible)
            {
                StopHitMarker();
            }
            Refresh();
        }
        public void PlayHitFeedback(bool isHeadshot)
        {
            if (!m_isVisible)
            {
                return;
            }
            EnsureHitMarkerImage();
            if (m_hitMarkerImage == null)
            {
                return;
            }
            CacheHitMarkerBaseSize();
            m_hitMarkerActiveColor = isHeadshot ? m_headshotHitMarkerColor : m_bodyHitMarkerColor;
            m_hitMarkerDuration = Mathf.Max(0.01f, isHeadshot ? m_headshotHitMarkerDuration : m_bodyHitMarkerDuration);
            m_hitMarkerScaleMultiplier = Mathf.Max(1.0f, isHeadshot ? m_headshotHitMarkerScaleMultiplier : m_bodyHitMarkerScaleMultiplier);
            m_hitMarkerRemaining = m_hitMarkerDuration;
            SetHitMarkerVisible(true);
            UpdateHitMarkerVisual();
        }
        private void EnsureDotVariants()
        {
            if (m_squareDotImage != null && m_heartDotImage != null && m_ringDotImage != null && m_circleDotImage != null)
            {
                return;
            }
            m_defaultCenterDotMaterial = m_centerDot.material;
            m_squareDotImage = m_centerDot;
            m_squareDotImage.name = k_squareVariantName;
            m_squareDotImage.material = m_defaultCenterDotMaterial;
            m_heartDotImage = CreateVariantImage(k_heartVariantName, m_heartCenterDotMaterial != null ? m_heartCenterDotMaterial : m_defaultCenterDotMaterial);
            m_ringDotImage = CreateVariantImage(k_ringVariantName, m_donutCenterDotMaterial != null ? m_donutCenterDotMaterial : m_defaultCenterDotMaterial);
            m_circleDotImage = CreateVariantImage(k_circleVariantName, m_circleCrosshairMaterial != null ? m_circleCrosshairMaterial : m_defaultCenterDotMaterial);
            SetDotVariantActive(null);
        }
        private void EnsureHitMarkerImage()
        {
            if (m_hitMarkerImage != null)
            {
                ApplyHitMarkerSprite();
                return;
            }
            if (m_centerDot == null)
            {
                return;
            }
            GameObject hitMarkerObject = new GameObject(k_hitMarkerOverlayName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            hitMarkerObject.transform.SetParent(transform, false);
            hitMarkerObject.transform.SetAsLastSibling();
            RectTransform rectTransform = hitMarkerObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = new Vector2(k_defaultHitMarkerSize, k_defaultHitMarkerSize);
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale = Vector3.one;
            m_hitMarkerImage = hitMarkerObject.GetComponent<Image>();
            m_hitMarkerImage.raycastTarget = false;
            m_hitMarkerImage.preserveAspect = true;
            m_hitMarkerImage.material = null;
            ApplyHitMarkerSprite();
            hitMarkerObject.SetActive(false);
        }
        private void ApplyHitMarkerSprite()
        {
            if (m_hitMarkerImage == null)
            {
                return;
            }
            Sprite appliedSprite = m_hitMarkerSprite != null ? m_hitMarkerSprite : m_centerDot.sprite;
            m_hitMarkerImage.sprite = appliedSprite;
        }
        private void CacheHitMarkerBaseSize()
        {
            if (m_hitMarkerImage == null)
            {
                return;
            }
            RectTransform rectTransform = m_hitMarkerImage.rectTransform;
            if (rectTransform.sizeDelta.sqrMagnitude <= 0.0001f)
            {
                rectTransform.sizeDelta = new Vector2(k_defaultHitMarkerSize, k_defaultHitMarkerSize);
            }
            m_hitMarkerBaseSize = rectTransform.sizeDelta;
        }
        private Image CreateVariantImage(string variantName, Material material)
        {
            GameObject variantObject = Instantiate(m_centerDot.gameObject, m_centerDot.transform.parent);
            variantObject.name = variantName;
            Image variantImage = variantObject.GetComponent<Image>();
            variantImage.material = material;
            variantObject.SetActive(false);
            return variantImage;
        }
        private void UpdateVisibility()
        {
            if (!m_isVisible)
            {
                SetLineActive(false);
                SetDotActive(false);
            }
        }
        private void RefreshHitMarkerState()
        {
            if (!m_isVisible)
            {
                SetHitMarkerVisible(false);
                return;
            }
            if (m_hitMarkerRemaining > 0.0f)
            {
                SetHitMarkerVisible(true);
                UpdateHitMarkerVisual();
                return;
            }
            SetHitMarkerVisible(false);
        }
        private void UpdateHitMarkerVisual()
        {
            if (m_hitMarkerImage == null)
            {
                return;
            }
            float blend = GetHitMarkerBlend();
            Color color = m_hitMarkerActiveColor;
            color.a = Mathf.Clamp01(blend * Mathf.Clamp01(m_hitMarkerMaxAlpha));
            m_hitMarkerImage.color = color;
            m_hitMarkerImage.rectTransform.sizeDelta = m_hitMarkerBaseSize * Mathf.Lerp(1.0f, m_hitMarkerScaleMultiplier, blend);
        }
        private float GetHitMarkerBlend()
        {
            if (m_hitMarkerRemaining <= 0.0f || m_hitMarkerDuration <= 0.0f)
            {
                return 0.0f;
            }
            return Mathf.Clamp01(m_hitMarkerRemaining / m_hitMarkerDuration);
        }
        private void StopHitMarker()
        {
            m_hitMarkerRemaining = 0.0f;
            m_hitMarkerDuration = 0.0f;
            m_hitMarkerScaleMultiplier = 1.0f;
            if (m_hitMarkerImage == null)
            {
                return;
            }
            m_hitMarkerImage.color = Color.clear;
            m_hitMarkerImage.rectTransform.sizeDelta = m_hitMarkerBaseSize;
            SetHitMarkerVisible(false);
        }
        private void SetHitMarkerVisible(bool isVisible)
        {
            if (m_hitMarkerImage == null)
            {
                return;
            }
            m_hitMarkerImage.gameObject.SetActive(isVisible);
        }
        private void UpdateShape()
        {
            if (!m_isVisible)
            {
                return;
            }
            switch (m_currentType)
            {
                case CrosshairViewData.CrosshairType.Dot:
                    SetLineActive(false);
                    SetDotActive(true);
                    SetDotVariantActive(GetSelectedDotImage());
                    break;
                case CrosshairViewData.CrosshairType.Cross:
                    SetLineActive(true);
                    SetDotActive(true);
                    SetDotVariantActive(GetSelectedDotImage());
                    break;
                case CrosshairViewData.CrosshairType.Circle:
                    SetLineActive(false);
                    SetDotActive(true);
                    SetDotVariantActive(m_circleDotImage);
                    break;
                default:
                    SetLineActive(false);
                    SetDotActive(true);
                    SetDotVariantActive(GetSelectedDotImage());
                    break;
            }
        }
        private Image GetSelectedDotImage()
        {
            switch (m_centerDotShape)
            {
                case PlaySettingsData.CenterDotShapeOption.Heart:
                    return m_heartDotImage;
                case PlaySettingsData.CenterDotShapeOption.Donut:
                    return m_ringDotImage;
                case PlaySettingsData.CenterDotShapeOption.Square:
                    return m_squareDotImage;
                case PlaySettingsData.CenterDotShapeOption.Circle:
                default:
                    return m_circleDotImage;
            }
        }
        private void UpdateColor()
        {
            Color bodyColor = m_currentColor;
            bodyColor.a = m_currentOpacity;
            Color centerColor = m_currentColor;
            centerColor.a = GetAppliedCenterOpacity();
            SetImageColor(m_topLine, bodyColor);
            SetImageColor(m_bottomLine, bodyColor);
            SetImageColor(m_leftLine, bodyColor);
            SetImageColor(m_rightLine, bodyColor);
            SetDotVariantsColor(centerColor);
        }
        private void UpdateSize()
        {
            Vector2 appliedCenterSize = GetAppliedCenterSize();
            SetDotVariantsSize(appliedCenterSize);
            SetSize(GetRectTransform(m_topLine), new Vector2(m_currentThickness, m_currentLength));
            SetSize(GetRectTransform(m_bottomLine), new Vector2(m_currentThickness, m_currentLength));
            SetSize(GetRectTransform(m_leftLine), new Vector2(m_currentLength, m_currentThickness));
            SetSize(GetRectTransform(m_rightLine), new Vector2(m_currentLength, m_currentThickness));
        }
        private void UpdatePosition()
        {
            SetDotVariantsPosition(Vector2.zero);
            if (m_currentType == CrosshairViewData.CrosshairType.Dot || m_currentType == CrosshairViewData.CrosshairType.Circle)
            {
                return;
            }
            float appliedLineOffset = GetAppliedLineOffset();
            SetPosition(GetRectTransform(m_topLine), new Vector2(0.0f, appliedLineOffset));
            SetPosition(GetRectTransform(m_bottomLine), new Vector2(0.0f, -appliedLineOffset));
            SetPosition(GetRectTransform(m_leftLine), new Vector2(-appliedLineOffset, 0.0f));
            SetPosition(GetRectTransform(m_rightLine), new Vector2(appliedLineOffset, 0.0f));
        }
        private void SetLineActive(bool isActive)
        {
            SetActive(m_topLine, isActive);
            SetActive(m_bottomLine, isActive);
            SetActive(m_leftLine, isActive);
            SetActive(m_rightLine, isActive);
        }
        private void SetDotActive(bool isActive)
        {
            SetActive(m_squareDotImage, isActive && m_activeDotImage == m_squareDotImage);
            SetActive(m_heartDotImage, isActive && m_activeDotImage == m_heartDotImage);
            SetActive(m_ringDotImage, isActive && m_activeDotImage == m_ringDotImage);
            SetActive(m_circleDotImage, isActive && m_activeDotImage == m_circleDotImage);
        }
        private void SetDotVariantActive(Image selectedDotImage)
        {
            m_activeDotImage = selectedDotImage;
            SetActive(m_squareDotImage, selectedDotImage == m_squareDotImage);
            SetActive(m_heartDotImage, selectedDotImage == m_heartDotImage);
            SetActive(m_ringDotImage, selectedDotImage == m_ringDotImage);
            SetActive(m_circleDotImage, selectedDotImage == m_circleDotImage);
        }
        private void SetDotVariantsColor(Color color)
        {
            SetImageColor(m_squareDotImage, color);
            SetImageColor(m_heartDotImage, color);
            SetImageColor(m_ringDotImage, color);
            SetImageColor(m_circleDotImage, color);
        }
        private void SetDotVariantsSize(Vector2 size)
        {
            SetSize(GetRectTransform(m_squareDotImage), size);
            SetSize(GetRectTransform(m_heartDotImage), size);
            SetSize(GetRectTransform(m_ringDotImage), size);
            SetSize(GetRectTransform(m_circleDotImage), size);
        }
        private void SetDotVariantsPosition(Vector2 position)
        {
            SetPosition(GetRectTransform(m_squareDotImage), position);
            SetPosition(GetRectTransform(m_heartDotImage), position);
            SetPosition(GetRectTransform(m_ringDotImage), position);
            SetPosition(GetRectTransform(m_circleDotImage), position);
        }
        private float GetAppliedCenterOpacity()
        {
            if (m_currentType == CrosshairViewData.CrosshairType.Circle)
            {
                return m_currentOpacity;
            }
            return m_centerDotOpacity;
        }
        private Vector2 GetAppliedCenterSize()
        {
            return new Vector2(m_centerDotSize, m_centerDotSize);
        }
        private float ClampThickness(float thickness)
        {
            return Mathf.Clamp(thickness, 0.0f, k_maxThickness);
        }
        private float ClampLength(float length)
        {
            return Mathf.Clamp(length, 0.0f, k_maxLength);
        }
        private float ClampOpacity(float opacity)
        {
            return Mathf.Clamp01(opacity);
        }
        private float ClampGap(float gap)
        {
            return Mathf.Clamp(gap, 0.0f, k_maxGap);
        }
        private float ClampCenterDotSize(float size)
        {
            return Mathf.Clamp(size, 0.0f, k_maxCenterDotSize);
        }
        private float ClampCenterDotOpacity(float opacity)
        {
            return Mathf.Clamp01(opacity);
        }
        private float GetAppliedLineOffset()
        {
            return m_gap + m_currentSpread;
        }
        private RectTransform GetRectTransform(Image image)
        {
            return image.rectTransform;
        }
#if UNITY_EDITOR
        private void ValidateEditorReferences()
        {
            if (m_topLine == null)
            {
                Debug.LogError($"{nameof(CrosshairUI)} requires {nameof(m_topLine)}.", this);
            }
            if (m_bottomLine == null)
            {
                Debug.LogError($"{nameof(CrosshairUI)} requires {nameof(m_bottomLine)}.", this);
            }
            if (m_leftLine == null)
            {
                Debug.LogError($"{nameof(CrosshairUI)} requires {nameof(m_leftLine)}.", this);
            }
            if (m_rightLine == null)
            {
                Debug.LogError($"{nameof(CrosshairUI)} requires {nameof(m_rightLine)}.", this);
            }
            if (m_centerDot == null)
            {
                Debug.LogError($"{nameof(CrosshairUI)} requires {nameof(m_centerDot)}.", this);
                return;
            }
        }
#endif
        private void SetImageColor(Image image, Color color)
        {
            image.color = color;
        }
        private void SetSize(RectTransform target, Vector2 size)
        {
            target.sizeDelta = size;
        }
        private void SetPosition(RectTransform target, Vector2 position)
        {
            target.anchoredPosition = position;
        }
        private void SetActive(Image image, bool isActive)
        {
            image.gameObject.SetActive(isActive);
        }
    }
}