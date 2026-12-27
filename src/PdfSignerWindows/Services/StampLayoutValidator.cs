using System;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public static class StampLayoutValidator
    {
        private const float MinWidthMm = 60f;
        private const float MinHeightMm = 20f;

        internal static float LogoWidth(StampProfile profile)
        {
            if (string.IsNullOrWhiteSpace(profile.LogoPath) || !System.IO.File.Exists(profile.LogoPath)) return 0;
            return Math.Min(profile.Width * 0.4f, Math.Min(38f, profile.Width * 0.2f) * profile.LogoScalePercent / 100f);
        }

        public static StampValidationResult Validate(StampProfile profile, string text)
        {
            if (profile == null)
            {
                profile = new StampProfile();
            }

            profile.Normalize();
            StampValidationResult result = new StampValidationResult();
            result.FontSize = Math.Max(6f, profile.FontSize);

            if (profile.WidthMm < MinWidthMm || profile.HeightMm < MinHeightMm)
            {
                result.Errors.Add("Размер штампа не может быть меньше 60x20 мм.");
            }

            if (profile.MinFontSize < 6f || profile.FontSize < 6f)
            {
                result.Errors.Add("Размер шрифта не может быть меньше 6 pt.");
            }

            string source = text ?? string.Empty;
            float innerWidthPoints = Math.Max(1f, profile.Width - 12f - (LogoWidth(profile) > 0 ? LogoWidth(profile) + 4f : 0));
            float innerHeightPoints = Math.Max(1f, profile.Height - 10f);
            int charsPerLine = Math.Max(8, (int)(innerWidthPoints / Math.Max(3.2f, result.FontSize * 0.52f)));
            string wrapped = StampTextBuilder.WrapText(source, charsPerLine);

            while (result.FontSize > profile.MinFontSize && !Fits(wrapped, innerHeightPoints, result.FontSize))
            {
                result.FontSize = Math.Max(profile.MinFontSize, result.FontSize - 0.5f);
                charsPerLine = Math.Max(8, (int)(innerWidthPoints / Math.Max(3.2f, result.FontSize * 0.52f)));
                wrapped = StampTextBuilder.WrapText(source, charsPerLine);
            }

            result.WrappedText = wrapped;

            if (!Fits(wrapped, innerHeightPoints, result.FontSize))
            {
                result.Warnings.Add("Текст штампа не помещается в выбранную область. Увеличьте размер штампа или отключите часть полей.");
            }

            if (profile.OpacityPercent < 55)
            {
                result.Warnings.Add("Прозрачность может быть слишком высокой для читаемости штампа.");
            }

            return result;
        }

        private static bool Fits(string text, float heightPoints, float fontSize)
        {
            string[] lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');
            float lineHeight = Math.Max(fontSize + 1.4f, fontSize * 1.22f);
            return lines.Length * lineHeight <= heightPoints;
        }
    }
}
