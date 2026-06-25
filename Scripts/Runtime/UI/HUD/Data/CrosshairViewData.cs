using System;
using UnityEngine;

namespace KuroAka
{
    public struct CrosshairViewData
    {
        public enum CrosshairType
        {
            Dot,
            Cross,
            Circle,
        }

        public bool IsVisible;
        public CrosshairType Type;
        public Color Color;
        public float Thickness;
        public float Length;
        public float Opacity;
        public float Gap;
        public float Spread;
        public bool UseCenterDot;
        public PlaySettingsData.CenterDotShapeOption CenterDotShape;
        public float CenterDotSize;
        public float CenterDotOpacity;

        public static CrosshairViewData Default
        {
            get
            {
                return CrosshairDefaults.CreateViewData();
            }
        }

        public static CrosshairViewData FromPlaySettingsData(PlaySettingsData playSettingsData)
        {
            CrosshairViewData viewData = Default;
            if (playSettingsData == null)
            {
                return viewData;
            }

            viewData.IsVisible = true;
            viewData.Type = ConvertCrosshairType(playSettingsData.CrosshairType);
            viewData.Color = playSettingsData.CrosshairColor;
            viewData.Thickness = playSettingsData.CrosshairThickness;
            viewData.Length = playSettingsData.CrosshairLength;
            viewData.Opacity = playSettingsData.CrosshairOpacity;
            viewData.Gap = playSettingsData.CrosshairGap;
            viewData.Spread = 0.0f;
            viewData.UseCenterDot = true;
            viewData.CenterDotShape = playSettingsData.CenterDotShape;
            viewData.CenterDotSize = playSettingsData.CenterDotSize;
            viewData.CenterDotOpacity = playSettingsData.CenterDotOpacity;
            return viewData;
        }

        private static CrosshairType ConvertCrosshairType(PlaySettingsData.CrosshairTypeOption crosshairType)
        {
            switch (crosshairType)
            {
                case PlaySettingsData.CrosshairTypeOption.Dot:
                    return CrosshairType.Dot;
                case PlaySettingsData.CrosshairTypeOption.Circle:
                    return CrosshairType.Circle;
                case PlaySettingsData.CrosshairTypeOption.Cross:
                default:
                    return CrosshairType.Cross;
            }
        }
    }
}