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
        public float CenterDotSize;
        public float CenterDotOpacity;

        public static CrosshairViewData Default
        {
            get
            {
                CrosshairViewData viewData = new CrosshairViewData
                {
                    IsVisible = true,
                    Type = CrosshairType.Cross,
                    Color = Color.white,
                    Thickness = 4.0f,
                    Length = 8.0f,
                    Opacity = 1.0f,
                    Gap = 50.0f,
                    Spread = 0.0f,
                    UseCenterDot = false,
                    CenterDotSize = 4.0f,
                    CenterDotOpacity = 1.0f,
                };

                return viewData;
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
            viewData.UseCenterDot = playSettingsData.UseCenterDot;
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
