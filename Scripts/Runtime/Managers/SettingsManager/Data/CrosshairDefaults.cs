using UnityEngine;

namespace KuroAka
{
    public static class CrosshairDefaults
    {
        public const PlaySettingsData.CrosshairTypeOption CrosshairType = PlaySettingsData.CrosshairTypeOption.Cross;
        public const PlaySettingsData.CenterDotShapeOption CenterDotShape = PlaySettingsData.CenterDotShapeOption.Circle;
        public const float CrosshairThickness = 4.0f;
        public const float CrosshairLength = 30.0f;
        public const float CrosshairOpacity = 1.0f;
        public const float CrosshairGap = 25.0f;
        public const float CenterDotSize = 7.0f;
        public const float CenterDotOpacity = 1.0f;
        public static readonly Color CrosshairColor = Color.white;

        public static void ApplyTo(PlaySettingsData playSettingsData)
        {
            playSettingsData.CrosshairType = CrosshairType;
            playSettingsData.CrosshairColor = CrosshairColor;
            playSettingsData.UseCenterDot = true;
            playSettingsData.CenterDotShape = CenterDotShape;
            playSettingsData.CrosshairThickness = CrosshairThickness;
            playSettingsData.CrosshairLength = CrosshairLength;
            playSettingsData.CrosshairOpacity = CrosshairOpacity;
            playSettingsData.CrosshairGap = CrosshairGap;
            playSettingsData.CenterDotSize = CenterDotSize;
            playSettingsData.CenterDotOpacity = CenterDotOpacity;
        }

        public static CrosshairViewData CreateViewData()
        {
            CrosshairViewData viewData = new CrosshairViewData
            {
                IsVisible = true,
                Type = CrosshairViewData.CrosshairType.Cross,
                Color = CrosshairColor,
                Thickness = CrosshairThickness,
                Length = CrosshairLength,
                Opacity = CrosshairOpacity,
                Gap = CrosshairGap,
                Spread = 0.0f,
                UseCenterDot = true,
                CenterDotShape = CenterDotShape,
                CenterDotSize = CenterDotSize,
                CenterDotOpacity = CenterDotOpacity,
            };

            return viewData;
        }
    }
}