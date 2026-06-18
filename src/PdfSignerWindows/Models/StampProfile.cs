using System;
using System.Runtime.Serialization;

namespace PdfSignerWindows.Models
{
    [DataContract]
    public sealed class StampProfile
    {
        public StampProfile()
        {
            Name = "Default";
            PageMode = StampPageMode.All;
            SpecificPage = 1;
            PositionMode = StampPositionMode.BottomRight;
            SizeMode = StampSizeMode.Medium;
            Width = 220f;
            Height = 94f;
            X = 36f;
            Y = 36f;
            Margin = 36f;
            OpacityPercent = 100;
            IncludeOwner = true;
            IncludeOrganization = false;
            IncludeDate = true;
            IncludeTime = true;
            IncludeSerialNumber = false;
            IncludeThumbprint = true;
            IncludeReason = true;
            IncludeCustomText = false;
            CustomText = string.Empty;
        }

        [DataMember] public string Name { get; set; }
        [DataMember] public StampPageMode PageMode { get; set; }
        [DataMember] public int SpecificPage { get; set; }
        [DataMember] public StampPositionMode PositionMode { get; set; }
        [DataMember] public StampSizeMode SizeMode { get; set; }
        [DataMember] public float Width { get; set; }
        [DataMember] public float Height { get; set; }
        [DataMember] public float X { get; set; }
        [DataMember] public float Y { get; set; }
        [DataMember] public float Margin { get; set; }
        [DataMember] public int OpacityPercent { get; set; }
        [DataMember] public bool IncludeOwner { get; set; }
        [DataMember] public bool IncludeOrganization { get; set; }
        [DataMember] public bool IncludeDate { get; set; }
        [DataMember] public bool IncludeTime { get; set; }
        [DataMember] public bool IncludeSerialNumber { get; set; }
        [DataMember] public bool IncludeThumbprint { get; set; }
        [DataMember] public bool IncludeReason { get; set; }
        [DataMember] public bool IncludeCustomText { get; set; }
        [DataMember] public string CustomText { get; set; }

        public StampProfile Clone()
        {
            return (StampProfile)MemberwiseClone();
        }

        public void Normalize()
        {
            if (SpecificPage < 1) SpecificPage = 1;
            if (Margin < 0) Margin = 0;
            if (OpacityPercent < 0) OpacityPercent = 0;
            if (OpacityPercent > 100) OpacityPercent = 100;

            if (SizeMode == StampSizeMode.Small)
            {
                Width = 180f;
                Height = 74f;
            }
            else if (SizeMode == StampSizeMode.Medium)
            {
                Width = 220f;
                Height = 94f;
            }
            else if (SizeMode == StampSizeMode.Large)
            {
                Width = 280f;
                Height = 120f;
            }
            else
            {
                Width = Math.Max(120f, Width);
                Height = Math.Max(54f, Height);
            }
        }
    }
}
