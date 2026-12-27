using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public static class StampPreviewRenderer
    {
        public static Rectangle PageBounds(Rectangle bounds)
        {
            float scale = Math.Max(0.01f, Math.Min((bounds.Width - 32) / 595f, (bounds.Height - 32) / 842f));
            int width = (int)(595 * scale);
            int height = (int)(842 * scale);
            return new Rectangle(bounds.X + (bounds.Width - width) / 2, bounds.Y + (bounds.Height - height) / 2, width, height);
        }

        public static void Draw(Graphics graphics, Rectangle bounds, StampProfile profile, string stampText, bool zoom = false)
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
            graphics.Clear(Color.FromArgb(234, 240, 243));
            Rectangle page = PageBounds(bounds);
            float scale = Math.Min(page.Width / 595f, page.Height / 842f);
            if (zoom) page = bounds;
            using (Brush pageBrush = new SolidBrush(Color.White))
            using (Pen pagePen = new Pen(Color.FromArgb(180, 190, 200)))
            {
                graphics.FillRectangle(pageBrush, page);
                graphics.DrawRectangle(pagePen, page);
            }

            RectangleF stamp = CalculatePreviewRectangle(page, profile);
            if (zoom)
            {
                scale = Math.Max(0.01f, Math.Min((bounds.Width - 32) / profile.Width, (bounds.Height - 32) / profile.Height));
                float w = profile.Width * scale, h = profile.Height * scale;
                stamp = new RectangleF((bounds.Width - w) / 2, (bounds.Height - h) / 2, w, h);
            }
            StampValidationResult validation = StampLayoutValidator.Validate(profile, stampText);
            string textToDraw = string.IsNullOrWhiteSpace(validation.WrappedText) ? stampText : validation.WrappedText;
            Color blue = Color.FromArgb(0, 74, 173);
            int alpha = Math.Max(0, Math.Min(255, (int)(255f * profile.OpacityPercent / 100f)));
            using (Pen pen = new Pen(Color.FromArgb(alpha, blue), 2f))
            using (Brush brush = new SolidBrush(Color.FromArgb(alpha, blue)))
            using (Font font = new Font("Arial", Math.Max(1, validation.FontSize * scale), FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat format = new StringFormat())
            {
                format.Trimming = StringTrimming.EllipsisWord;
                format.FormatFlags = StringFormatFlags.LineLimit;
                graphics.DrawRectangle(pen, stamp.X, stamp.Y, stamp.Width, stamp.Height);
                DrawLogo(graphics, profile, stamp, scale);
                float logoOffset = HasLogo(profile) ? (StampLayoutValidator.LogoWidth(profile) + 4f) * scale : 0f;
                RectangleF textRect = new RectangleF(stamp.X + 6 * scale + logoOffset, stamp.Y + 5 * scale, Math.Max(1, stamp.Width - 12 * scale - logoOffset), Math.Max(1, stamp.Height - 10 * scale));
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

        private static void DrawLogo(Graphics graphics, StampProfile profile, RectangleF stamp, float scale)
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
                    float maxHeight = Math.Min(profile.Height - 12f, 38f * profile.LogoScalePercent / 100f);
                    float ratio = scale * Math.Min(StampLayoutValidator.LogoWidth(profile) / image.Width, maxHeight / image.Height);
                    RectangleF logo = new RectangleF(stamp.X + 6 * scale, stamp.Y + 6 * scale, image.Width * ratio, image.Height * ratio);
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
            var box = new SmartStampPlacementService().BuildRectangle(
                new iTextSharp.text.Rectangle(595, 842), profile, profile.PositionMode);
            return new RectangleF(page.Left + box.Left * scale, page.Bottom - box.Top * scale,
                box.Width * scale, box.Height * scale);
        }

    }
}
