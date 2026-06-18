using System;
using System.IO;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.security;
using PdfSignerWindows.Models;
using AppCertificateInfo = PdfSignerWindows.Models.CertificateInfo;

namespace PdfSignerWindows.Services
{
    public sealed class PdfSigningService
    {
        private readonly CadesComSigner _signer;

        public PdfSigningService(CadesComSigner signer)
        {
            _signer = signer;
        }

        public string SignPdf(string inputPath, string outputDirectory, AppCertificateInfo certificate, string reason, bool createDetachedSignature, bool saveNextToSource)
        {
            return SignPdf(inputPath, outputDirectory, certificate, reason, createDetachedSignature, saveNextToSource, new StampProfile());
        }

        public string SignPdf(string inputPath, string outputDirectory, AppCertificateInfo certificate, string reason, bool createDetachedSignature, bool saveNextToSource, StampProfile stampProfile)
        {
            if (string.IsNullOrWhiteSpace(inputPath))
            {
                throw new ArgumentException("Input path is required.", "inputPath");
            }

            if (certificate == null)
            {
                throw new ArgumentNullException("certificate");
            }

            string suitabilityMessage;
            if (!CryptoProDiagnosticsService.IsSuitableForSigning(certificate.Certificate, out suitabilityMessage))
            {
                throw new InvalidOperationException(suitabilityMessage);
            }

            string effectiveOutputDirectory = ResolveOutputDirectory(inputPath, outputDirectory, saveNextToSource);
            Directory.CreateDirectory(effectiveOutputDirectory);
            string outputPath = CreateOutputPath(inputPath, effectiveOutputDirectory);

            if (createDetachedSignature)
            {
                StampPdfOnly(inputPath, outputPath, certificate, reason, stampProfile);
                byte[] detachedSignature = CreateDetachedSignature(outputPath, certificate);
                WriteDetachedSignatureFile(outputPath, effectiveOutputDirectory, detachedSignature);
            }
            else
            {
                StampAndEmbedSignature(inputPath, outputPath, certificate, reason, stampProfile);
            }

            return outputPath;
        }

        private void StampAndEmbedSignature(string inputPath, string outputPath, AppCertificateInfo certificate, string reason, StampProfile stampProfile)
        {
            using (PdfReader reader = new PdfReader(inputPath))
            using (FileStream output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                PdfStamper stamper = PdfStamper.CreateSignature(reader, output, '\0', null, true);
                DateTime signDate = DateTime.Now;
                DrawStamp(stamper, reader, certificate, reason, signDate, stampProfile);

                PdfSignatureAppearance appearance = stamper.SignatureAppearance;
                appearance.Reason = reason;
                appearance.Location = Environment.MachineName;
                appearance.SignDate = signDate;

                IExternalSignatureContainer container = new CadesExternalSignatureContainer(_signer, certificate.Thumbprint);
                MakeSignature.SignExternalContainer(appearance, container, 65536);
            }
        }

        private static void StampPdfOnly(string inputPath, string outputPath, AppCertificateInfo certificate, string reason, StampProfile stampProfile)
        {
            using (PdfReader reader = new PdfReader(inputPath))
            using (FileStream output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (PdfStamper stamper = new PdfStamper(reader, output))
            {
                DateTime signDate = DateTime.Now;
                DrawStamp(stamper, reader, certificate, reason, signDate, stampProfile);
            }
        }

        private byte[] CreateDetachedSignature(string inputPath, AppCertificateInfo certificate)
        {
            using (FileStream input = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                return _signer.SignDetached(input, certificate.Thumbprint);
            }
        }

        private static void WriteDetachedSignatureFile(string inputPath, string outputDirectory, byte[] signature)
        {
            string signaturePath = CreateDetachedSignaturePath(inputPath, outputDirectory);
            File.WriteAllBytes(signaturePath, signature);
        }

        private static void DrawStamp(PdfStamper stamper, PdfReader reader, AppCertificateInfo certificate, string reason, DateTime signDate, StampProfile profile)
        {
            if (profile == null)
            {
                profile = new StampProfile();
            }

            profile.Normalize();
            string stampText = StampTextBuilder.Build(profile, certificate, reason, signDate);
            StampValidationResult validation = StampLayoutValidator.Validate(profile, stampText);
            stampText = validation.WrappedText;
            BaseFont baseFont = CreateStampFont();
            BaseColor stampBlue = new BaseColor(0, 74, 173);

            for (int pageNumber = 1; pageNumber <= reader.NumberOfPages; pageNumber++)
            {
                if (!ShouldStampPage(pageNumber, reader.NumberOfPages, profile))
                {
                    continue;
                }

                Rectangle page = reader.GetPageSizeWithRotation(pageNumber);
                Rectangle stamp = BuildStampRectangle(page, profile);
                PdfContentByte canvas = stamper.GetOverContent(pageNumber);
                PdfGState state = new PdfGState();
                float opacity = Math.Max(0f, Math.Min(1f, profile.OpacityPercent / 100f));
                state.StrokeOpacity = opacity;
                state.FillOpacity = opacity;

                canvas.SaveState();
                canvas.SetGState(state);
                canvas.SetColorStroke(stampBlue);
                canvas.SetLineWidth(1.2f);
                canvas.RoundRectangle(stamp.Left, stamp.Bottom, stamp.Width, stamp.Height, 4f);
                canvas.Stroke();

                ColumnText column = new ColumnText(canvas);
                Font font = new Font(baseFont, validation.FontSize, Font.NORMAL, stampBlue);
                column.SetSimpleColumn(
                    new Phrase(stampText, font),
                    stamp.Left + 6f,
                    stamp.Bottom + 5f,
                    stamp.Right - 6f,
                    stamp.Top - 5f,
                    Math.Max(validation.FontSize + 1.4f, validation.FontSize * 1.22f),
                    Element.ALIGN_LEFT);
                column.Go();
                canvas.RestoreState();
            }
        }

        private static bool ShouldStampPage(int pageNumber, int pageCount, StampProfile profile)
        {
            if (profile.PageMode == StampPageMode.All)
            {
                return true;
            }

            if (profile.PageMode == StampPageMode.First)
            {
                return pageNumber == 1;
            }

            if (profile.PageMode == StampPageMode.Last)
            {
                return pageNumber == pageCount;
            }

            return pageNumber == Math.Max(1, Math.Min(pageCount, profile.SpecificPage));
        }

        private static BaseFont CreateStampFont()
        {
            string arial = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
            if (File.Exists(arial))
            {
                return BaseFont.CreateFont(arial, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            }

            return BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
        }

        private static Rectangle BuildStampRectangle(Rectangle page, StampProfile profile)
        {
            float width = profile.Width;
            float height = profile.Height;
            float margin = profile.Margin;
            float left;
            float bottom;

            switch (profile.PositionMode)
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

        private static string CreateOutputPath(string inputPath, string outputDirectory)
        {
            string fileName = Path.GetFileNameWithoutExtension(inputPath);
            string extension = Path.GetExtension(inputPath);
            string candidate = Path.Combine(outputDirectory, fileName + "-signed" + extension);
            int index = 2;

            while (File.Exists(candidate))
            {
                candidate = Path.Combine(outputDirectory, fileName + "-signed-" + index + extension);
                index++;
            }

            return candidate;
        }

        private static string ResolveOutputDirectory(string inputPath, string outputDirectory, bool saveNextToSource)
        {
            if (saveNextToSource)
            {
                return Path.GetDirectoryName(inputPath);
            }

            return outputDirectory;
        }

        private static string CreateDetachedSignaturePath(string inputPath, string outputDirectory)
        {
            string fileName = Path.GetFileNameWithoutExtension(inputPath);
            string candidate = Path.Combine(outputDirectory, fileName + ".sig");
            int index = 2;

            while (File.Exists(candidate))
            {
                candidate = Path.Combine(outputDirectory, fileName + "-" + index + ".sig");
                index++;
            }

            return candidate;
        }

        private sealed class CadesExternalSignatureContainer : IExternalSignatureContainer
        {
            private readonly CadesComSigner _signer;
            private readonly string _thumbprint;

            public CadesExternalSignatureContainer(CadesComSigner signer, string thumbprint)
            {
                _signer = signer;
                _thumbprint = thumbprint;
            }

            public byte[] Sign(Stream data)
            {
                return _signer.SignDetached(data, _thumbprint);
            }

            public void ModifySigningDictionary(PdfDictionary signDic)
            {
                signDic.Put(PdfName.FILTER, PdfName.ADOBE_PPKLITE);
                signDic.Put(PdfName.SUBFILTER, new PdfName("ETSI.CAdES.detached"));
            }
        }
    }
}
