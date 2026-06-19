using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public static class StampPreviewRenderer
    {
        public static void Draw(Graphics graphics, Rectangle bounds, StampProfile profile, string stampText)
        {
            if (graphics == null)
            {
                return;
            }

            if (profile == null)
            {
                profile = new StampProfile();
            }

            profile.Normalize();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.White);

            Rectangle page = new Rectangle(bounds.Left + 16, bounds.Top + 16, Math.Max(160, bounds.Width - 32), Math.Max(210, bounds.Height - 32));
            using (Brush pageBrush = new SolidBrush(Color.FromArgb(250, 250, 250)))
            using (Pen pagePen = new Pen(Color.FromArgb(180, 190, 200)))
            {
                graphics.FillRectangle(pageBrush, page);
                graphics.DrawRectangle(pagePen, page);
            }

            RectangleF stamp = CalculatePreviewRectangle(page, profile);
            StampValidationResult validation = StampLayoutValidator.Validate(profile, stampText);
            string textToDraw = string.IsNullOrWhiteSpace(validation.WrappedText) ? stampText : validation.WrappedText;
            Color blue = Color.FromArgb(0, 74, 173);
            int alpha = Math.Max(0, Math.Min(255, (int)(255f * profile.OpacityPercent / 100f)));
            using (Pen pen = new Pen(Color.FromArgb(alpha, blue), 2f))
            using (Brush brush = new SolidBrush(Color.FromArgb(alpha, blue)))
            using (Font font = new Font("Segoe UI", validation.FontSize, FontStyle.Regular))
            using (StringFormat format = new StringFormat())
            {
                format.Trimming = StringTrimming.EllipsisWord;
                format.FormatFlags = StringFormatFlags.LineLimit;
                graphics.DrawRectangle(pen, stamp.X, stamp.Y, stamp.Width, stamp.Height);
                DrawLogo(graphics, profile, stamp);
                float logoOffset = HasLogo(profile) ? Math.Min(42f, stamp.Width * 0.22f) : 0f;
                RectangleF textRect = new RectangleF(stamp.X + 7 + logoOffset, stamp.Y + 7, Math.Max(1, stamp.Width - 14 - logoOffset), Math.Max(1, stamp.Height - 14));
                graphics.DrawString(textToDraw ?? string.Empty, font, brush, textRect, format);
            }

            if (validation.HasWarnings || !validation.IsValid)
            {
                using (Brush warning = new SolidBrush(Color.FromArgb(180, 40, 30)))
                using (Font font = new Font("Segoe UI", 8f, FontStyle.Bold))
                {
                    graphics.DrawString("Предупреждение: текст может не помещаться или быть плохо читаемым.", font, warning, page.Left + 8, page.Bottom - 22);
                }
            }
        }

        private static bool HasLogo(StampProfile profile)
        {
            return profile != null
                && !string.IsNullOrWhiteSpace(profile.LogoPath)
                && System.IO.File.Exists(profile.LogoPath);
        }

        private static void DrawLogo(Graphics graphics, StampProfile profile, RectangleF stamp)
        {
            if (!HasLogo(profile))
            {
                return;
            }

            try
            {
                System.IO.FileInfo file = new System.IO.FileInfo(profile.LogoPath);
                if (file.Length > 1024 * 1024)
                {
                    return;
                }

                using (Image image = Image.FromFile(profile.LogoPath))
                {
                    float max = Math.Min(36f, stamp.Height - 12f) * profile.LogoScalePercent / 100f;
                    RectangleF logo = new RectangleF(stamp.X + 7, stamp.Y + 7, max, max);
                    graphics.DrawImage(image, logo);
                }
            }
            catch
            {
            }
        }

        private static RectangleF CalculatePreviewRectangle(Rectangle page, StampProfile profile)
        {
            float scale = Math.Min(page.Width / 595f, page.Height / 842f);
            float width = profile.Width * scale;
            float height = profile.Height * scale;
            float margin = profile.Margin * scale;
            float x;
            float y;

            switch (profile.PositionMode)
            {
                case StampPositionMode.TopLeft:
                    x = page.Left + margin;
                    y = page.Top + margin;
                    break;
                case StampPositionMode.TopRight:
                    x = page.Right - margin - width;
                    y = page.Top + margin;
                    break;
                case StampPositionMode.BottomLeft:
                    x = page.Left + margin;
                    y = page.Bottom - margin - height;
                    break;
                case StampPositionMode.Custom:
                    x = page.Left + profile.X * scale;
                    y = page.Bottom - profile.Y * scale - height;
                    break;
                default:
                    x = page.Right - margin - width;
                    y = page.Bottom - margin - height;
                    break;
            }

            return new RectangleF(x, y, width, height);
        }

    }
}
