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
            AppLogger.Info("Signature verification started: " + Path.GetFileName(path));

            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    report.Status = VerificationStatus.INVALID;
                    report.Errors.Add("File was not found.");
                    report.StatusDescription = "The selected file was not found.";
                    return report;
                }

                string extension = Path.GetExtension(path).ToLowerInvariant();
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

            AppLogger.Info("Signature verification completed: " + Path.GetFileName(path) + " -> " + report.Status);
            return report;
        }

        private static SignatureVerificationReport CreateReport(string path)
        {
            FileInfo file = !string.IsNullOrWhiteSpace(path) && File.Exists(path) ? new FileInfo(path) : null;
            return new SignatureVerificationReport
            {
                FilePath = path,
                FileSize = file == null ? 0 : file.Length,
                Format = string.IsNullOrWhiteSpace(path) ? string.Empty : Path.GetExtension(path).TrimStart('.').ToUpperInvariant(),
                Status = VerificationStatus.WARNING,
                StatusDescription = "Verification has not been completed yet."
            };
        }

        private static void VerifyPdf(string path, SignatureVerificationReport report)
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

                    string signatureName = signatures[signatures.Count - 1];
                    report.SignatureExists = true;

                    try
                    {
                        PdfPKCS7 pkcs7 = fields.VerifySignature(signatureName);
                        report.SignatureContainerValid = pkcs7.Verify();
                        report.SigningDate = pkcs7.SignDate;
                        report.HasTimestamp = pkcs7.TimeStampToken != null;
                        report.Certificate.SignatureAlgorithm = pkcs7.GetHashAlgorithm() + " / " + pkcs7.GetEncryptionAlgorithm();
                        FillFromBouncyCertificate(report.Certificate, pkcs7.SigningCertificate);

                        if (!fields.SignatureCoversWholeDocument(signatureName))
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
                            VerifyPdfWithCadesCom(path, fields, signatureName, report);
                        }
                        else
                        {
                            throw;
                        }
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

        private static bool IsUnsupportedGostAlgorithm(Exception ex)
        {
            string message = ex == null ? string.Empty : ex.Message ?? string.Empty;
            return message.IndexOf("not recognised", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("not recognized", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("1.2.643", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void VerifyPdfWithCadesCom(string path, AcroFields fields, string signatureName, SignatureVerificationReport report)
        {
            try
            {
                PdfDictionary dictionary = fields.GetSignatureDictionary(signatureName);
                byte[] signatureBytes = ExtractSignatureBytes(dictionary);
                byte[] signedContent = ExtractSignedContent(path, dictionary);
                new CadesComSignatureVerifier().VerifyDetachedContent(signatureBytes, signedContent, report);
                report.PdfReadable = true;

                if (!fields.SignatureCoversWholeDocument(signatureName))
                {
                    report.Warnings.Add("The signature does not cover the whole PDF document.");
                    if (report.Status == VerificationStatus.VALID)
                    {
                        report.Status = VerificationStatus.WARNING;
                        report.StatusDescription = "The PDF signature is valid, but it does not cover the whole document.";
                    }
                }
            }
            catch (Exception ex)
            {
                report.Status = VerificationStatus.WARNING;
                report.SignatureContainerValid = false;
                report.StatusDescription = "The PDF contains an embedded GOST/CAdES signature, but it could not be verified on this machine.";
                report.Warnings.Add(ErrorMessageMapper.ToUserMessage(ex));
            }
        }

        private static byte[] ExtractSignatureBytes(PdfDictionary dictionary)
        {
            PdfString contents = dictionary.GetAsString(PdfName.CONTENTS);
            if (contents == null)
            {
                return new byte[0];
            }

            byte[] bytes = contents.GetOriginalBytes();
            int length = bytes.Length;
            while (length > 0 && bytes[length - 1] == 0)
            {
                length--;
            }

            byte[] trimmed = new byte[length];
            Buffer.BlockCopy(bytes, 0, trimmed, 0, length);
            return trimmed;
        }

        private static byte[] ExtractSignedContent(string path, PdfDictionary dictionary)
        {
            PdfArray byteRange = dictionary.GetAsArray(PdfName.BYTERANGE);
            if (byteRange == null || byteRange.Size < 4)
            {
                return new byte[0];
            }

            long[] ranges = byteRange.AsLongArray();
            using (FileStream input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (MemoryStream output = new MemoryStream())
            {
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
                    break;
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
                report.Warnings.Add("Original PDF content was not found next to the detached signature. Only the signature container can be inspected.");
            }

            _cadesVerifier.Verify(path, contentPath, report);

            if (report.Status == VerificationStatus.VALID && report.Warnings.Count > 0)
            {
                report.Status = VerificationStatus.WARNING;
                report.StatusDescription = "The signature container is readable, but full detached verification requires the original PDF.";
            }
        }

        private static string FindDetachedContent(string signaturePath)
        {
            string directory = Path.GetDirectoryName(signaturePath);
            string name = Path.GetFileNameWithoutExtension(signaturePath);
            string exact = Path.Combine(directory, name + ".pdf");
            if (File.Exists(exact))
            {
                return exact;
            }

            string withoutSigned = name.EndsWith("-signed", StringComparison.OrdinalIgnoreCase)
                ? name.Substring(0, name.Length - "-signed".Length)
                : name;
            string candidate = Path.Combine(directory, withoutSigned + ".pdf");
            return File.Exists(candidate) ? candidate : null;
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
                X509Certificate2 dotNetCertificate = new X509Certificate2(certificate.GetEncoded());
                X509Chain chain = new X509Chain();
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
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
            if (Type.GetTypeFromProgID("CAdESCOM.CadesSignedData") == null)
            {
                report.Status = VerificationStatus.INVALID;
                report.StatusDescription = "CryptoPro CAdESCOM is not installed or is not registered.";
                report.Errors.Add(report.StatusDescription);
                return;
            }

            object signedData = null;
            try
            {
                signedData = Activator.CreateInstance(Type.GetTypeFromProgID("CAdESCOM.CadesSignedData"));
                dynamic dynamicSignedData = signedData;
                dynamicSignedData.ContentEncoding = CadescomBase64ToBinary;

                bool hasContent = !string.IsNullOrWhiteSpace(contentPath) && File.Exists(contentPath);
                if (hasContent)
                {
                    dynamicSignedData.Content = Convert.ToBase64String(File.ReadAllBytes(contentPath));
                }

                string base64Signature = Convert.ToBase64String(File.ReadAllBytes(signaturePath));
                VerifyCades(dynamicSignedData, base64Signature, CadescomCadesBes, hasContent);

                report.SignatureExists = true;
                report.SignatureContainerValid = true;
                report.PdfReadable = !hasContent || IsPdfReadable(contentPath);
                FillFromCadesCom(dynamicSignedData, report);

                report.Status = hasContent ? VerificationStatus.VALID : VerificationStatus.WARNING;
                report.StatusDescription = hasContent
                    ? "Detached signature is valid."
                    : "Signature container is readable. Original PDF was not found for full detached verification.";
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
                report.CertificateChainStatus = "Verified by CAdESCOM";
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
