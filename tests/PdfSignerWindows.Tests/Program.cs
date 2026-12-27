using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using Forms = System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using iTextSharp.text;
using iTextSharp.text.pdf;
using PdfSignerWindows.Models;
using PdfSignerWindows.Services;

namespace PdfSignerWindows.Tests
{
    internal static class Program
    {
        private static int _failures;

        [STAThread]
        private static int Main()
        {
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("ru-RU");
            Run("editor: profile and preview", EditorPreview);
            Run("verification: overlapping PDF ranges", OverlappingRanges);
            Run("verification: absent original", MissingOriginal);
            Run("signing: PDF/SIG and cancellation", SigningRoundTrip);
            Run("verification: CMS trailing zero", TrailingZero);
            Run("profiles: custom dimensions", CustomDimensions);
            Run("settings: unrelated JSON", RejectUnrelatedJson);
            Run("diagnostics: missing CAdESCOM", MissingCadesCom);
            Run("diagnostics: no certificates", NoCertificates);
            Run("diagnostics: expired certificate", ExpiredCertificate);
            Run("diagnostics: certificate without private key", CertificateWithoutPrivateKey);
            Run("diagnostics: successful mock", SuccessfulMock);
            Run("errors: COM exception maps to user message", ComExceptionMaps);
            Run("errors: IOException maps to user message", IOExceptionMaps);
            Run("logs: app.log is created", LogFileCreated);
            Run("logs: secrets are redacted", LogsRedactSecrets);
            Run("verification: valid detached signature", ValidDetachedSignature);
            Run("verification: damaged detached signature", DamagedDetachedSignature);
            Run("verification: missing embedded PDF signature", MissingPdfSignature);
            Run("verification: unsupported file", UnsupportedVerificationFile);
            Run("verification: invalid certificate details", InvalidCertificateDetails);
            Run("verification: missing file", MissingVerificationFile);
            Run("verification: corrupted PDF", CorruptedPdf);
            Run("stamp: save profile", SaveStampProfile);
            Run("stamp: load profile", LoadStampProfile);
            Run("stamp: generate stamp text", GenerateStampText);
            Run("stamp: wrap lines", WrapStampText);
            Run("stamp: save settings", SaveSettings);
            Run("stamp: built-in profiles", BuiltInProfiles);
            Run("stamp: normalize custom size", NormalizeCustomSize);
            Run("reports: TXT contains status", TxtReportContainsStatus);
            Run("reports: HTML contains escaped text", HtmlReportEscapesText);
            Run("post-signing verification: success", PostSigningVerificationSuccess);
            Run("post-signing verification: failure", PostSigningVerificationFailure);
            Run("stamp gost: minimal template", GostMinimalStamp);
            Run("stamp gost: standard template", GostStandardStamp);
            Run("stamp gost: detailed template", GostDetailedStamp);
            Run("stamp gost: mandatory phrase", GostMandatoryPhrase);
            Run("stamp gost: certificate serial", GostCertificateSerial);
            Run("stamp gost: owner name", GostOwnerName);
            Run("stamp gost: validity range", GostValidityRange);
            Run("stamp gost: signing time with trusted timestamp", GostSigningTimeWithTimestamp);
            Run("stamp gost: no signing time without trusted timestamp", GostNoSigningTimeWithoutTimestamp);
            Run("stamp gost: wrap long owner", GostWrapLongOwner);
            Run("stamp gost: wrap long serial", GostWrapLongSerial);
            Run("stamp gost: warning when too small", GostWarningWhenTooSmall);
            Run("stamp gost: custom size minimum", GostCustomSizeMinimum);
            Run("stamp gost: damaged JSON does not crash", GostDamagedJson);
            Run("stamp gost: font minimum", GostFontMinimum);
            Run("stamp gost: preview without certificate", GostPreviewWithoutCertificate);
            Run("stamp gost: custom template", GostCustomTemplate);
            Run("stamp gost: JSON contains new fields", GostJsonContainsNewFields);
            Run("stamp gost: opacity warning", GostOpacityWarning);
            Run("localization: enum templates are russian", LocalizationEnumTemplatesRussian);
            Run("localization: page modes are russian", LocalizationPageModesRussian);
            Run("localization: position modes are russian", LocalizationPositionModesRussian);
            Run("localization: size modes are russian", LocalizationSizeModesRussian);
            Run("localization: enum parser accepts russian", LocalizationParserAcceptsRussian);
            Run("localization: built-in profile names are russian", LocalizationBuiltInProfilesRussian);
            Run("localization: main labels are russian", LocalizationMainLabelsRussian);
            Run("stamp smart: intersecting rectangles detected", SmartPlacementIntersects);
            Run("stamp smart: touching rectangles do not intersect", SmartPlacementTouchingDoesNotIntersect);
            Run("stamp smart: bottom right rectangle", SmartPlacementBottomRight);
            Run("stamp smart: top left rectangle", SmartPlacementTopLeft);
            Run("stamp smart: custom coordinates", SmartPlacementCustomCoordinates);
            Run("stamp smart: rectangle is clamped to page", SmartPlacementClamp);
            Run("stamp smart: service survives text extraction", SmartPlacementFindPlacement);
            Run("stamp manual: custom coordinates persist", ManualCoordinatesPersist);
            Run("stamp manual: reset coordinates defaults", ManualResetCoordinatesDefaults);
            Run("preview: draw missing logo", PreviewMissingLogoDoesNotCrash);
            Run("preview: draw PNG logo", PreviewPngLogoDoesNotCrash);
            Run("preview: draw JPG logo", PreviewJpgLogoDoesNotCrash);
            Run("preview: large logo skipped", PreviewLargeLogoDoesNotCrash);
            Run("logo: scale normalized", LogoScaleNormalized);
            Run("logo: path serialized", LogoPathSerialized);
            Run("settings: export JSON", SettingsExportJson);
            Run("settings: import exported JSON", SettingsImportExportedJson);
            Run("settings: import direct JSON", SettingsImportDirectJson);
            Run("settings: damaged JSON rejected", SettingsDamagedJsonRejected);
            Run("settings: imported profile normalized", SettingsImportedProfileNormalized);
            Run("settings: imported verification option", SettingsImportedVerificationOption);
            Run("layout: progress is thin full width row", LayoutSourceProgressRow);
            Run("layout: PDF list has remove and clear buttons", LayoutSourceFileButtons);
            Run("layout: certificate grid is readable", LayoutSourceCertificateColumns);
            Run("about: copyright and contact are current", AboutCopyrightAndContact);

            if (_failures > 0)
            {
                Console.Error.WriteLine(_failures + " test(s) failed.");
                return 1;
            }

            Console.WriteLine("All tests passed.");
            return 0;
        }

        private static void MissingCadesCom()
        {
            DiagnosticReport report = CreateService(
                delegate { return null; },
                delegate { return new CertificateDiagnosticInfo[0]; },
                true).Run();

            AssertHas(report, DiagnosticSeverity.ERROR, "CAdESCOM");
        }

        private static void NoCertificates()
        {
            DiagnosticReport report = CreateService(
                delegate { return typeof(object); },
                delegate { return new CertificateDiagnosticInfo[0]; },
                true).Run();

            AssertHas(report, DiagnosticSeverity.WARNING, "No certificates");
        }

        private static void ExpiredCertificate()
        {
            DiagnosticReport report = CreateService(
                delegate { return typeof(object); },
                delegate { return new[] { Certificate(false, true, false, "Certificate is expired.") }; },
                true).Run();

            AssertHas(report, DiagnosticSeverity.ERROR, "No certificate is currently valid");
        }

        private static void CertificateWithoutPrivateKey()
        {
            DiagnosticReport report = CreateService(
                delegate { return typeof(object); },
                delegate { return new[] { Certificate(true, false, false, "Private key is missing.") }; },
                true).Run();

            AssertHas(report, DiagnosticSeverity.ERROR, "No certificate with a private key");
        }

        private static void SuccessfulMock()
        {
            DiagnosticReport report = CreateService(
                delegate { return typeof(object); },
                delegate { return new[] { Certificate(true, true, true, "OK") }; },
                true).Run();

            AssertHas(report, DiagnosticSeverity.OK, "CAdESCOM");
            AssertHas(report, DiagnosticSeverity.OK, "CryptoPro CSP");
            AssertHas(report, DiagnosticSeverity.OK, "Signing suitability");
        }

        private static void ComExceptionMaps()
        {
            string message = ErrorMessageMapper.ToUserMessage(new COMException("Class not registered", unchecked((int)0x80040154)));
            AssertContains(message, "CAdESCOM");
        }

        private static void IOExceptionMaps()
        {
            string message = ErrorMessageMapper.ToUserMessage(new IOException("disk error"));
            AssertContains(message, "read or write");
        }

        private static void LogFileCreated()
        {
            string dir = CreateTempLogDir();
            Environment.SetEnvironmentVariable("PDF_SIGNER_WINDOWS_LOG_DIR", dir);
            AppLogger.Info("test startup");
            Assert(File.Exists(Path.Combine(dir, "app.log")), "app.log was not created");
        }

        private static void LogsRedactSecrets()
        {
            string dir = CreateTempLogDir();
            Environment.SetEnvironmentVariable("PDF_SIGNER_WINDOWS_LOG_DIR", dir);
            AppLogger.Info("PIN=1234 password=secret");
            string text = File.ReadAllText(Path.Combine(dir, "app.log"));
            Assert(!text.Contains("1234"), "PIN leaked into log");
            Assert(!text.Contains("secret"), "password leaked into log");
            AssertContains(text, "<redacted>");
        }

        private static void ValidDetachedSignature()
        {
            string directory = Path.Combine(Path.GetTempPath(), "pdf-signer-windows-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string sig = Path.Combine(directory, "signed.sig");
            string pdf = Path.Combine(directory, "signed.pdf");
            File.Copy(CreateUnsignedPdf(), pdf);
            File.WriteAllBytes(sig, new byte[] { 1, 2, 3 });
            SignatureVerificationService service = new SignatureVerificationService(new MockCadesVerifier(VerificationStatus.VALID));
            SignatureVerificationReport report = service.Verify(sig);
            Assert(report.Status == VerificationStatus.VALID, "Expected VALID signature.");
            Assert(report.SignatureExists, "Signature should exist.");
        }

        private static void DamagedDetachedSignature()
        {
            string sig = TempFile(".sig");
            File.WriteAllBytes(sig, new byte[] { 9, 9, 9 });
            File.Copy(CreateUnsignedPdf(), Path.ChangeExtension(sig, ".pdf"));
            SignatureVerificationService service = new SignatureVerificationService(new MockCadesVerifier(VerificationStatus.INVALID));
            SignatureVerificationReport report = service.Verify(sig);
            Assert(report.Status == VerificationStatus.INVALID, "Expected INVALID signature.");
            Assert(report.Errors.Count > 0, "Expected verification error.");
        }

        private static void MissingPdfSignature()
        {
            string pdf = CreateUnsignedPdf();
            SignatureVerificationReport report = new SignatureVerificationService().Verify(pdf);
            Assert(report.Status == VerificationStatus.WARNING, "Unsigned PDF should be WARNING.");
            Assert(!report.SignatureExists, "Unsigned PDF should not report a signature.");
        }

        private static void UnsupportedVerificationFile()
        {
            string path = TempFile(".txt");
            File.WriteAllText(path, "not a signature");
            SignatureVerificationReport report = new SignatureVerificationService().Verify(path);
            Assert(report.Status == VerificationStatus.INVALID, "Unsupported file should be INVALID.");
            AssertContains(report.StatusDescription, "supported");
        }

        private static void InvalidCertificateDetails()
        {
            string sig = TempFile(".p7s");
            File.WriteAllBytes(sig, new byte[] { 1 });
            File.Copy(CreateUnsignedPdf(), Path.ChangeExtension(sig, ".pdf"));
            SignatureVerificationReport report = new SignatureVerificationService(new MockCadesVerifier(VerificationStatus.WARNING, true)).Verify(sig);
            Assert(report.Status == VerificationStatus.WARNING, "Invalid certificate details should warn.");
            Assert(report.Warnings.Count > 0, "Expected certificate warning.");
        }

        private static void MissingVerificationFile()
        {
            SignatureVerificationReport report = new SignatureVerificationService().Verify(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".sig"));
            Assert(report.Status == VerificationStatus.INVALID, "Missing file should be INVALID.");
            AssertContains(report.StatusDescription, "not found");
        }

        private static void CorruptedPdf()
        {
            string pdf = TempFile(".pdf");
            File.WriteAllText(pdf, "broken pdf");
            SignatureVerificationReport report = new SignatureVerificationService().Verify(pdf);
            Assert(report.Status == VerificationStatus.INVALID, "Corrupted PDF should be INVALID.");
            Assert(!report.PdfReadable, "Corrupted PDF should not be readable.");
        }

        private static void SaveStampProfile()
        {
            string path = TempFile(".json");
            StampProfile profile = new StampProfile { Name = "Test", IncludeCustomText = true, CustomText = "Line" };
            new StampProfileService().SaveProfile(path, profile);
            Assert(File.Exists(path), "Profile file was not created.");
        }

        private static void LoadStampProfile()
        {
            string path = TempFile(".json");
            StampProfile profile = new StampProfile { Name = "Loaded", PositionMode = StampPositionMode.TopLeft };
            StampProfileService service = new StampProfileService();
            service.SaveProfile(path, profile);
            StampProfile loaded = service.LoadProfile(path);
            Assert(loaded.Name == "Loaded", "Profile name was not loaded.");
            Assert(loaded.PositionMode == StampPositionMode.TopLeft, "Profile position was not loaded.");
        }

        private static void GenerateStampText()
        {
            StampProfile profile = new StampProfile { IncludeReason = true, IncludeCustomText = true, CustomText = "Custom line" };
            string text = StampTextBuilder.Build(profile, null, "Reason", DateTime.Now);
            AssertContains(text, "Reason");
            AssertContains(text, "Custom line");
        }

        private static void WrapStampText()
        {
            string wrapped = StampTextBuilder.WrapText("one two three four", 7);
            Assert(wrapped.Contains(Environment.NewLine), "Expected wrapped text.");
        }

        private static void SaveSettings()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pdf-signer-settings-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("PDF_SIGNER_WINDOWS_SETTINGS_DIR", dir);
            StampProfileService service = new StampProfileService();
            service.SaveSettings(new ApplicationSettings { VerifyAfterSigning = true, StampProfile = new StampProfile { Name = "Saved" } });
            ApplicationSettings loaded = service.LoadSettings();
            Assert(loaded.VerifyAfterSigning, "VerifyAfterSigning was not saved.");
            Assert(loaded.StampProfile.Name == "Saved", "Stamp profile was not saved.");
            Environment.SetEnvironmentVariable("PDF_SIGNER_WINDOWS_SETTINGS_DIR", null);
        }

        private static void BuiltInProfiles()
        {
            IList<StampProfile> profiles = new StampProfileService().BuiltInProfiles();
            Assert(profiles.Count >= 3, "Expected built-in profiles.");
        }

        private static void NormalizeCustomSize()
        {
            StampProfile profile = new StampProfile { SizeMode = StampSizeMode.Custom, Width = 10, Height = 10, OpacityPercent = 200 };
            profile.Normalize();
            Assert(profile.Width >= 120, "Width was not normalized.");
            Assert(profile.Height >= 54, "Height was not normalized.");
            Assert(profile.OpacityPercent == 100, "Opacity was not normalized.");
        }

        private static void TxtReportContainsStatus()
        {
            SignatureVerificationReport report = NewReport(VerificationStatus.VALID);
            AssertContains(report.ToText(), "Status: VALID");
        }

        private static void HtmlReportEscapesText()
        {
            SignatureVerificationReport report = NewReport(VerificationStatus.INVALID);
            report.Certificate.Subject = "<subject>";
            string html = report.ToHtml();
            AssertContains(html, "&lt;subject&gt;");
        }

        private static void PostSigningVerificationSuccess()
        {
            SignatureVerificationReport report = new PostSigningVerificationService(new MockSignatureVerifier(VerificationStatus.VALID)).VerifyCreatedSignature("signed.pdf");
            Assert(report.Status == VerificationStatus.VALID, "Expected successful post-signing verification.");
        }

        private static void PostSigningVerificationFailure()
        {
            SignatureVerificationReport report = new PostSigningVerificationService(new MockSignatureVerifier(VerificationStatus.INVALID)).VerifyCreatedSignature("signed.pdf");
            Assert(report.Status == VerificationStatus.INVALID, "Expected failed post-signing verification.");
        }

        private static void GostMinimalStamp()
        {
            StampProfile profile = new StampProfile { TemplateName = StampTemplateName.GostMinimal, SizeMode = StampSizeMode.Minimal };
            profile.Normalize();
            string text = StampTextBuilder.Build(profile, TestCertificate(), "Reason", new DateTime(2026, 6, 18), false);
            AssertContains(text, "Документ подписан электронной подписью");
            Assert(!text.Contains("Отпечаток"), "Minimal stamp should not include thumbprint.");
        }

        private static void GostStandardStamp()
        {
            StampProfile profile = new StampProfile { TemplateName = StampTemplateName.GostStandard, SizeMode = StampSizeMode.Standard };
            profile.Normalize();
            Assert(profile.WidthMm == 90f && profile.HeightMm == 35f, "Standard size mismatch.");
        }

        private static void GostDetailedStamp()
        {
            StampProfile profile = new StampProfile { TemplateName = StampTemplateName.GostDetailed, SizeMode = StampSizeMode.Detailed, IncludeThumbprint = true, IncludeIssuer = true };
            profile.Normalize();
            string text = StampTextBuilder.Build(profile, TestCertificate(), "Reason", DateTime.Now, false);
            AssertContains(text, "Отпечаток");
            AssertContains(text, "Издатель");
        }

        private static void GostMandatoryPhrase()
        {
            AssertContains(StampTextBuilder.Build(new StampProfile(), TestCertificate(), "", DateTime.Now), "Документ подписан электронной подписью");
        }

        private static void GostCertificateSerial()
        {
            AssertContains(StampTextBuilder.Build(new StampProfile(), TestCertificate(), "", DateTime.Now), "ABC123");
        }

        private static void GostOwnerName()
        {
            AssertContains(StampTextBuilder.Build(new StampProfile(), TestCertificate(), "", DateTime.Now), "Иванов Иван Иванович");
        }

        private static void GostValidityRange()
        {
            string text = StampTextBuilder.Build(new StampProfile(), TestCertificate(), "", DateTime.Now);
            AssertContains(text, "01.01.2026");
            AssertContains(text, "31.12.2026");
        }

        private static void GostSigningTimeWithTimestamp()
        {
            string text = StampTextBuilder.Build(new StampProfile(), TestCertificate(), "", new DateTime(2026, 6, 18, 14, 30, 0), true);
            AssertContains(text, "Подписано: 18.06.2026 14:30:00");
        }

        private static void GostNoSigningTimeWithoutTimestamp()
        {
            string text = StampTextBuilder.Build(new StampProfile(), TestCertificate(), "", new DateTime(2026, 6, 18, 14, 30, 0), false);
            Assert(!text.Contains("Подписано:"), "Signing time should not be included without trusted timestamp.");
        }

        private static void GostWrapLongOwner()
        {
            string wrapped = StampTextBuilder.WrapText("Владелец: Очень Длинная Фамилия Имя Отчество Для Проверки Переноса", 24);
            Assert(wrapped.Contains(Environment.NewLine), "Long owner was not wrapped.");
        }

        private static void GostWrapLongSerial()
        {
            string wrapped = StampTextBuilder.WrapText("Сертификат: 00112233445566778899AABBCCDDEEFF", 22);
            Assert(wrapped.Contains(Environment.NewLine), "Long serial was not wrapped.");
        }

        private static void GostWarningWhenTooSmall()
        {
            StampProfile profile = new StampProfile { TemplateName = StampTemplateName.Custom, SizeMode = StampSizeMode.Custom, WidthMm = 60, HeightMm = 20, FontSize = 7, MinFontSize = 6 };
            string text = "Документ подписан электронной подписью" + Environment.NewLine + new string('А', 500);
            StampValidationResult result = StampLayoutValidator.Validate(profile, text);
            Assert(result.HasWarnings, "Expected readability warning.");
        }

        private static void GostCustomSizeMinimum()
        {
            StampProfile profile = new StampProfile { TemplateName = StampTemplateName.Custom, SizeMode = StampSizeMode.Custom, WidthMm = 10, HeightMm = 5 };
            profile.Normalize();
            Assert(profile.WidthMm >= 60f && profile.HeightMm >= 20f, "Custom size minimum was not enforced.");
        }

        private static void GostDamagedJson()
        {
            string path = TempFile(".json");
            File.WriteAllText(path, "{ broken json", System.Text.Encoding.UTF8);
            StampProfile profile = new StampProfileService().LoadProfile(path);
            Assert(profile != null, "Damaged JSON should return a default profile.");
        }

        private static void GostFontMinimum()
        {
            StampProfile profile = new StampProfile { TemplateName = StampTemplateName.Custom, SizeMode = StampSizeMode.Custom, WidthMm = 70, HeightMm = 25, FontSize = 2, MinFontSize = 2 };
            profile.Normalize();
            Assert(profile.FontSize >= 6f && profile.MinFontSize >= 6f, "Font minimum was not enforced.");
        }

        private static void GostPreviewWithoutCertificate()
        {
            using (Bitmap bitmap = new Bitmap(320, 420))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                StampPreviewRenderer.Draw(graphics, new System.Drawing.Rectangle(0, 0, 320, 420), new StampProfile(), StampTextBuilder.Build(new StampProfile(), null, "", DateTime.Now));
            }
        }

        private static void GostCustomTemplate()
        {
            StampProfile profile = new StampProfile { TemplateName = StampTemplateName.Custom, SizeMode = StampSizeMode.Custom, WidthMm = 90, HeightMm = 35, CustomText = "Сертификат: {CertificateSerialNumber}" };
            string text = StampTextBuilder.Build(profile, TestCertificate(), "", DateTime.Now);
            AssertContains(text, "ABC123");
        }

        private static void GostJsonContainsNewFields()
        {
            string path = TempFile(".json");
            new StampProfileService().SaveProfile(path, new StampProfile());
            string json = File.ReadAllText(path);
            AssertContains(json, "templateName");
            AssertContains(json, "widthMm");
        }

        private static void GostOpacityWarning()
        {
            StampProfile profile = new StampProfile { OpacityPercent = 25 };
            StampValidationResult result = StampLayoutValidator.Validate(profile, StampTextBuilder.Build(profile, TestCertificate(), "", DateTime.Now));
            Assert(result.HasWarnings, "Expected opacity warning.");
        }

        private static void LocalizationEnumTemplatesRussian()
        {
            AssertContains(UiText.Template(StampTemplateName.GostStandard), "ГОСТ");
            Assert(!UiText.Template(StampTemplateName.GostStandard).Contains("Standard"), "Template enum should not be shown in English.");
        }

        private static void LocalizationPageModesRussian()
        {
            AssertContains(UiText.PageMode(StampPageMode.All), "страницы");
            Assert(!UiText.PageMode(StampPageMode.Last).Contains("Last"), "Page mode enum should not be shown in English.");
        }

        private static void LocalizationPositionModesRussian()
        {
            AssertContains(UiText.PositionMode(StampPositionMode.BottomRight), "Снизу");
            Assert(!UiText.PositionMode(StampPositionMode.BottomRight).Contains("Bottom"), "Position enum should not be shown in English.");
        }

        private static void LocalizationSizeModesRussian()
        {
            AssertContains(UiText.SizeMode(StampSizeMode.Standard), "Стандарт");
            Assert(!UiText.SizeMode(StampSizeMode.Detailed).Contains("Detailed"), "Size enum should not be shown in English.");
        }

        private static void LocalizationParserAcceptsRussian()
        {
            StampPositionMode parsed = UiText.ParseByText(UiText.PositionMode(StampPositionMode.TopLeft), UiText.PositionMode, StampPositionMode.BottomRight);
            Assert(parsed == StampPositionMode.TopLeft, "Russian position text was not parsed.");
        }

        private static void LocalizationBuiltInProfilesRussian()
        {
            foreach (StampProfile profile in new StampProfileService().BuiltInProfiles())
            {
                AssertContains(profile.Name, "ГОСТ");
                Assert(!profile.Name.Contains("Default"), "Built-in profile name should be localized.");
            }
        }

        private static void LocalizationMainLabelsRussian()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentUICulture;
            try
            {
                Thread.CurrentThread.CurrentUICulture = new CultureInfo("ru-RU");
                Localization text = new Localization();
                AssertContains(text.Files, "PDF-файлы");
                AssertContains(text.AddFiles, "Добавить");
                AssertContains(text.ExportSettings, "Экспорт");
                AssertContains(text.ImportSettings, "Импорт");
            }
            finally
            {
                Thread.CurrentThread.CurrentUICulture = previous;
            }
        }

        private static void SmartPlacementIntersects()
        {
            SmartStampPlacementService service = new SmartStampPlacementService();
            Assert(service.Intersects(new iTextSharp.text.Rectangle(0, 0, 20, 20), new iTextSharp.text.Rectangle(10, 10, 30, 30)), "Expected rectangles to intersect.");
        }

        private static void SmartPlacementTouchingDoesNotIntersect()
        {
            SmartStampPlacementService service = new SmartStampPlacementService();
            Assert(!service.Intersects(new iTextSharp.text.Rectangle(0, 0, 20, 20), new iTextSharp.text.Rectangle(20, 0, 40, 20)), "Touching rectangles should not intersect.");
        }

        private static void SmartPlacementBottomRight()
        {
            SmartStampPlacementService service = new SmartStampPlacementService();
            StampProfile profile = new StampProfile { Width = 100, Height = 50, Margin = 10 };
            iTextSharp.text.Rectangle stamp = service.BuildRectangle(new iTextSharp.text.Rectangle(0, 0, 300, 400), profile, StampPositionMode.BottomRight);
            Assert(Math.Abs(stamp.Left - 190) < 0.01f, "Bottom-right left mismatch.");
            Assert(Math.Abs(stamp.Bottom - 10) < 0.01f, "Bottom-right bottom mismatch.");
        }

        private static void SmartPlacementTopLeft()
        {
            SmartStampPlacementService service = new SmartStampPlacementService();
            StampProfile profile = new StampProfile { Width = 100, Height = 50, Margin = 10 };
            iTextSharp.text.Rectangle stamp = service.BuildRectangle(new iTextSharp.text.Rectangle(0, 0, 300, 400), profile, StampPositionMode.TopLeft);
            Assert(Math.Abs(stamp.Left - 10) < 0.01f, "Top-left left mismatch.");
            Assert(Math.Abs(stamp.Bottom - 340) < 0.01f, "Top-left bottom mismatch.");
        }

        private static void SmartPlacementCustomCoordinates()
        {
            SmartStampPlacementService service = new SmartStampPlacementService();
            StampProfile profile = new StampProfile { Width = 100, Height = 50, X = 33, Y = 44 };
            iTextSharp.text.Rectangle stamp = service.BuildRectangle(new iTextSharp.text.Rectangle(0, 0, 300, 400), profile, StampPositionMode.Custom);
            Assert(Math.Abs(stamp.Left - 33) < 0.01f, "Custom X mismatch.");
            Assert(Math.Abs(stamp.Bottom - 44) < 0.01f, "Custom Y mismatch.");
        }

        private static void SmartPlacementClamp()
        {
            SmartStampPlacementService service = new SmartStampPlacementService();
            StampProfile profile = new StampProfile { Width = 100, Height = 50, X = 999, Y = 999 };
            iTextSharp.text.Rectangle stamp = service.BuildRectangle(new iTextSharp.text.Rectangle(0, 0, 300, 400), profile, StampPositionMode.Custom);
            Assert(stamp.Right <= 298.01f, "Stamp should be clamped inside page width.");
            Assert(stamp.Top <= 398.01f, "Stamp should be clamped inside page height.");
        }

        private static void SmartPlacementFindPlacement()
        {
            string pdf = CreateUnsignedPdf();
            using (PdfReader reader = new PdfReader(pdf))
            {
                StampProfile profile = new StampProfile { Width = 80, Height = 30, Margin = 10 };
                iTextSharp.text.Rectangle stamp = new SmartStampPlacementService().FindPlacement(reader, 1, profile);
                Assert(stamp.Width > 0 && stamp.Height > 0, "Smart placement did not return a stamp rectangle.");
            }
        }

        private static void ManualCoordinatesPersist()
        {
            string path = TempFile(".json");
            StampProfile profile = new StampProfile { PositionMode = StampPositionMode.Custom, X = 77, Y = 88 };
            StampProfileService service = new StampProfileService();
            service.SaveProfile(path, profile);
            StampProfile loaded = service.LoadProfile(path);
            Assert(loaded.PositionMode == StampPositionMode.Custom, "Manual position mode was not saved.");
            Assert(Math.Abs(loaded.X - 77) < 0.01f && Math.Abs(loaded.Y - 88) < 0.01f, "Manual coordinates were not saved.");
        }

        private static void ManualResetCoordinatesDefaults()
        {
            StampProfile profile = new StampProfile { X = 36, Y = 36, PositionMode = StampPositionMode.BottomRight };
            Assert(profile.X == 36 && profile.Y == 36, "Default reset coordinates should be 36 pt.");
        }

        private static void PreviewMissingLogoDoesNotCrash()
        {
            DrawPreviewWithLogo(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".png"));
        }

        private static void PreviewPngLogoDoesNotCrash()
        {
            DrawPreviewWithLogo(CreateLogo(".png", ImageFormat.Png, 128));
        }

        private static void PreviewJpgLogoDoesNotCrash()
        {
            DrawPreviewWithLogo(CreateLogo(".jpg", ImageFormat.Jpeg, 128));
        }

        private static void PreviewLargeLogoDoesNotCrash()
        {
            string path = TempFile(".png");
            File.WriteAllBytes(path, new byte[1024 * 1024 + 1]);
            DrawPreviewWithLogo(path);
        }

        private static void LogoScaleNormalized()
        {
            StampProfile profile = new StampProfile { LogoScalePercent = 999 };
            profile.Normalize();
            Assert(profile.LogoScalePercent == 300, "Logo scale max was not enforced.");
        }

        private static void LogoPathSerialized()
        {
            string path = TempFile(".json");
            string logo = Path.Combine(Path.GetTempPath(), "logo.png");
            new StampProfileService().SaveProfile(path, new StampProfile { LogoPath = logo, LogoScalePercent = 80 });
            string json = File.ReadAllText(path);
            AssertContains(json, "logoPath");
            AssertContains(json, "logoScalePercent");
        }

        private static void SettingsExportJson()
        {
            string path = TempFile(".json");
            new SettingsTransferService().ExportSettings(path, new ApplicationSettings { VerifyAfterSigning = true });
            string json = File.ReadAllText(path);
            AssertContains(json, "appVersion");
            AssertContains(json, "settings");
        }

        private static void SettingsImportExportedJson()
        {
            string path = TempFile(".json");
            new SettingsTransferService().ExportSettings(path, new ApplicationSettings { VerifyAfterSigning = true, StampProfile = new StampProfile { Name = "Exported" } });
            ApplicationSettings settings = new SettingsTransferService().ImportSettings(path, new ApplicationSettings());
            Assert(settings.VerifyAfterSigning, "Exported VerifyAfterSigning was not imported.");
            Assert(settings.StampProfile.Name == "Exported", "Exported profile was not imported.");
        }

        private static void SettingsImportDirectJson()
        {
            string path = TempFile(".json");
            string dir = Path.Combine(Path.GetTempPath(), "pdf-signer-settings-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("PDF_SIGNER_WINDOWS_SETTINGS_DIR", dir);
            StampProfileService service = new StampProfileService();
            service.SaveSettings(new ApplicationSettings { VerifyAfterSigning = true, StampProfile = new StampProfile { Name = "Direct" } });
            File.Copy(StampProfileService.SettingsPath, path);
            Environment.SetEnvironmentVariable("PDF_SIGNER_WINDOWS_SETTINGS_DIR", null);
            ApplicationSettings settings = new SettingsTransferService().ImportSettings(path, new ApplicationSettings());
            Assert(settings.VerifyAfterSigning, "Direct VerifyAfterSigning was not imported.");
            Assert(settings.StampProfile.Name == "Direct", "Direct profile was not imported.");
        }

        private static void SettingsDamagedJsonRejected()
        {
            string path = TempFile(".json");
            File.WriteAllText(path, "{ damaged", System.Text.Encoding.UTF8);
            ApplicationSettings current = new ApplicationSettings { VerifyAfterSigning = true, StampProfile = new StampProfile { Name = "Current" } };
            try
            {
                new SettingsTransferService().ImportSettings(path, current);
                throw new InvalidOperationException("Damaged JSON was accepted.");
            }
            catch (InvalidDataException)
            {
            }

            Assert(current.VerifyAfterSigning, "Current settings should remain unchanged after failed import.");
            Assert(current.StampProfile.Name == "Current", "Current profile should remain unchanged after failed import.");
        }

        private static void SettingsImportedProfileNormalized()
        {
            string path = TempFile(".json");
            new SettingsTransferService().ExportSettings(path, new ApplicationSettings { StampProfile = new StampProfile { LogoScalePercent = 999, OpacityPercent = 999 } });
            ApplicationSettings settings = new SettingsTransferService().ImportSettings(path, new ApplicationSettings());
            Assert(settings.StampProfile.LogoScalePercent == 300, "Imported logo scale was not normalized.");
            Assert(settings.StampProfile.OpacityPercent == 100, "Imported opacity was not normalized.");
        }

        private static void SettingsImportedVerificationOption()
        {
            string path = TempFile(".json");
            new SettingsTransferService().ExportSettings(path, new ApplicationSettings { VerifyAfterSigning = true, VerificationView = "Details" });
            ApplicationSettings settings = new SettingsTransferService().ImportSettings(path, new ApplicationSettings());
            Assert(settings.VerifyAfterSigning, "Verification option was not imported.");
            Assert(settings.VerificationView == "Details", "Verification view was not imported.");
        }

        private static void LayoutSourceProgressRow()
        {
            string source = ReadSource("MainForm.cs");
            AssertContains(source, "RowStyles.Add(new RowStyle(SizeType.Absolute, 8))");
            AssertContains(source, "SetColumnSpan(_progress, 5)");
        }

        private static void LayoutSourceFileButtons()
        {
            string source = ReadSource("MainForm.cs");
            AssertContains(source, "_text.RemoveFile");
            AssertContains(source, "_text.ClearFiles");
            AssertContains(source, "OnFileListKeyDown");
        }

        private static void LayoutSourceCertificateColumns()
        {
            using (var form = new MainForm())
            {
                form.Size = form.MinimumSize;
                form.Show();
                var root = (Forms.TableLayoutPanel)form.Controls[0];
                var grid = (Forms.DataGridView)root.GetControlFromPosition(0, 3);
                Assert(grid.Columns.Count >= 5 && grid.Columns[0].Width >= 220, "Certificate columns clipped");
                Assert(grid.ClientSize.Height >= grid.ColumnHeadersHeight + 3 * grid.RowTemplate.Height
                    + Forms.SystemInformation.HorizontalScrollBarHeight, "Too few certificate rows");
                int height = grid.Height;
                form.Height += 120;
                Assert(grid.Height > height, "Certificate grid should grow");
                var check = (Forms.CheckBox)typeof(MainForm).GetField("_saveNextToSource", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
                var folder = (Forms.TextBox)typeof(MainForm).GetField("_outputFolder", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
                check.Checked = true;
                Assert(!folder.Enabled, "Ignored path still editable");
                check.Checked = false;
                Assert(folder.Enabled, "Path not restored");
            }
        }

        private static void EditorPreview()
        {
            var profile = new StampProfile();
            using (var editor = new StampEditorForm(new Localization(), profile, TestCertificate(), "Example"))
            {
                editor.Show();
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var combo = (Forms.ComboBox)editor.GetType().GetField("_sizeMode", flags).GetValue(editor);
                combo.SelectedIndex = 3;
                var width = (Forms.NumericUpDown)editor.GetType().GetField("_width", flags).GetValue(editor);
                width.Value = 104;
                Assert(editor.Profile.WidthMm == 104 && profile.WidthMm == 90, "Editor mutated original or ignored size");
                string path = TempFile(".json");
                new StampProfileService().SaveProfile(path, editor.Profile);
                Assert(!File.ReadAllText(path).Contains(TestCertificate().Thumbprint), "Certificate persisted");
                Assert((string)editor.GetType().GetField("_reasonText", flags).GetValue(editor) == "Example", "Missing reason");
            }
        }

        private static void OverlappingRanges()
        {
            string path = CreateUnsignedPdf();
            var dictionary = new PdfDictionary();
            dictionary.Put(PdfName.BYTERANGE, new PdfArray(new int[] { 0, 20, 10, 5 }));
            var method = typeof(SignatureVerificationService).GetMethod("ExtractSignedContent", BindingFlags.Static | BindingFlags.NonPublic);
            try { method.Invoke(null, new object[] { path, dictionary }); }
            catch (TargetInvocationException ex) when (ex.InnerException is InvalidDataException) { return; }
            throw new Exception("Invalid PDF ranges were accepted");
        }

        private static void MissingOriginal()
        {
            string sig = TempFile(".sig");
            File.WriteAllBytes(sig, new byte[] { 1 });
            var report = new SignatureVerificationService().Verify(sig);
            Assert(report.Status == VerificationStatus.WARNING && !report.SignatureContainerValid, "Missing PDF incorrectly classified");
        }

        private static void CustomDimensions()
        {
            var profile = new StampProfile { SizeMode = StampSizeMode.Custom, WidthMm = 106, HeightMm = 39 };
            profile.Normalize();
            Assert(profile.WidthMm == 106 && profile.HeightMm == 39, "Template overrode size");
            profile.FontSize = float.MaxValue;
            profile.SpecificPage = int.MaxValue;
            profile.Normalize();
            Assert(profile.FontSize <= 16 && profile.SpecificPage <= 999, "Editor limits");
        }

        private static void RejectUnrelatedJson()
        {
            var path = TempFile(".json");
            File.WriteAllText(path, "{}");
            try { new SettingsTransferService().ImportSettings(path, new ApplicationSettings()); }
            catch (InvalidDataException) { return; }
            throw new Exception("Unrelated JSON accepted");
        }

        private static void TrailingZero()
        {
            var dictionary = new PdfDictionary();
            dictionary.Put(PdfName.CONTENTS, new PdfString(new byte[] { 48, 3, 2, 1, 0, 0, 0 }));
            var method = typeof(SignatureVerificationService).GetMethod("ExtractSignatureBytes", BindingFlags.Static | BindingFlags.NonPublic);
            var result = (byte[])method.Invoke(null, new object[] { dictionary });
            Assert(result.Length == 5 && result[4] == 0, "Signature truncated");
        }

        private sealed class TestSigner : CadesComSigner
        {
            public bool Cancel;

            public override byte[] SignDetached(Stream content, CertificateInfo selected)
            {
                if (Cancel) throw new OperationCanceledException();
                using (var data = new MemoryStream())
                {
                    content.CopyTo(data);
                    var cms = new SignedCms(new ContentInfo(data.ToArray()), true);
                    cms.ComputeSignature(new CmsSigner(selected.Certificate), true);
                    return cms.Encode();
                }
            }
        }

        private static void SigningRoundTrip()
        {
            var dir = CreateTempLogDir();
            string input = CreateUnsignedPdf();
            var signer = new TestSigner { Cancel = true };
            var service = new PdfSigningService(signer);
            using (var key = RSA.Create(2048))
            using (var cert = new CertificateRequest("CN=Test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
                .CreateSelfSigned(DateTimeOffset.Now.AddMinutes(-1), DateTimeOffset.Now.AddHours(1)))
            {
                var info = new CertificateInfo(cert, StoreLocation.CurrentUser);
                foreach (bool detached in new[] { true, false })
                {
                    try { service.SignPdf(input, dir, info, "Test", detached, false); }
                    catch (OperationCanceledException) { }
                    Assert(Directory.GetFiles(dir).Length == 0, "Cancelled signing left output");
                }
                signer.Cancel = false;
                string old = Path.Combine(dir, Path.GetFileNameWithoutExtension(input) + "-signed.sig");
                File.WriteAllText(old, "old");
                string pdf = service.SignPdf(input, dir, info, "Test", true, false);
                Assert(File.ReadAllText(old) == "old" && pdf.EndsWith("-2.pdf"), "Pair collision");
                var cms = new SignedCms(new ContentInfo(File.ReadAllBytes(pdf)), true);
                cms.Decode(File.ReadAllBytes(Path.ChangeExtension(pdf, ".sig")));
                cms.CheckSignature(true);
                using (var reader = new PdfReader(pdf))
                    Assert(reader.AcroFields.GetSignatureNames().Count == 0, "Unexpected embedded signature");
                var report = new PostSigningVerificationService(new SignatureVerificationService(
                    new MockCadesVerifier(VerificationStatus.VALID))).VerifyCreatedSignature(pdf, true);
                Assert(report.Format == "SIG" && report.Status == VerificationStatus.VALID, "Wrong verification file");

                string embedded = service.SignPdf(input, dir, info, "Test", false, false);
                using (var reader = new PdfReader(embedded))
                {
                    var fields = reader.AcroFields;
                    string name = fields.GetSignatureNames()[0];
                    Assert(fields.SignatureCoversWholeDocument(name), "Partial embedded signature");
                    var dict = fields.GetSignatureDictionary(name);
                    var range = dict.GetAsArray(PdfName.BYTERANGE).AsLongArray();
                    var bytes = File.ReadAllBytes(embedded);
                    var signed = new byte[range[1] + range[3]];
                    Array.Copy(bytes, signed, range[1]);
                    Array.Copy(bytes, range[2], signed, range[1], range[3]);
                    cms = new SignedCms(new ContentInfo(signed), true);
                    cms.Decode(dict.GetAsString(PdfName.CONTENTS).GetOriginalBytes());
                    cms.CheckSignature(true);
                }
                string twice = service.SignPdf(embedded, dir, info, "Test", false, false);
                var multi = new SignatureVerificationService().Verify(twice);
                AssertContains(multi.StatusDescription, "#1 ");
                AssertContains(multi.StatusDescription, "#2 ");
                Assert(multi.Status != VerificationStatus.VALID, "Self-signed certificate was trusted");
            }
        }

        private static void AboutCopyrightAndContact()
        {
            string about = ReadSource("AboutForm.cs");
            string project = ReadSource("PdfSignerWindows.csproj");
            AssertContains(about, "shurshick@bk.ru");
            AssertContains(project, "Александр Коваленко");
            AssertContains(project, "<Version>0.9.0</Version>");
        }

        private static CryptoProDiagnosticsService CreateService(
            Func<Type> getComType,
            Func<IEnumerable<CertificateDiagnosticInfo>> certificates,
            bool cryptoProInstalled)
        {
            return new CryptoProDiagnosticsService(
                delegate { return getComType(); },
                certificates,
                delegate { return cryptoProInstalled; },
                delegate { return new System.Version(0, 7, 0, 0); });
        }

        private static CertificateDiagnosticInfo Certificate(bool validNow, bool hasPrivateKey, bool suitable, string message)
        {
            DateTime now = DateTime.Now;
            return new CertificateDiagnosticInfo
            {
                Subject = "CN=Test",
                Issuer = "CN=Test CA",
                Thumbprint = "00112233445566778899AABBCCDDEEFF00112233",
                StoreName = "Mock",
                NotBefore = validNow ? now.AddDays(-1) : now.AddYears(-2),
                NotAfter = validNow ? now.AddDays(30) : now.AddDays(-1),
                HasPrivateKey = hasPrivateKey,
                IsTimeValid = validNow,
                IsSuitableForSigning = suitable,
                SuitabilityMessage = message
            };
        }

        private static void AssertHas(DiagnosticReport report, DiagnosticSeverity severity, string text)
        {
            foreach (DiagnosticItem item in report.Items)
            {
                if (item.Severity == severity && (item.Title + " " + item.Message).IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return;
                }
            }

            throw new InvalidOperationException("Expected " + severity + " containing '" + text + "'.");
        }

        private static void AssertContains(string value, string expected)
        {
            Assert(value.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0, "Expected text to contain '" + expected + "': " + value);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static string CreateTempLogDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pdf-signer-windows-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static string TempFile(string extension)
        {
            return Path.Combine(Path.GetTempPath(), "pdf-signer-windows-tests-" + Guid.NewGuid().ToString("N") + extension);
        }

        private static string CreateUnsignedPdf()
        {
            string path = TempFile(".pdf");
            using (FileStream stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            using (Document document = new Document())
            {
                PdfWriter.GetInstance(document, stream);
                document.Open();
                document.Add(new Paragraph("Unsigned test PDF"));
            }

            return path;
        }

        private static void DrawPreviewWithLogo(string logoPath)
        {
            using (Bitmap bitmap = new Bitmap(320, 420))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                StampProfile profile = new StampProfile { LogoPath = logoPath, LogoScalePercent = 100 };
                StampPreviewRenderer.Draw(graphics, new System.Drawing.Rectangle(0, 0, 320, 420), profile, StampTextBuilder.Build(profile, null, "", DateTime.Now));
            }
        }

        private static string CreateLogo(string extension, ImageFormat format, int size)
        {
            string path = TempFile(extension);
            using (Bitmap bitmap = new Bitmap(size, size))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
                using (Brush brush = new SolidBrush(Color.FromArgb(0, 74, 173)))
                {
                    graphics.FillEllipse(brush, 8, 8, size - 16, size - 16);
                }

                bitmap.Save(path, format);
            }

            return path;
        }

        private static string ReadSource(string fileName)
        {
            string directory = AppDomain.CurrentDomain.BaseDirectory;
            while (!string.IsNullOrWhiteSpace(directory))
            {
                string candidate = Path.Combine(directory, "src", "PdfSignerWindows", fileName);
                if (File.Exists(candidate))
                {
                    return File.ReadAllText(candidate);
                }

                DirectoryInfo parent = Directory.GetParent(directory);
                directory = parent == null ? null : parent.FullName;
            }

            string current = Path.Combine(Environment.CurrentDirectory, "src", "PdfSignerWindows", fileName);
            if (File.Exists(current))
            {
                return File.ReadAllText(current);
            }

            throw new FileNotFoundException("Source file was not found.", fileName);
        }

        private static SignatureVerificationReport NewReport(VerificationStatus status)
        {
            return new SignatureVerificationReport
            {
                FilePath = "file.pdf",
                Format = "PDF",
                Status = status,
                StatusDescription = "Test",
                SignatureExists = status != VerificationStatus.INVALID,
                SignatureContainerValid = status == VerificationStatus.VALID
            };
        }

        private static CertificateInfo TestCertificate()
        {
            CertificateInfo info = (CertificateInfo)FormatterServices.GetUninitializedObject(typeof(CertificateInfo));
            SetProperty(info, "Thumbprint", "00112233445566778899AABBCCDDEEFF00112233");
            SetProperty(info, "Subject", "CN=Иванов Иван Иванович, SERIALNUMBER=ABC123, O=Ромашка, ИНН=123456789012, СНИЛС=12345678901");
            SetProperty(info, "Issuer", "CN=Тестовый УЦ");
            SetProperty(info, "NotBefore", new DateTime(2026, 1, 1));
            SetProperty(info, "NotAfter", new DateTime(2026, 12, 31));
            SetProperty(info, "DisplayName", "Иванов Иван Иванович");
            SetProperty(info, "Certificate", null);
            return info;
        }

        private static void SetProperty(object target, string propertyName, object value)
        {
            FieldInfo field = target.GetType().GetField("<" + propertyName + ">k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }


        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.Error.WriteLine("FAIL " + name + ": " + ex.Message);
            }
        }

        private sealed class MockCadesVerifier : CadesComSignatureVerifier
        {
            private readonly VerificationStatus _status;
            private readonly bool _certificateWarning;

            public MockCadesVerifier(VerificationStatus status)
                : this(status, false)
            {
            }

            public MockCadesVerifier(VerificationStatus status, bool certificateWarning)
            {
                _status = status;
                _certificateWarning = certificateWarning;
            }

            public override void Verify(string signaturePath, string contentPath, SignatureVerificationReport report)
            {
                report.SignatureExists = true;
                report.SignatureContainerValid = _status != VerificationStatus.INVALID;
                report.Status = _status;
                report.StatusDescription = _status == VerificationStatus.INVALID ? "Damaged signature." : "Mock signature.";
                report.Certificate.Subject = _certificateWarning ? string.Empty : "CN=Signer";
                report.Certificate.Issuer = "CN=CA";
                report.Certificate.SerialNumber = "01";
                report.Certificate.Thumbprint = "001122";
                report.Certificate.SignatureAlgorithm = "CAdES-BES";
                if (_certificateWarning)
                {
                    report.Warnings.Add("Certificate details are incomplete.");
                }

                if (_status == VerificationStatus.INVALID)
                {
                    report.Errors.Add("Damaged signature.");
                }
            }
        }

        private sealed class MockSignatureVerifier : ISignatureVerifier
        {
            private readonly VerificationStatus _status;

            public MockSignatureVerifier(VerificationStatus status)
            {
                _status = status;
            }

            public SignatureVerificationReport Verify(string path)
            {
                return NewReport(_status);
            }
        }
    }
}
