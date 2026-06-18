using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using iTextSharp.text.exceptions;

namespace PdfSignerWindows.Services
{
    public static class ErrorMessageMapper
    {
        public static string ToUserMessage(Exception ex)
        {
            if (ex == null)
            {
                return "Unknown error.";
            }

            string message = ex.Message ?? string.Empty;
            int hresult = ex.HResult;

            if (ex is UnauthorizedAccessException || ex is SecurityException)
            {
                return "Access to the private key was denied. Check key permissions, token access, and PIN entry.";
            }

            if (ex is CryptographicException)
            {
                return MapCryptoMessage(message, hresult);
            }

            if (ex is InvalidOperationException)
            {
                return MapInvalidOperation(message);
            }

            if (ex is InvalidPdfException || message.IndexOf("PDF", StringComparison.OrdinalIgnoreCase) >= 0 && ex is IOException)
            {
                return "Could not read the PDF file. Check that the file is not damaged, encrypted, or locked by another application.";
            }

            if (ex is IOException)
            {
                return "Could not read or write the file. Check the output folder, file permissions, and whether the file is open in another application.";
            }

            if (ex is COMException)
            {
                return MapComException((COMException)ex);
            }

            if (message.IndexOf("CAdESCOM", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "CryptoPro CAdESCOM is not installed or is not registered correctly.";
            }

            if (message.IndexOf("certificate", StringComparison.OrdinalIgnoreCase) >= 0 && message.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "The selected certificate was not found. Refresh the certificate list and try again.";
            }

            return "Unknown error: " + message;
        }

        private static string MapInvalidOperation(string message)
        {
            if (message.IndexOf("not valid yet", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "The selected certificate is not valid yet.";
            }

            if (message.IndexOf("expired", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "The selected certificate is expired.";
            }

            if (message.IndexOf("private key", StringComparison.OrdinalIgnoreCase) >= 0 && message.IndexOf("missing", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "The selected certificate does not have an accessible private key.";
            }

            if (message.IndexOf("key usage", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "The selected certificate is not suitable for signing. Key usage does not allow digital signature.";
            }

            if (message.IndexOf("CryptoPro", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return message;
            }

            return "Operation cannot be completed: " + message;
        }

        private static string MapComException(COMException ex)
        {
            string message = ex.Message ?? string.Empty;
            int code = ex.ErrorCode;

            if (code == unchecked((int)0x80040154) || message.IndexOf("class not registered", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "CryptoPro CAdESCOM is not installed or COM classes are not registered.";
            }

            if (code == unchecked((int)0x80090016) || message.IndexOf("keyset", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Private key container error. Check that the certificate has an accessible private key.";
            }

            if (code == unchecked((int)0x8009000B) || message.IndexOf("key", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Private key is missing or cannot be accessed.";
            }

            if (code == unchecked((int)0x80070005))
            {
                return "Access to the private key was denied. Check permissions or token access.";
            }

            if (message.IndexOf("PIN", StringComparison.OrdinalIgnoreCase) >= 0 || message.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "The PIN/password was rejected or the PIN dialog was cancelled.";
            }

            return "CryptoPro/CAdESCOM COM error: " + message + " (HRESULT 0x" + code.ToString("X8") + ")";
        }

        private static string MapCryptoMessage(string message, int hresult)
        {
            if (message.IndexOf("PIN", StringComparison.OrdinalIgnoreCase) >= 0 || message.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "The PIN/password was rejected or the PIN dialog was cancelled.";
            }

            if (message.IndexOf("keyset", StringComparison.OrdinalIgnoreCase) >= 0 || hresult == unchecked((int)0x80090016))
            {
                return "Private key container error. Check that the certificate has an accessible private key.";
            }

            if (message.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0 || hresult == unchecked((int)0x80070005))
            {
                return "Access to the private key was denied.";
            }

            return "Crypto operation failed: " + message;
        }
    }
}
