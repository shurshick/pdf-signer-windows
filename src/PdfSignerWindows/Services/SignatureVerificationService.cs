using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using iTextSharp.text.exceptions;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.security;
using Org.BouncyCastle.X509;
using PdfSignerWindows.Models;
using BouncyCertificate = Org.BouncyCastle.X509.X509Certificate;

namespace PdfSignerWindows.Services
{
    public interface ISignatureVerifier
    {
        SignatureVerificationReport Verify(string path);
    }

    public sealed class SignatureVerificationService : ISignatureVerifier
    {
        private readonly CadesComSignatureVerifier _cadesVerifier;

        public SignatureVerificationService()
            : this(new CadesComSignatureVerifier())
        {
        }

        public SignatureVerificationService(CadesComSignatureVerifier cadesVerifier)
        {
            _cadesVerifier = cadesVerifier;
        }

        public SignatureVerificationReport Verify(string path)
        {
            SignatureVerificationReport report = CreateReport(path);
            AppLogger.Info("Signature verification started");

            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    report.Status = VerificationStatus.INVALID;
                    report.Errors.Add("File was not found.");
                    report.StatusDescription = "The selected file was not found.";
                    return report;
                }

                report.FileSize = new FileInfo(path).Length;
                string extension = Path.GetExtension(path).ToLowerInvariant();
                report.Format = extension.TrimStart('.').ToUpperInvariant();
                if (extension == ".pdf")
                {
                    VerifyPdf(path, report);
                }
                else if (extension == ".sig" || extension == ".p7s")
                {
                    VerifyDetached(path, report);
                }
                else
                {
                    report.Status = VerificationStatus.INVALID;
                    report.Errors.Add("Unsupported file type.");
                    report.StatusDescription = "Only PDF, SIG and P7S files are supported.";
                }
            }
            catch (Exception ex)
            {
                AppLogger.Error("Signature verification failed", ex);
                report.Status = VerificationStatus.INVALID;
                report.Errors.Add(ErrorMessageMapper.ToUserMessage(ex));
                report.StatusDescription = ErrorMessageMapper.ToUserMessage(ex);
            }

            AppLogger.Info("Signature verification completed: " + report.Status);
            return report;
        }

        private static SignatureVerificationReport CreateReport(string path)
        {
            return new SignatureVerificationReport
            {
                FilePath = path,
                Format = string.Empty,
                Status = VerificationStatus.WARNING,
                StatusDescription = "Verification has not been completed yet."
            };
        }

        private void VerifyPdf(string path, SignatureVerificationReport report)
        {
            try
            {
                using (PdfReader reader = new PdfReader(path))
                {
                    report.PdfReadable = true;
                    AcroFields fields = reader.AcroFields;
                    List<string> signatures = fields.GetSignatureNames();
                    if (signatures == null || signatures.Count == 0)
                    {
                        report.Status = VerificationStatus.WARNING;
                        report.SignatureExists = false;
                        report.StatusDescription = "No embedded PDF signature was found.";
                        report.Warnings.Add("The PDF is readable, but it does not contain embedded signatures.");
                        return;
                    }

                    var results = new List<string>();
                    var earlierWarnings = new List<string>();
                    var earlierErrors = new List<string>();
                    VerificationStatus overall = VerificationStatus.VALID;
                    for (int i = 0; i < signatures.Count; i++)
                    {
                        bool latest = i == signatures.Count - 1;
                        var item = latest ? report : new SignatureVerificationReport();
                        try
                        {
                            VerifyRevision(path, fields, signatures[i], item, latest);
                        }
                        catch (Exception ex)
                        {
                            item.Status = VerificationStatus.INVALID;
                            item.StatusDescription = ErrorMessageMapper.ToUserMessage(ex);
                            item.Errors.Add(item.StatusDescription);
                        }

                        if (item.Status > overall) overall = item.Status;
                        if (signatures.Count > 1)
                        {
                            string prefix = "#" + (i + 1) + " ";
                            results.Add(prefix + item.Status + ": " + item.Certificate.Subject + " " + item.StatusDescription);
                            if (!latest)
                            {
                                foreach (var warning in item.Warnings) earlierWarnings.Add(prefix + warning);
                                foreach (var error in item.Errors) earlierErrors.Add(prefix + error);
                            }
                        }
                    }
                    if (results.Count > 0)
                    {
                        foreach (var warning in earlierWarnings) report.Warnings.Add(warning);
                        foreach (var error in earlierErrors) report.Errors.Add(error);
                        report.Status = overall;
                        report.StatusDescription = "Embedded signatures (details below refer to the latest revision):"
                            + Environment.NewLine + string.Join(Environment.NewLine, results);
                    }
                }
            }
            catch (InvalidPdfException ex)
            {
                report.PdfReadable = false;
                report.Status = VerificationStatus.INVALID;
                report.StatusDescription = ErrorMessageMapper.ToUserMessage(ex);
                report.Errors.Add(report.StatusDescription);
            }
        }

        private void VerifyRevision(string path, AcroFields fields, string signatureName, SignatureVerificationReport report, bool latest)
        {
            report.SignatureExists = true;

            try
            {
                PdfPKCS7 pkcs7 = fields.VerifySignature(signatureName);
                report.SignatureContainerValid = pkcs7.Verify();
                report.SigningDate = pkcs7.SignDate;
                report.HasTimestamp = pkcs7.TimeStampToken != null;
                report.Certificate.SignatureAlgorithm = pkcs7.GetHashAlgorithm() + " / " + pkcs7.GetEncryptionAlgorithm();
                FillFromBouncyCertificate(report.Certificate, pkcs7.SigningCertificate);

                if (latest && !fields.SignatureCoversWholeDocument(signatureName))
                {
                    report.Warnings.Add("The signature does not cover the whole PDF document.");
                }

                bool chainOk = ValidateCertificateChain(report, pkcs7.SigningCertificate);
                report.CertificateChainStatus = chainOk ? "OK" : "WARNING";

                if (!report.SignatureContainerValid)
                {
                    report.Status = VerificationStatus.INVALID;
                    report.StatusDescription = "The signature container is damaged or the signed data does not match the PDF.";
                    report.Errors.Add(report.StatusDescription);
                }
                else if (report.Warnings.Count > 0 || !chainOk)
                {
                    report.Status = VerificationStatus.WARNING;
                    report.StatusDescription = "The signature is readable, but verification returned warnings.";
                }
                else
                {
                    report.Status = VerificationStatus.VALID;
                    report.StatusDescription = "The PDF signature is valid.";
                }
            }
            catch (Exception ex)
            {
                if (IsUnsupportedGostAlgorithm(ex))
                {
                    VerifyPdfWithCadesCom(path, fields, signatureName, report, latest);
                    if (report.Status == VerificationStatus.VALID && report.Warnings.Count > 0)
                        report.Status = VerificationStatus.WARNING;
                }
                else
                {
                    throw;
                }
            }
        }

        private static bool IsUnsupportedGostAlgorithm(Exception ex)
        {
            if (ex == null) return false;
            if (IsUnsupportedGostAlgorithm(ex.InnerException)) return true;
            string message = ex.Message ?? string.Empty;
            return message.IndexOf("not recognised", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("not recognized", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("1.2.643", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void VerifyPdfWithCadesCom(string path, AcroFields fields, string signatureName, SignatureVerificationReport report, bool latest)
        {
            try
            {
                PdfDictionary dictionary = fields.GetSignatureDictionary(signatureName);
                byte[] signatureBytes = ExtractSignatureBytes(dictionary);
                byte[] signedContent = ExtractSignedContent(path, dictionary);
                _cadesVerifier.VerifyDetachedContent(signatureBytes, signedContent, report);
                report.PdfReadable = true;

                if (latest && !fields.SignatureCoversWholeDocument(signatureName))
                {
                    report.Warnings.Add("The signature does not cover the whole PDF document.");
                    if (report.Status == VerificationStatus.VALID)
                    {
                        report.Status = VerificationStatus.WARNING;
                        report.StatusDescription = "The PDF signature is valid, but it does not cover the whole document.";
                    }
                }
            }
            catch (InvalidDataException ex)
            {
                report.Status = VerificationStatus.INVALID;
                report.SignatureContainerValid = false;
                report.StatusDescription = ex.Message;
                report.Errors.Add(ex.Message);
            }
        }

        private static byte[] ExtractSignatureBytes(PdfDictionary dictionary)
        {
            byte[] bytes = dictionary.GetAsString(PdfName.CONTENTS)?.GetOriginalBytes();
            if (bytes == null || bytes.Length == 0) throw new InvalidDataException("Empty signature.");

            // Read one CMS object. Zero bytes at its end can belong to the signature itself.
            using (var stream = new MemoryStream(bytes, false))
            using (var input = new Org.BouncyCastle.Asn1.Asn1InputStream(stream))
            {
                if (!(input.ReadObject() is Org.BouncyCastle.Asn1.Asn1Sequence))
                    throw new InvalidDataException("Invalid signature container.");
                int length = checked((int)stream.Position);
                for (int i = length; i < bytes.Length; i++)
                    if (bytes[i] != 0) throw new InvalidDataException("Unexpected signature padding.");
                Array.Resize(ref bytes, length);
                return bytes;
            }
        }

        private static byte[] ExtractSignedContent(string path, PdfDictionary dictionary)
        {
            PdfArray byteRange = dictionary.GetAsArray(PdfName.BYTERANGE);
            if (byteRange == null || byteRange.Size != 4)
            {
                throw new InvalidDataException("Invalid PDF ByteRange.");
            }

            long[] ranges = byteRange.AsLongArray();
            using (FileStream input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (MemoryStream output = new MemoryStream())
            {
                if (ranges[0] != 0 || ranges[1] <= 0 || ranges[2] <= ranges[1] ||
                    ranges[3] <= 0 || ranges[2] > input.Length - ranges[3])
                    throw new InvalidDataException("Invalid PDF ByteRange.");
                for (int i = 0; i + 1 < ranges.Length; i += 2)
                {
                    CopyRange(input, output, ranges[i], ranges[i + 1]);
                }

                return output.ToArray();
            }
        }

        private static void CopyRange(FileStream input, Stream output, long offset, long length)
        {
            input.Seek(offset, SeekOrigin.Begin);
            byte[] buffer = new byte[8192];
            long remaining = length;
            while (remaining > 0)
            {
                int read = input.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                if (read <= 0)
                {
                    throw new EndOfStreamException();
                }

                output.Write(buffer, 0, read);
                remaining -= read;
            }
        }

        private void VerifyDetached(string path, SignatureVerificationReport report)
        {
            string contentPath = FindDetachedContent(path);
            if (string.IsNullOrWhiteSpace(contentPath))
            {
                report.Warnings.Add("Original PDF content was not found next to the detached signature. Verification was not completed.");
            }

            _cadesVerifier.Verify(path, contentPath, report);

            if (report.Status == VerificationStatus.VALID && report.Warnings.Count > 0)
            {
                report.Status = VerificationStatus.WARNING;
                report.StatusDescription = contentPath == null
                    ? "The original PDF is required for verification." : "Verification returned warnings.";
            }
        }

        private static string FindDetachedContent(string signaturePath)
        {
            string directory = Path.GetDirectoryName(signaturePath);
            string name = Path.GetFileNameWithoutExtension(signaturePath);
            if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(directory, name)))
                return Path.Combine(directory, name);
            string exact = Path.Combine(directory, name + ".pdf");
            if (File.Exists(exact))
            {
                return exact;
            }

            return null;
        }

        private static void FillFromBouncyCertificate(SignatureCertificateDetails details, BouncyCertificate certificate)
        {
            if (details == null || certificate == null)
            {
                return;
            }

            details.Subject = certificate.SubjectDN.ToString();
            details.Issuer = certificate.IssuerDN.ToString();
            details.SerialNumber = certificate.SerialNumber.ToString(16).ToUpperInvariant();
            details.NotBefore = certificate.NotBefore;
            details.NotAfter = certificate.NotAfter;
            details.Thumbprint = CalculateSha1(certificate.GetEncoded());
            details.SignatureAlgorithm = string.IsNullOrWhiteSpace(details.SignatureAlgorithm)
                ? certificate.SigAlgName
                : details.SignatureAlgorithm;
        }

        private static bool ValidateCertificateChain(SignatureVerificationReport report, BouncyCertificate certificate)
        {
            if (certificate == null)
            {
                report.Warnings.Add("Signing certificate is missing.");
                return false;
            }

            try
            {
                using (var dotNetCertificate = new X509Certificate2(certificate.GetEncoded()))
                using (var chain = new X509Chain())
                {
                    chain.ChainPolicy.RevocationMode = X509RevocationMode.Online;
                    bool ok = chain.Build(dotNetCertificate);
                    if (!ok)
                    {
                        foreach (X509ChainStatus status in chain.ChainStatus)
                        {
                            report.Warnings.Add("Certificate chain: " + status.StatusInformation.Trim());
                        }
                    }

                    return ok;
                }
            }
            catch (Exception ex)
            {
                report.Warnings.Add("Certificate chain could not be checked: " + ex.Message);
                return false;
            }
        }

        internal static string CalculateSha1(byte[] bytes)
        {
            if (bytes == null)
            {
                return string.Empty;
            }

            using (SHA1 sha1 = SHA1.Create())
            {
                return BitConverter.ToString(sha1.ComputeHash(bytes)).Replace("-", string.Empty);
            }
        }
    }

    public class CadesComSignatureVerifier
    {
        private const int CadescomBase64ToBinary = 1;
        private const int CadescomCadesBes = 1;
        private const int CapicomEncodeBase64 = 0;

        public virtual void Verify(string signaturePath, string contentPath, SignatureVerificationReport report)
        {
            if (string.IsNullOrEmpty(contentPath) || !File.Exists(contentPath))
            {
                report.Status = VerificationStatus.WARNING;
                report.StatusDescription = "Verification requires the matching PDF.";
                return;
            }

            if (Type.GetTypeFromProgID("CAdESCOM.CadesSignedData") == null)
            {
                report.Status = VerificationStatus.WARNING;
                report.StatusDescription = "CryptoPro CAdESCOM is not installed or is not registered.";
                report.Warnings.Add(report.StatusDescription);
                return;
            }

            object signedData = null;
            try
            {
                signedData = Activator.CreateInstance(Type.GetTypeFromProgID("CAdESCOM.CadesSignedData"));
                dynamic dynamicSignedData = signedData;
                dynamicSignedData.ContentEncoding = CadescomBase64ToBinary;

                dynamicSignedData.Content = Convert.ToBase64String(File.ReadAllBytes(contentPath));
                string base64Signature = Convert.ToBase64String(File.ReadAllBytes(signaturePath));
                VerifyCades(dynamicSignedData, base64Signature, CadescomCadesBes, true);

                report.SignatureExists = true;
                report.SignatureContainerValid = true;
                report.PdfReadable = IsPdfReadable(contentPath);
                FillFromCadesCom(dynamicSignedData, report);

                if (!report.PdfReadable)
                    report.Warnings.Add("The signed file is not a readable PDF.");
                report.Status = VerificationStatus.VALID;
                report.StatusDescription = "Detached signature is valid.";
            }
            catch (COMException ex)
            {
                report.Status = VerificationStatus.INVALID;
                report.StatusDescription = ErrorMessageMapper.ToUserMessage(ex);
                report.Errors.Add(report.StatusDescription);
            }
            catch (Exception ex)
            {
                report.Status = VerificationStatus.INVALID;
                report.StatusDescription = ErrorMessageMapper.ToUserMessage(ex);
                report.Errors.Add(report.StatusDescription);
            }
            finally
            {
                ReleaseComObject(signedData);
            }
        }

        public virtual void VerifyDetachedContent(byte[] signatureBytes, byte[] contentBytes, SignatureVerificationReport report)
        {
            if (Type.GetTypeFromProgID("CAdESCOM.CadesSignedData") == null)
            {
                report.Status = VerificationStatus.WARNING;
                report.StatusDescription = "The PDF contains a GOST/CAdES signature. Install CryptoPro CAdESCOM to verify it.";
                report.Warnings.Add(report.StatusDescription);
                return;
            }

            object signedData = null;
            try
            {
                signedData = Activator.CreateInstance(Type.GetTypeFromProgID("CAdESCOM.CadesSignedData"));
                dynamic dynamicSignedData = signedData;
                dynamicSignedData.ContentEncoding = CadescomBase64ToBinary;
                dynamicSignedData.Content = Convert.ToBase64String(contentBytes ?? new byte[0]);
                VerifyCades(dynamicSignedData, Convert.ToBase64String(signatureBytes ?? new byte[0]), CadescomCadesBes, true);

                report.SignatureExists = true;
                report.SignatureContainerValid = true;
                FillFromCadesCom(dynamicSignedData, report);
                report.Status = VerificationStatus.VALID;
                report.StatusDescription = "The PDF GOST/CAdES signature is valid.";
            }
            catch (COMException ex)
            {
                report.Status = VerificationStatus.INVALID;
                report.StatusDescription = ErrorMessageMapper.ToUserMessage(ex);
                report.Errors.Add(report.StatusDescription);
            }
            catch (Exception ex)
            {
                report.Status = VerificationStatus.INVALID;
                report.StatusDescription = ErrorMessageMapper.ToUserMessage(ex);
                report.Errors.Add(report.StatusDescription);
            }
            finally
            {
                ReleaseComObject(signedData);
            }
        }

        private static void FillFromCadesCom(dynamic signedData, SignatureVerificationReport report)
        {
            try
            {
                dynamic signers = signedData.Signers;
                if (signers == null || signers.Count == 0)
                {
                    report.Warnings.Add("Signature was verified, but signer details are not available.");
                    return;
                }

                dynamic signer = signers.Item(1);
                dynamic certificate = signer.Certificate;
                report.Certificate.Subject = SafeString(delegate { return Convert.ToString(certificate.SubjectName); });
                report.Certificate.Issuer = SafeString(delegate { return Convert.ToString(certificate.IssuerName); });
                report.Certificate.SerialNumber = SafeString(delegate { return Convert.ToString(certificate.SerialNumber); });
                report.Certificate.Thumbprint = SafeString(delegate { return Convert.ToString(certificate.Thumbprint); });
                report.Certificate.NotBefore = SafeDate(delegate { return Convert.ToDateTime(certificate.ValidFromDate); });
                report.Certificate.NotAfter = SafeDate(delegate { return Convert.ToDateTime(certificate.ValidToDate); });
                report.Certificate.SignatureAlgorithm = "CAdES-BES";
                report.SigningDate = TryGetDate(signer, "SigningTime");
                report.HasTimestamp = TryGetDate(signer, "SignatureTimeStampTime").HasValue;
                report.CertificateChainStatus = "CAdESCOM";
            }
            catch
            {
                if (string.IsNullOrWhiteSpace(report.Certificate.Subject)
                    && string.IsNullOrWhiteSpace(report.Certificate.Thumbprint))
                {
                    report.Warnings.Add("Signature was verified, but certificate details could not be read from CAdESCOM.");
                }
            }
        }

        private static string SafeString(Func<string> read)
        {
            try
            {
                return read();
            }
            catch
            {
                return string.Empty;
            }
        }

        private static DateTime? SafeDate(Func<DateTime> read)
        {
            try
            {
                return read();
            }
            catch
            {
                return null;
            }
        }

        private static void VerifyCades(dynamic signedData, string base64Signature, int cadesType, bool detached)
        {
            try
            {
                signedData.VerifyCades(base64Signature, cadesType, detached, CapicomEncodeBase64);
            }
            catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
            {
                signedData.VerifyCades(base64Signature, cadesType, detached);
            }
            catch (TargetParameterCountException)
            {
                signedData.VerifyCades(base64Signature, cadesType, detached);
            }
            catch (MissingMethodException)
            {
                signedData.VerifyCades(base64Signature, cadesType, detached);
            }
        }

        private static DateTime? TryGetDate(dynamic value, string propertyName)
        {
            try
            {
                object result = value.GetType().InvokeMember(propertyName, System.Reflection.BindingFlags.GetProperty, null, value, null);
                if (result == null)
                {
                    return null;
                }

                return Convert.ToDateTime(result);
            }
            catch
            {
                return null;
            }
        }

        private static bool IsPdfReadable(string path)
        {
            try
            {
                using (PdfReader reader = new PdfReader(path))
                {
                    return reader.NumberOfPages > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void ReleaseComObject(object value)
        {
            if (value == null)
            {
                return;
            }

            try
            {
                if (Marshal.IsComObject(value))
                {
                    Marshal.FinalReleaseComObject(value);
                }
            }
            catch
            {
            }
        }
    }
}
