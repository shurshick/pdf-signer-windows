using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Security.Cryptography.X509Certificates;
using iTextSharp.text;
using iTextSharp.text.pdf;
using PdfSignerWindows.Models;
using PdfSignerWindows.Services;

namespace PdfSignerWindows.Tests
{
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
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
