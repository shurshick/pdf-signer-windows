using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Win32;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public sealed class CryptoProDiagnosticsService
    {
        private readonly Func<string, Type> _getComType;
        private readonly Func<IEnumerable<CertificateDiagnosticInfo>> _loadCertificateInfos;
        private readonly Func<bool> _isCryptoProInstalled;
        private readonly Func<Version> _getVersion;

        public CryptoProDiagnosticsService()
            : this(
                ProbeComType,
                LoadCertificateInfosFromStores,
                DetectCryptoProInstalled,
                delegate { return new UpdateService().GetCurrentVersion(); })
        {
        }

        public CryptoProDiagnosticsService(
            Func<string, Type> getComType,
            Func<IEnumerable<CertificateDiagnosticInfo>> loadCertificateInfos,
            Func<bool> isCryptoProInstalled,
            Func<Version> getVersion)
        {
            _getComType = getComType;
            _loadCertificateInfos = loadCertificateInfos;
            _isCryptoProInstalled = isCryptoProInstalled;
            _getVersion = getVersion;
        }

        public DiagnosticReport Run()
        {
            AppLogger.Info("Diagnostics started");

            DiagnosticReport report = new DiagnosticReport();
            Version version = _getVersion();
            report.AppVersion = version.Major + "." + version.Minor + "." + version.Build;
            report.GeneratedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            CheckCadesCom(report);
            CheckCryptoPro(report);
            CheckCertificates(report);

            return report;
        }

        public string FormatReport(DiagnosticReport report)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("PDF Signer Windows diagnostics");
            builder.AppendLine("Version: " + report.AppVersion);
            builder.AppendLine("Generated: " + report.GeneratedAt);
            builder.AppendLine();
            builder.AppendLine("Checks:");

            foreach (DiagnosticItem item in report.Items)
            {
                builder.AppendLine("[" + item.Severity + "] " + item.Title + " - " + item.Message);
            }

            builder.AppendLine();
            builder.AppendLine("Certificates:");
            if (report.Certificates.Count == 0)
            {
                builder.AppendLine("No certificates found.");
            }
            else
            {
                foreach (CertificateDiagnosticInfo certificate in report.Certificates)
                {
                    builder.AppendLine("- " + Safe(certificate.Subject));
                    builder.AppendLine("  Store: " + Safe(certificate.StoreName));
                    builder.AppendLine("  Issuer: " + Safe(certificate.Issuer));
                    builder.AppendLine("  Thumbprint: " + ShortThumbprint(certificate.Thumbprint));
                    builder.AppendLine("  Valid: " + certificate.NotBefore.ToString("yyyy-MM-dd") + " .. " + certificate.NotAfter.ToString("yyyy-MM-dd"));
                    builder.AppendLine("  Has private key: " + certificate.HasPrivateKey);
                    builder.AppendLine("  Suitable for signing: " + certificate.IsSuitableForSigning + " (" + Safe(certificate.SuitabilityMessage) + ")");
                }
            }

            return AppLogger.Sanitize(builder.ToString());
        }

        private static Type ProbeComType(string progId)
        {
            Type type = Type.GetTypeFromProgID(progId);
            if (type == null) return null;
            object instance = Activator.CreateInstance(type);
            if (System.Runtime.InteropServices.Marshal.IsComObject(instance))
                System.Runtime.InteropServices.Marshal.ReleaseComObject(instance);
            return type;
        }

        private void CheckCadesCom(DiagnosticReport report)
        {
            string[] progIds = new[] { "CAdESCOM.CadesSignedData", "CAdESCOM.CPSigner", "CAdESCOM.Store" };
            List<string> missing = new List<string>();

            foreach (string progId in progIds)
            {
                try
                {
                    if (_getComType(progId) == null)
                    {
                        missing.Add(progId);
                    }
                }
                catch (Exception ex)
                {
                    missing.Add(progId + " (" + ex.Message + ")");
                }
            }

            if (missing.Count == 0)
            {
                report.Items.Add(new DiagnosticItem(DiagnosticSeverity.OK, "CAdESCOM COM objects", "Required CAdESCOM COM objects are registered."));
            }
            else
            {
                report.Items.Add(new DiagnosticItem(DiagnosticSeverity.ERROR, "CAdESCOM COM objects", "Missing or unavailable: " + string.Join(", ", missing.ToArray()) + ". Install or repair CryptoPro CAdESCOM."));
            }
        }

        private void CheckCryptoPro(DiagnosticReport report)
        {
            bool installed = false;
            try
            {
                installed = _isCryptoProInstalled();
            }
            catch (Exception ex)
            {
                report.Items.Add(new DiagnosticItem(DiagnosticSeverity.WARNING, "CryptoPro CSP", "Could not complete CryptoPro detection: " + ex.Message));
                return;
            }

            report.Items.Add(installed
                ? new DiagnosticItem(DiagnosticSeverity.OK, "CryptoPro CSP", "CryptoPro CSP traces were found in registry or common installation paths.")
                : new DiagnosticItem(DiagnosticSeverity.ERROR, "CryptoPro CSP", "CryptoPro CSP was not detected. Install CryptoPro CSP before signing."));
        }

        private void CheckCertificates(DiagnosticReport report)
        {
            List<CertificateDiagnosticInfo> certificates = new List<CertificateDiagnosticInfo>();
            try
            {
                certificates.AddRange(_loadCertificateInfos());
            }
            catch (Exception ex)
            {
                report.Items.Add(new DiagnosticItem(DiagnosticSeverity.ERROR, "Certificate store", "Could not read certificate stores: " + ex.Message));
                return;
            }

            if (certificates.Count == 0)
            {
                report.Items.Add(new DiagnosticItem(DiagnosticSeverity.WARNING, "User certificates", "No certificates were found in CurrentUser or LocalMachine personal stores."));
                return;
            }

            report.Items.Add(new DiagnosticItem(DiagnosticSeverity.OK, "User certificates", "Found " + certificates.Count + " certificate(s) in personal stores."));

            int withPrivateKey = 0;
            int validNow = 0;
            int suitable = 0;

            foreach (CertificateDiagnosticInfo info in certificates)
            {
                report.Certificates.Add(info);

                if (info.HasPrivateKey)
                {
                    withPrivateKey++;
                }

                if (info.IsTimeValid)
                {
                    validNow++;
                }

                if (info.IsSuitableForSigning)
                {
                    suitable++;
                }
            }

            report.Items.Add(withPrivateKey > 0
                ? new DiagnosticItem(DiagnosticSeverity.OK, "Private keys", withPrivateKey + " certificate(s) report an accessible private key.")
                : new DiagnosticItem(DiagnosticSeverity.ERROR, "Private keys", "No certificate with a private key was found."));

            report.Items.Add(validNow > 0
                ? new DiagnosticItem(DiagnosticSeverity.OK, "Certificate validity", validNow + " certificate(s) are currently valid by date.")
                : new DiagnosticItem(DiagnosticSeverity.ERROR, "Certificate validity", "No certificate is currently valid by date."));

            report.Items.Add(suitable > 0
                ? new DiagnosticItem(DiagnosticSeverity.OK, "Signing suitability", suitable + " certificate(s) look suitable for signing.")
                : new DiagnosticItem(DiagnosticSeverity.ERROR, "Signing suitability", "No certificate looks suitable for signing. Check private key, validity dates, and key usage."));
        }

        private static IEnumerable<CertificateDiagnosticInfo> LoadCertificateInfosFromStores()
        {
            List<CertificateDiagnosticInfo> result = new List<CertificateDiagnosticInfo>();
            foreach (X509Certificate2 certificate in LoadCertificatesFromStores())
            {
                using (certificate)
                {
                    try { result.Add(BuildCertificateInfo(certificate)); }
                    catch (CryptographicException ex) { AppLogger.Error("Certificate unavailable", ex); }
                }
            }

            return result;
        }

        private static CertificateDiagnosticInfo BuildCertificateInfo(X509Certificate2 certificate)
        {
            DateTime now = DateTime.Now;
            CertificateDiagnosticInfo info = new CertificateDiagnosticInfo();
            info.Subject = certificate.Subject;
            info.Issuer = certificate.Issuer;
            info.Thumbprint = certificate.Thumbprint;
            info.NotBefore = certificate.NotBefore;
            info.NotAfter = certificate.NotAfter;
            info.HasPrivateKey = certificate.HasPrivateKey;
            info.IsTimeValid = certificate.NotBefore <= now && certificate.NotAfter >= now;
            info.StoreName = "Personal";
            string suitabilityMessage;
            info.IsSuitableForSigning = IsSuitableForSigning(certificate, out suitabilityMessage);
            info.SuitabilityMessage = suitabilityMessage;
            return info;
        }

        public static bool IsSuitableForSigning(X509Certificate2 certificate, out string message)
        {
            DateTime now = DateTime.Now;
            if (certificate.NotBefore > now)
            {
                message = "Certificate is not valid yet.";
                return false;
            }

            if (certificate.NotAfter < now)
            {
                message = "Certificate is expired.";
                return false;
            }

            if (!certificate.HasPrivateKey)
            {
                message = "Private key is missing.";
                return false;
            }

            if (!HasSigningKeyUsage(certificate))
            {
                message = "Key usage does not explicitly allow digital signature or non-repudiation.";
                return false;
            }

            message = "Valid by date, has private key, and key usage allows signing.";
            return true;
        }

        private static bool HasSigningKeyUsage(X509Certificate2 certificate)
        {
            X509KeyUsageExtension keyUsage = certificate.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault();
            if (keyUsage == null)
            {
                return true;
            }

            X509KeyUsageFlags flags = keyUsage.KeyUsages;
            return (flags & X509KeyUsageFlags.DigitalSignature) != 0
                || (flags & X509KeyUsageFlags.NonRepudiation) != 0;
        }

        private static IEnumerable<X509Certificate2> LoadCertificatesFromStores()
        {
            List<X509Certificate2> result = new List<X509Certificate2>();
            LoadCertificatesFromStore(StoreLocation.CurrentUser, result);
            LoadCertificatesFromStore(StoreLocation.LocalMachine, result);
            return result;
        }

        private static void LoadCertificatesFromStore(StoreLocation location, IList<X509Certificate2> result)
        {
            X509Store store = new X509Store(StoreName.My, location);
            try
            {
                store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
                foreach (X509Certificate2 certificate in store.Certificates)
                {
                    result.Add(certificate);
                }
            }
            finally
            {
                store.Close();
            }
        }

        private static bool DetectCryptoProInstalled()
        {
            return RegistryKeyExists(RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Crypto Pro")
                || RegistryKeyExists(RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Crypto Pro")
                || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Crypto Pro\CSP\csptest.exe"))
                || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Crypto Pro\CSP\csptest.exe"))
                || Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Crypto Pro"))
                || Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Crypto Pro"));
        }

        private static bool RegistryKeyExists(RegistryHive hive, RegistryView view, string path)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey key = baseKey.OpenSubKey(path))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private static string ShortThumbprint(string thumbprint)
        {
            if (string.IsNullOrWhiteSpace(thumbprint))
            {
                return string.Empty;
            }

            string normalized = thumbprint.Replace(" ", string.Empty).ToUpperInvariant();
            if (normalized.Length <= 16)
            {
                return normalized;
            }

            return normalized.Substring(0, 12) + "..." + normalized.Substring(normalized.Length - 8);
        }

        private static string Safe(string value)
        {
            return string.IsNullOrEmpty(value) ? string.Empty : value;
        }
    }
}
