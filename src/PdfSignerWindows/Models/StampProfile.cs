using System;
using System.Runtime.Serialization;

namespace PdfSignerWindows.Models
{
    [DataContract]
    public sealed class StampProfile
    {
        public StampProfile()
        {
            Name = "ГОСТ стандартный";
            TemplateName = StampTemplateName.GostStandard;
            PageMode = StampPageMode.Last;
            SpecificPage = 1;
            PositionMode = StampPositionMode.BottomRight;
            SizeMode = StampSizeMode.Standard;
            WidthMm = 90f;
            HeightMm = 35f;
            Width = MmToPoints(WidthMm);
            Height = MmToPoints(HeightMm);
            X = 36f;
            Y = 36f;
            Margin = 36f;
            OpacityPercent = 100;
            FontSize = 7f;
            MinFontSize = 7f;
            IncludeOwner = true;
            IncludeOrganization = false;
            IncludePosition = false;
            IncludeInn = false;
            IncludeSnils = false;
            IncludeDate = false;
            IncludeTime = false;
            IncludeSerialNumber = true;
            IncludeThumbprint = false;
            IncludeIssuer = false;
            IncludeReason = false;
            IncludeLocation = false;
            IncludeSigningDateTime = false;
            AutoPlace = false;
            IncludeCustomText = false;
            CustomText = string.Empty;
        }

        [DataMember] public string Name { get; set; }
        [DataMember(Name = "templateName")] public StampTemplateName TemplateName { get; set; }
        [DataMember(Name = "widthMm")] public float WidthMm { get; set; }
        [DataMember(Name = "heightMm")] public float HeightMm { get; set; }
        [DataMember] public StampPageMode PageMode { get; set; }
        [DataMember(Name = "pageMode")] public StampPageMode JsonPageMode { get { return PageMode; } set { PageMode = value; } }
        [DataMember] public int SpecificPage { get; set; }
        [DataMember] public StampPositionMode PositionMode { get; set; }
        [DataMember(Name = "positionMode")] public StampPositionMode JsonPositionMode { get { return PositionMode; } set { PositionMode = value; } }
        [DataMember] public StampSizeMode SizeMode { get; set; }
        [DataMember] public float Width { get; set; }
        [DataMember] public float Height { get; set; }
        [DataMember] public float X { get; set; }
        [DataMember(Name = "customX")] public float JsonX { get { return X; } set { X = value; } }
        [DataMember] public float Y { get; set; }
        [DataMember(Name = "customY")] public float JsonY { get { return Y; } set { Y = value; } }
        [DataMember] public float Margin { get; set; }
        [DataMember] public int OpacityPercent { get; set; }
        [DataMember(Name = "fontSize")] public float FontSize { get; set; }
        [DataMember(Name = "minFontSize")] public float MinFontSize { get; set; }
        [DataMember] public bool IncludeOwner { get; set; }
        [DataMember] public bool IncludeOrganization { get; set; }
        [DataMember(Name = "showOrganization")] public bool JsonOrganization { get { return IncludeOrganization; } set { IncludeOrganization = value; } }
        [DataMember] public bool IncludePosition { get; set; }
        [DataMember(Name = "showPosition")] public bool JsonPosition { get { return IncludePosition; } set { IncludePosition = value; } }
        [DataMember] public bool IncludeInn { get; set; }
        [DataMember(Name = "showInn")] public bool JsonInn { get { return IncludeInn; } set { IncludeInn = value; } }
        [DataMember] public bool IncludeSnils { get; set; }
        [DataMember(Name = "showSnils")] public bool JsonSnils { get { return IncludeSnils; } set { IncludeSnils = value; } }
        [DataMember] public bool IncludeDate { get; set; }
        [DataMember] public bool IncludeTime { get; set; }
        [DataMember] public bool IncludeSerialNumber { get; set; }
        [DataMember] public bool IncludeThumbprint { get; set; }
        [DataMember(Name = "showThumbprint")] public bool JsonThumbprint { get { return IncludeThumbprint; } set { IncludeThumbprint = value; } }
        [DataMember] public bool IncludeIssuer { get; set; }
        [DataMember(Name = "showIssuer")] public bool JsonIssuer { get { return IncludeIssuer; } set { IncludeIssuer = value; } }
        [DataMember] public bool IncludeReason { get; set; }
        [DataMember(Name = "showReason")] public bool JsonReason { get { return IncludeReason; } set { IncludeReason = value; } }
        [DataMember] public bool IncludeLocation { get; set; }
        [DataMember] public bool IncludeSigningDateTime { get; set; }
        [DataMember(Name = "showSigningDateTime")] public bool JsonSigningDateTime { get { return IncludeSigningDateTime; } set { IncludeSigningDateTime = value; } }
        [DataMember(Name = "autoPlace")] public bool AutoPlace { get; set; }
        [DataMember(Name = "logoPath")] public string LogoPath { get; set; }
        [DataMember(Name = "logoScalePercent")] public int LogoScalePercent { get; set; }
        [DataMember] public bool IncludeCustomText { get; set; }
        [DataMember(Name = "customText")] public string CustomText { get; set; }

        public StampProfile Clone()
        {
            return (StampProfile)MemberwiseClone();
        }

        public void Normalize()
        {

            if (OpacityPercent < 0) OpacityPercent = 0;
            if (OpacityPercent > 100) OpacityPercent = 100;


            SpecificPage = Math.Max(1, Math.Min(999, SpecificPage));
            X = Limit(X, 0, 2000);
            Y = Limit(Y, 0, 2000);
            Margin = Limit(Margin, 0, 2000);
            MinFontSize = Limit(MinFontSize, 6, 16);
            FontSize = Limit(FontSize, MinFontSize, 16);

            if (SizeMode == StampSizeMode.Small || SizeMode == StampSizeMode.Minimal)
            {
                SizeMode = StampSizeMode.Minimal;
                WidthMm = 70f;
                HeightMm = 25f;
                MinFontSize = Math.Max(6f, MinFontSize);
                FontSize = Math.Max(MinFontSize, Math.Min(FontSize <= 0 ? 6f : FontSize, 7f));
            }
            else if (SizeMode == StampSizeMode.Medium || SizeMode == StampSizeMode.Standard)
            {
                SizeMode = StampSizeMode.Standard;
                WidthMm = 90f;
                HeightMm = 35f;
                MinFontSize = Math.Max(7f, MinFontSize);
                FontSize = Math.Max(MinFontSize, FontSize <= 0 ? 7f : FontSize);
            }
            else if (SizeMode == StampSizeMode.Large || SizeMode == StampSizeMode.Detailed)
            {
                SizeMode = StampSizeMode.Detailed;
                WidthMm = 120f;
                HeightMm = 45f;
                MinFontSize = Math.Max(7f, MinFontSize);
                FontSize = Math.Max(MinFontSize, FontSize <= 0 ? 7f : FontSize);
            }
            else
            {
                SizeMode = StampSizeMode.Custom;
                if (WidthMm <= 0 && Width > 0) WidthMm = PointsToMm(Width);
                if (HeightMm <= 0 && Height > 0) HeightMm = PointsToMm(Height);
                WidthMm = Limit(WidthMm, 60, 200);
                HeightMm = Limit(HeightMm, 20, 100);
                MinFontSize = Math.Max(6f, MinFontSize);
                FontSize = Math.Max(MinFontSize, FontSize <= 0 ? 7f : FontSize);
            }

            Width = MmToPoints(WidthMm);
            Height = MmToPoints(HeightMm);
            if (string.IsNullOrWhiteSpace(CustomText)) CustomText = string.Empty;
            if (LogoScalePercent <= 0) LogoScalePercent = 100;
            if (LogoScalePercent > 300) LogoScalePercent = 300;
        }

        private static float Limit(float value, float min, float max)
        {
            return float.IsNaN(value) ? min : Math.Max(min, Math.Min(max, value));
        }

        public static float MmToPoints(float mm)
        {
            return mm * 72f / 25.4f;
        }

        public static float PointsToMm(float points)
        {
            return points * 25.4f / 72f;
        }
    }
}
