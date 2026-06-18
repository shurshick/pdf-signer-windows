using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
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

        private static CryptoProDiagnosticsService CreateService(
            Func<Type> getComType,
            Func<IEnumerable<CertificateDiagnosticInfo>> certificates,
            bool cryptoProInstalled)
        {
            return new CryptoProDiagnosticsService(
                delegate { return getComType(); },
                certificates,
                delegate { return cryptoProInstalled; },
                delegate { return new Version(0, 5, 0, 0); });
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
    }
}
