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

            if (!saveNextToSource && string.IsNullOrWhiteSpace(outputDirectory))
                throw new InvalidOperationException(new Localization().SelectOutputFolder);

            string effectiveOutputDirectory = ResolveOutputDirectory(inputPath, outputDirectory, saveNextToSource);
            Directory.CreateDirectory(effectiveOutputDirectory);
            string outputPath = CreateOutputPath(inputPath, effectiveOutputDirectory);

            string temp = Path.Combine(effectiveOutputDirectory, Path.GetRandomFileName());
            string tempSig = temp + ".sig";
            try
            {
                if (createDetachedSignature)
                {
                    StampPdfOnly(inputPath, temp, certificate, reason, stampProfile);
                    byte[] signature = CreateDetachedSignature(temp, certificate);
                    using (var stream = new FileStream(tempSig, FileMode.CreateNew, FileAccess.Write))
                        stream.Write(signature, 0, signature.Length);
                }
                else
                {
                    StampAndEmbedSignature(inputPath, temp, certificate, reason, stampProfile);
                }

                // Publish only completed files, never overwrite a concurrent result.
                File.Move(temp, outputPath);
                if (createDetachedSignature)
                {
                    try { File.Move(tempSig, Path.ChangeExtension(outputPath, ".sig")); }
                    catch
                    {
                        File.Delete(outputPath);
                        throw;
                    }
                }
                return outputPath;
            }
            finally
            {
                DeleteTemporary(temp);
                DeleteTemporary(tempSig);
            }
        }

        private static void DeleteTemporary(string path)
        {
            try { File.Delete(path); }
            catch (Exception ex) { AppLogger.Error("Temporary file cleanup failed", ex); }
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

                IExternalSignatureContainer container = new CadesExternalSignatureContainer(_signer, certificate);
                MakeSignature.SignExternalContainer(appearance, container, 65536);
            }
        }

        private static void StampPdfOnly(string inputPath, string outputPath, AppCertificateInfo certificate, string reason, StampProfile stampProfile)
        {
            using (PdfReader reader = new PdfReader(inputPath))
            using (FileStream output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (PdfStamper stamper = new PdfStamper(reader, output, '\0', true))
            {
                DateTime signDate = DateTime.Now;
                DrawStamp(stamper, reader, certificate, reason, signDate, stampProfile);
            }
        }

        private byte[] CreateDetachedSignature(string inputPath, AppCertificateInfo certificate)
        {
            using (FileStream input = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                return _signer.SignDetached(input, certificate);
            }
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
            SmartStampPlacementService placementService = new SmartStampPlacementService();

            for (int pageNumber = 1; pageNumber <= reader.NumberOfPages; pageNumber++)
            {
                if (!ShouldStampPage(pageNumber, reader.NumberOfPages, profile))
                {
                    continue;
                }

                Rectangle page = reader.GetPageSizeWithRotation(pageNumber);
                if (profile.Width + 4 > page.Width || profile.Height + 4 > page.Height)
                    throw new InvalidOperationException(new Localization().StampOverflow);
                Rectangle stamp = profile.AutoPlace ? placementService.FindPlacement(reader, pageNumber, profile) : BuildStampRectangle(page, profile);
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
                DrawLogoIfAvailable(canvas, stamp, profile);

                ColumnText column = new ColumnText(canvas);
                Font font = new Font(baseFont, validation.FontSize, Font.NORMAL, stampBlue);
                float textLeft = stamp.Left + 6f + LogoTextOffset(profile);
                column.SetSimpleColumn(
                    new Phrase(stampText, font),
                    textLeft,
                    stamp.Bottom + 5f,
                    stamp.Right - 6f,
                    stamp.Top - 5f,
                    Math.Max(validation.FontSize + 1.4f, validation.FontSize * 1.22f),
                    Element.ALIGN_LEFT);
                if (ColumnText.HasMoreText(column.Go()))
                    throw new InvalidOperationException(new Localization().StampOverflow);
                canvas.RestoreState();
            }
        }

        private static float LogoTextOffset(StampProfile profile)
        {
            return HasLogo(profile) ? StampLayoutValidator.LogoWidth(profile) + 4f : 0f;
        }

        private static bool HasLogo(StampProfile profile)
        {
            return profile != null
                && !string.IsNullOrWhiteSpace(profile.LogoPath)
                && File.Exists(profile.LogoPath);
        }

        private static void DrawLogoIfAvailable(PdfContentByte canvas, Rectangle stamp, StampProfile profile)
        {
            if (!HasLogo(profile))
            {
                return;
            }

            try
            {
                FileInfo file = new FileInfo(profile.LogoPath);
                if (file.Length > 1024 * 1024)
                {
                    return;
                }

                iTextSharp.text.Image logo = iTextSharp.text.Image.GetInstance(profile.LogoPath);
                float maxWidth = StampLayoutValidator.LogoWidth(profile);
                float maxHeight = Math.Min(stamp.Height - 12f, 38f * profile.LogoScalePercent / 100f);
                logo.ScaleToFit(maxWidth, maxHeight);
                logo.SetAbsolutePosition(stamp.Left + 6f, stamp.Top - 6f - logo.ScaledHeight);
                canvas.AddImage(logo);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to draw stamp logo", ex);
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

            string fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeui.ttf");
            return BaseFont.CreateFont(fallback, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
        }

        private static Rectangle BuildStampRectangle(Rectangle page, StampProfile profile)
        {
            return new SmartStampPlacementService().BuildRectangle(page, profile, profile.PositionMode);
        }

        private static string CreateOutputPath(string inputPath, string outputDirectory)
        {
            string fileName = Path.GetFileNameWithoutExtension(inputPath);
            string extension = Path.GetExtension(inputPath);
            string candidate = Path.Combine(outputDirectory, fileName + "-signed" + extension);
            int index = 2;

            while (File.Exists(candidate) || File.Exists(Path.ChangeExtension(candidate, ".sig")))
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

        private sealed class CadesExternalSignatureContainer : IExternalSignatureContainer
        {
            private readonly CadesComSigner _signer;
            private readonly AppCertificateInfo _certificate;

            public CadesExternalSignatureContainer(CadesComSigner signer, AppCertificateInfo certificate)
            {
                _signer = signer;
                _certificate = certificate;
            }

            public byte[] Sign(Stream data)
            {
                return _signer.SignDetached(data, _certificate);
            }

            public void ModifySigningDictionary(PdfDictionary signDic)
            {
                signDic.Put(PdfName.FILTER, PdfName.ADOBE_PPKLITE);
                signDic.Put(PdfName.SUBFILTER, new PdfName("ETSI.CAdES.detached"));
            }
        }
    }
}
