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
        public enum CrosshairTypeOption
        {
            Dot,
            Cross,
            Circle,
        }

        [SerializeField] private float m_mouseSensitivity = 11.50f;
        [SerializeField] private CrosshairTypeOption m_crosshairType = CrosshairTypeOption.Cross;
        [SerializeField] private Color m_crosshairColor = Color.white;
        [SerializeField] private float m_crosshairThickness = 4.0f;
        [SerializeField] private float m_crosshairLength = 8.0f;
        [SerializeField] private float m_crosshairOpacity = 1.0f;
        [SerializeField] private float m_crosshairGap = 50.0f;
        [SerializeField] private bool m_useCenterDot;
        [SerializeField] private float m_centerDotSize = 4.0f;
        [SerializeField] private float m_centerDotOpacity = 1.0f;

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
            get { return Mathf.Max(0.0f, m_crosshairThickness); }
            set { m_crosshairThickness = Mathf.Max(0.0f, value); }
        }

        public float CrosshairLength
        {
            get { return Mathf.Max(0.0f, m_crosshairLength); }
            set { m_crosshairLength = Mathf.Max(0.0f, value); }
        }

        public float CrosshairOpacity
        {
            get { return Mathf.Clamp01(m_crosshairOpacity); }
            set { m_crosshairOpacity = Mathf.Clamp01(value); }
        }

        public float CrosshairGap
        {
            get { return Mathf.Max(0.0f, m_crosshairGap); }
            set { m_crosshairGap = Mathf.Max(0.0f, value); }
        }

        public bool UseCenterDot
        {
            get { return m_useCenterDot; }
            set { m_useCenterDot = value; }
        }

        public float CenterDotSize
        {
            get { return Mathf.Max(0.0f, m_centerDotSize); }
            set { m_centerDotSize = Mathf.Max(0.0f, value); }
        }

        public float CenterDotOpacity
        {
            get { return Mathf.Clamp01(m_centerDotOpacity); }
            set { m_centerDotOpacity = Mathf.Clamp01(value); }
        }
    }
}
