using System;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public static class UiText
    {
        public static string Template(StampTemplateName value)
        {
            switch (value)
            {
                case StampTemplateName.GostMinimal: return "ГОСТ минимальный";
                case StampTemplateName.GostStandard: return "ГОСТ стандартный";
                case StampTemplateName.GostDetailed: return "ГОСТ подробный";
                default: return "Пользовательский";
            }
        }

        public static string PageMode(StampPageMode value)
        {
            switch (value)
            {
                case StampPageMode.First: return "Первая";
                case StampPageMode.Last: return "Последняя";
                case StampPageMode.Specific: return "Указанная";
                default: return "Все страницы";
            }
        }

        public static string PositionMode(StampPositionMode value)
        {
            switch (value)
            {
                case StampPositionMode.TopLeft: return "Сверху слева";
                case StampPositionMode.TopRight: return "Сверху справа";
                case StampPositionMode.BottomLeft: return "Снизу слева";
                case StampPositionMode.Custom: return "Пользовательская";
                default: return "Снизу справа";
            }
        }

        public static string SizeMode(StampSizeMode value)
        {
            switch (value)
            {
                case StampSizeMode.Small:
                case StampSizeMode.Minimal:
                    return "Минимальный";
                case StampSizeMode.Large:
                case StampSizeMode.Detailed:
                    return "Подробный";
                case StampSizeMode.Custom:
                    return "Пользовательский";
                default:
                    return "Стандартный";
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
