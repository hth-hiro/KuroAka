using UnityEngine;
using UnityEngine.UI;

namespace KuroAka
{
    public class CrosshairUI : MonoBehaviour
    {
        [SerializeField] private Image m_topLine;
        [SerializeField] private Image m_bottomLine;
        [SerializeField] private Image m_leftLine;
        [SerializeField] private Image m_rightLine;
        [SerializeField] private Image m_centerDot;
        [SerializeField] private Image m_circleImage;

        private bool m_isVisible = true;
        private CrosshairViewData.CrosshairType m_currentType = CrosshairViewData.CrosshairType.Cross;
        private Color m_currentColor = Color.white;
        private float m_currentThickness = 4.0f;
        private float m_currentLength = 8.0f;
        private float m_currentOpacity = 1.0f;
        private float m_gap = 50.0f;
        private float m_currentSpread;
        private bool m_useCenterDot;
        private float m_centerDotSize = 4.0f;
        private float m_centerDotOpacity = 1.0f;

        public void ApplyViewData(CrosshairViewData viewData)
        {
            m_isVisible = viewData.IsVisible;
            m_currentType = viewData.Type;
            m_currentColor = viewData.Color;
            m_currentThickness = ClampThickness(viewData.Thickness);
            m_currentLength = ClampLength(viewData.Length);
            m_currentOpacity = ClampOpacity(viewData.Opacity);
            m_gap = ClampGap(viewData.Gap);
            m_currentSpread = ClampGap(viewData.Spread);
            m_useCenterDot = viewData.UseCenterDot;
            m_centerDotSize = ClampCenterDotSize(viewData.CenterDotSize);
            m_centerDotOpacity = ClampCenterDotOpacity(viewData.CenterDotOpacity);

            Refresh();
        }

        public void Refresh()
        {
            UpdateVisibility();
            UpdateShape();
            UpdateColor();
            UpdateSize();
            UpdatePosition();
        }

        public void Clear()
        {
            ApplyViewData(CrosshairViewData.Default);
            SetVisible(false);
            //SetSpread(0.0f);
        }

        public void SetVisible(bool isVisible)
        {
            m_isVisible = isVisible;
            UpdateVisibility();
            UpdateShape();
        }

        //public void SetSpread(float spread)
        //{
        //    m_currentSpread = ClampGap(spread);
        //    UpdateSize();
        //    UpdatePosition();
        //}

        //public void SetColor(Color color)
        //{
        //    m_currentColor = color;
        //    UpdateColor();
        //}

        //public void SetCrosshairType(CrosshairViewData.CrosshairType crosshairType)
        //{
        //    m_currentType = crosshairType;
        //    UpdateShape();
        //    UpdateSize();
        //    UpdatePosition();
        //    UpdateColor();
        //}

        //public void SetThickness(float thickness)
        //{
        //    m_currentThickness = ClampThickness(thickness);
        //    UpdateSize();
        //}

        //public void SetLength(float length)
        //{
        //    m_currentLength = ClampLength(length);
        //    UpdateSize();
        //}

        //public void SetOpacity(float opacity)
        //{
        //    m_currentOpacity = ClampOpacity(opacity);
        //    UpdateColor();
        //}

        //public void SetGap(float gap)
        //{
        //    m_gap = ClampGap(gap);
        //    UpdateSize();
        //    UpdatePosition();
        //}

        //public void SetUseCenterDot(bool useCenterDot)
        //{
        //    m_useCenterDot = useCenterDot;
        //    UpdateShape();
        //    UpdateColor();
        //}

        //public void SetCenterDotSize(float size)
        //{
        //    m_centerDotSize = ClampCenterDotSize(size);
        //    UpdateSize();
        //}

        //public void SetCenterDotOpacity(float opacity)
        //{
        //    m_centerDotOpacity = ClampCenterDotOpacity(opacity);
        //    UpdateColor();
        //}

        private void UpdateVisibility()
        {
            if (!m_isVisible)
            {
                SetLineActive(false);
                SetDotActive(false);
                SetCircleActive(false);
                return;
            }

            UpdateShape();
        }

        private void UpdateShape()
        {
            if (!m_isVisible)
            {
                SetLineActive(false);
                SetDotActive(false);
                SetCircleActive(false);
                return;
            }

            bool useCenterDot = ShouldUseCenterDot();
            switch (m_currentType)
            {
                case CrosshairViewData.CrosshairType.Dot:
                    SetLineActive(false);
                    SetCircleActive(false);
                    SetDotActive(true);
                    break;
                case CrosshairViewData.CrosshairType.Cross:
                    SetLineActive(true);
                    SetCircleActive(false);
                    SetDotActive(useCenterDot);
                    break;
                case CrosshairViewData.CrosshairType.Circle:
                    SetLineActive(false);
                    SetCircleActive(true);
                    SetDotActive(useCenterDot);
                    break;
                default:
                    SetLineActive(false);
                    SetCircleActive(false);
                    SetDotActive(false);
                    break;
            }
        }

        private void UpdateColor()
        {
            Color bodyColor = m_currentColor;
            bodyColor.a = m_currentOpacity;

            Color dotColor = m_currentColor;
            dotColor.a = m_centerDotOpacity;

            SetImageColor(m_topLine, bodyColor);
            SetImageColor(m_bottomLine, bodyColor);
            SetImageColor(m_leftLine, bodyColor);
            SetImageColor(m_rightLine, bodyColor);
            SetImageColor(m_circleImage, bodyColor);
            SetImageColor(m_centerDot, dotColor);
        }

        private void UpdateSize()
        {
            SetSize(GetRectTransform(m_centerDot), new Vector2(m_centerDotSize, m_centerDotSize));
            SetSize(GetRectTransform(m_topLine), new Vector2(m_currentThickness, m_currentLength));
            SetSize(GetRectTransform(m_bottomLine), new Vector2(m_currentThickness, m_currentLength));
            SetSize(GetRectTransform(m_leftLine), new Vector2(m_currentLength, m_currentThickness));
            SetSize(GetRectTransform(m_rightLine), new Vector2(m_currentLength, m_currentThickness));

            float appliedRadius = m_gap + m_currentSpread;
            float diameter = appliedRadius * 2.0f;
            SetSize(GetRectTransform(m_circleImage), new Vector2(diameter, diameter));
        }

        private void UpdatePosition()
        {
            SetPosition(GetRectTransform(m_centerDot), Vector2.zero);

            if (m_currentType == CrosshairViewData.CrosshairType.Circle)
            {
                SetPosition(GetRectTransform(m_circleImage), Vector2.zero);
                return;
            }

            if (m_currentType == CrosshairViewData.CrosshairType.Dot)
            {
                return;
            }

            float appliedGap = m_gap + m_currentSpread;
            SetPosition(GetRectTransform(m_topLine), new Vector2(0.0f, appliedGap));
            SetPosition(GetRectTransform(m_bottomLine), new Vector2(0.0f, -appliedGap));
            SetPosition(GetRectTransform(m_leftLine), new Vector2(-appliedGap, 0.0f));
            SetPosition(GetRectTransform(m_rightLine), new Vector2(appliedGap, 0.0f));
        }

        private bool ShouldUseCenterDot()
        {
            if (m_currentType == CrosshairViewData.CrosshairType.Dot)
            {
                return true;
            }

            return m_useCenterDot;
        }

        private void SetLineActive(bool isActive)
        {
            SetActive(GetRectTransform(m_topLine), isActive);
            SetActive(GetRectTransform(m_bottomLine), isActive);
            SetActive(GetRectTransform(m_leftLine), isActive);
            SetActive(GetRectTransform(m_rightLine), isActive);
        }

        private void SetDotActive(bool isActive)
        {
            SetActive(GetRectTransform(m_centerDot), isActive);
        }

        private void SetCircleActive(bool isActive)
        {
            SetActive(GetRectTransform(m_circleImage), isActive);
        }

        private float ClampThickness(float thickness)
        {
            return Mathf.Max(0.0f, thickness);
        }

        private float ClampLength(float length)
        {
            return Mathf.Max(0.0f, length);
        }

        private float ClampOpacity(float opacity)
        {
            return Mathf.Clamp01(opacity);
        }

        private float ClampGap(float gap)
        {
            return Mathf.Max(0.0f, gap);
        }

        private float ClampCenterDotSize(float size)
        {
            return Mathf.Max(0.0f, size);
        }

        private float ClampCenterDotOpacity(float opacity)
        {
            return Mathf.Clamp01(opacity);
        }

        private RectTransform GetRectTransform(Image image)
        {
            if (image == null)
            {
                return null;
            }

            return image.rectTransform;
        }

        private void SetImageColor(Image image, Color color)
        {
            if (image == null)
            {
                return;
            }

            image.color = color;
        }

        private void SetSize(RectTransform target, Vector2 size)
        {
            if (target == null)
            {
                return;
            }

            target.sizeDelta = size;
        }

        private void SetPosition(RectTransform target, Vector2 position)
        {
            if (target == null)
            {
                return;
            }

            target.anchoredPosition = position;
        }

        private void SetActive(RectTransform target, bool isActive)
        {
            if (target == null)
            {
                return;
            }

            target.gameObject.SetActive(isActive);
        }
    }
}
