using System;
using System.Collections.Generic;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public sealed class SmartStampPlacementService
    {
        public Rectangle FindPlacement(PdfReader reader, int pageNumber, StampProfile profile)
        {
            Rectangle page = reader.GetPageSizeWithRotation(pageNumber);
            IList<Rectangle> occupied = ExtractTextRectangles(reader, pageNumber);
            foreach (StampPositionMode mode in new[] { StampPositionMode.BottomRight, StampPositionMode.BottomLeft, StampPositionMode.TopRight, StampPositionMode.TopLeft })
            {
                Rectangle candidate = BuildRectangle(page, profile, mode);
                if (!IntersectsAny(candidate, occupied))
                {
                    return candidate;
                }
            }

            return BuildRectangle(page, profile, profile.PositionMode);
        }

        public bool Intersects(Rectangle stamp, Rectangle occupied)
        {
            return stamp.Left < occupied.Right
                && stamp.Right > occupied.Left
                && stamp.Bottom < occupied.Top
                && stamp.Top > occupied.Bottom;
        }

        public Rectangle BuildRectangle(Rectangle page, StampProfile profile, StampPositionMode mode)
        {
            float width = profile.Width;
            float height = profile.Height;
            float margin = profile.Margin;
            float left;
            float bottom;

            switch (mode)
            {
                case StampPositionMode.TopLeft:
                    left = page.Left + margin;
                    bottom = page.Top - margin - height;
                    break;
                case StampPositionMode.TopRight:
                    left = page.Right - margin - width;
                    bottom = page.Top - margin - height;
                    break;
                case StampPositionMode.BottomLeft:
                    left = page.Left + margin;
                    bottom = page.Bottom + margin;
                    break;
                case StampPositionMode.Custom:
                    left = page.Left + profile.X;
                    bottom = page.Bottom + profile.Y;
                    break;
                default:
                    left = page.Right - margin - width;
                    bottom = page.Bottom + margin;
                    break;
            }

            left = Math.Max(page.Left + 2f, Math.Min(left, page.Right - width - 2f));
            bottom = Math.Max(page.Bottom + 2f, Math.Min(bottom, page.Top - height - 2f));
            return new Rectangle(left, bottom, left + width, bottom + height);
        }

        private bool IntersectsAny(Rectangle candidate, IList<Rectangle> occupied)
        {
            foreach (Rectangle rect in occupied)
            {
                if (Intersects(candidate, rect))
                {
                    return true;
                }
            }

            return false;
        }

        private static IList<Rectangle> ExtractTextRectangles(PdfReader reader, int pageNumber)
        {
            TextRectangleRenderListener listener = new TextRectangleRenderListener();
            try
            {
                PdfTextExtractor.GetTextFromPage(reader, pageNumber, listener);
            }
            catch
            {
            }

            return listener.Rectangles;
        }

        private sealed class TextRectangleRenderListener : ITextExtractionStrategy
        {
            public readonly IList<Rectangle> Rectangles = new List<Rectangle>();

            public void BeginTextBlock()
            {
            }

            public void EndTextBlock()
            {
            }

            public void RenderImage(ImageRenderInfo renderInfo)
            {
            }

            public void RenderText(TextRenderInfo renderInfo)
            {
                LineSegment baseline = renderInfo.GetBaseline();
                Vector start = baseline.GetStartPoint();
                Vector end = baseline.GetEndPoint();
                float left = Math.Min(start[Vector.I1], end[Vector.I1]);
                float right = Math.Max(start[Vector.I1], end[Vector.I1]);
                float bottom = Math.Min(start[Vector.I2], end[Vector.I2]) - 3f;
                float top = Math.Max(start[Vector.I2], end[Vector.I2]) + Math.Max(8f, renderInfo.GetSingleSpaceWidth());
                if (right > left && top > bottom)
                {
                    Rectangles.Add(new Rectangle(left, bottom, right, top));
                }
            }

            public string GetResultantText()
            {
                return string.Empty;
            }
        }
    }
}
