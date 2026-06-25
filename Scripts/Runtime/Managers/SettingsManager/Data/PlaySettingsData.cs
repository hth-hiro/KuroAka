using System;
using UnityEngine;

/// <summary>
/// Stores gameplay-related setting values such as sensitivity and crosshair options.
/// </summary>
namespace KuroAka
{
    [Serializable]
    public class PlaySettingsData
    {
        private const float k_maxThickness = 20.0f;
        private const float k_maxLength = 40.0f;
        private const float k_maxGap = 100.0f;
        private const float k_maxCenterDotSize = 20.0f;

        public enum CrosshairTypeOption
        {
            Dot,
            Cross,
            Circle,
        }

        public enum CenterDotShapeOption
        {
            Circle,
            Heart,
            Donut,
            Square,
        }

        [SerializeField] private float m_mouseSensitivity = 11.50f;
        [SerializeField] private CrosshairTypeOption m_crosshairType;
        [SerializeField] private Color m_crosshairColor;
        [SerializeField] private float m_crosshairThickness;
        [SerializeField] private float m_crosshairLength;
        [SerializeField] private float m_crosshairOpacity;
        [SerializeField] private float m_crosshairGap;
        [SerializeField] private bool m_useCenterDot = true;
        [SerializeField] private CenterDotShapeOption m_centerDotShape;
        [SerializeField] private float m_centerDotSize;
        [SerializeField] private float m_centerDotOpacity;

        public PlaySettingsData()
        {
            CrosshairDefaults.ApplyTo(this);
        }

        public float MouseSensitivity
        {
            get { return Mathf.Max(0.0f, m_mouseSensitivity); }
            set { m_mouseSensitivity = Mathf.Max(0.0f, value); }
        }

        public CrosshairTypeOption CrosshairType
        {
            get { return m_crosshairType; }
            set { m_crosshairType = value; }
        }

        public Color CrosshairColor
        {
            get { return m_crosshairColor; }
            set { m_crosshairColor = value; }
        }

        public float CrosshairThickness
        {
            get { return Mathf.Clamp(m_crosshairThickness, 0.0f, k_maxThickness); }
            set { m_crosshairThickness = Mathf.Clamp(value, 0.0f, k_maxThickness); }
        }

        public float CrosshairLength
        {
            get { return Mathf.Clamp(m_crosshairLength, 0.0f, k_maxLength); }
            set { m_crosshairLength = Mathf.Clamp(value, 0.0f, k_maxLength); }
        }

        public float CrosshairOpacity
        {
            get { return Mathf.Clamp01(m_crosshairOpacity); }
            set { m_crosshairOpacity = Mathf.Clamp01(value); }
        }

        public float CrosshairGap
        {
            get { return Mathf.Clamp(m_crosshairGap, 0.0f, k_maxGap); }
            set { m_crosshairGap = Mathf.Clamp(value, 0.0f, k_maxGap); }
        }

        public bool UseCenterDot
        {
            get { return m_useCenterDot; }
            set { m_useCenterDot = value; }
        }

        public CenterDotShapeOption CenterDotShape
        {
            get { return m_centerDotShape; }
            set { m_centerDotShape = value; }
        }

        public float CenterDotSize
        {
            get { return Mathf.Clamp(m_centerDotSize, 0.0f, k_maxCenterDotSize); }
            set { m_centerDotSize = Mathf.Clamp(value, 0.0f, k_maxCenterDotSize); }
        }

        public float CenterDotOpacity
        {
            get { return Mathf.Clamp01(m_centerDotOpacity); }
            set { m_centerDotOpacity = Mathf.Clamp01(value); }
        }
    }
}