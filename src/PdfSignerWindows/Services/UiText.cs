using System;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public static class UiText
    {
        private static bool Russian => System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";

        public static string Template(StampTemplateName value)
        {
            switch (value)
            {
                case StampTemplateName.GostMinimal: return Russian ? "ГОСТ минимальный" : "GOST minimal";
                case StampTemplateName.GostStandard: return Russian ? "ГОСТ стандартный" : "GOST standard";
                case StampTemplateName.GostDetailed: return Russian ? "ГОСТ подробный" : "GOST detailed";
                default: return Russian ? "Пользовательский" : "Custom";
            }
        }

        public static string PageMode(StampPageMode value)
        {
            switch (value)
            {
                case StampPageMode.First: return Russian ? "Первая" : "First";
                case StampPageMode.Last: return Russian ? "Последняя" : "Last";
                case StampPageMode.Specific: return Russian ? "Указанная" : "Specific";
                default: return Russian ? "Все страницы" : "All pages";
            }
        }

        public static string PositionMode(StampPositionMode value)
        {
            switch (value)
            {
                case StampPositionMode.TopLeft: return Russian ? "Сверху слева" : "Top left";
                case StampPositionMode.TopRight: return Russian ? "Сверху справа" : "Top right";
                case StampPositionMode.BottomLeft: return Russian ? "Снизу слева" : "Bottom left";
                case StampPositionMode.Custom: return Russian ? "Пользовательская" : "Custom";
                default: return Russian ? "Снизу справа" : "Bottom right";
            }
        }

        public static string SizeMode(StampSizeMode value)
        {
            switch (value)
            {
                case StampSizeMode.Small:
                case StampSizeMode.Minimal:
                    return Russian ? "Минимальный" : "Minimal";
                case StampSizeMode.Large:
                case StampSizeMode.Detailed:
                    return Russian ? "Подробный" : "Detailed";
                case StampSizeMode.Custom:
                    return Russian ? "Пользовательский" : "Custom";
                default:
                    return Russian ? "Стандартный" : "Standard";
            }
        }

        public static T ParseByText<T>(string text, Func<T, string> toText, T fallback)
        {
            foreach (T value in Enum.GetValues(typeof(T)))
            {
                if (string.Equals(toText(value), text, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(Convert.ToString(value), text, StringComparison.OrdinalIgnoreCase))
                {
                    return value;
                }
            }

            return fallback;
        }
    }
}
