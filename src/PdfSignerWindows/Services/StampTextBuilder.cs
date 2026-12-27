using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PdfSignerWindows.Models;
using AppCertificateInfo = PdfSignerWindows.Models.CertificateInfo;

namespace PdfSignerWindows.Services
{
    public static class StampTextBuilder
    {
        public static string Build(StampProfile profile, AppCertificateInfo certificate, string reason, DateTime signDate)
        {
            return Build(profile, certificate, reason, signDate, false);
        }

        public static string Build(StampProfile profile, AppCertificateInfo certificate, string reason, DateTime signDate, bool hasTrustedTimestamp)
        {
            if (profile == null)
            {
                profile = new StampProfile();
            }

            profile.Normalize();
            if (profile.TemplateName == StampTemplateName.Custom && !string.IsNullOrWhiteSpace(profile.CustomText))
            {
                return ExpandTemplate(profile.CustomText, profile, certificate, reason, signDate, hasTrustedTimestamp);
            }

            List<string> lines = new List<string>();
            lines.Add("Документ подписан электронной подписью");
            if (profile.TemplateName != StampTemplateName.Custom || profile.IncludeSerialNumber) lines.Add("Сертификат: " + CertificateSerial(certificate));
            if (profile.TemplateName != StampTemplateName.Custom || profile.IncludeOwner) lines.Add("Владелец: " + OwnerName(certificate));
            lines.Add("Действителен: с " + DateOnly(certificate == null ? (DateTime?)null : certificate.NotBefore)
                + " по " + DateOnly(certificate == null ? (DateTime?)null : certificate.NotAfter));

            if (hasTrustedTimestamp)
            {
                lines.Add("Подписано: " + signDate.ToString("dd.MM.yyyy HH:mm:ss"));
            }

            else if (profile.IncludeDate || profile.IncludeTime)
            {
                string format = profile.IncludeDate && profile.IncludeTime ? "dd.MM.yyyy HH:mm:ss"
                    : profile.IncludeDate ? "dd.MM.yyyy" : "HH:mm:ss";
                lines.Add("Местное время: " + signDate.ToString(format));
            }

            if (profile.IncludeOrganization)
            {
                string organization = ExtractSubjectPart(certificate == null ? string.Empty : certificate.Subject, "O");
                if (!string.IsNullOrWhiteSpace(organization))
                {
                    lines.Add("Организация: " + organization);
                }
            }

            if (profile.IncludePosition)
            {
                string position = ExtractSubjectPart(certificate == null ? string.Empty : certificate.Subject, "T");
                if (!string.IsNullOrWhiteSpace(position))
                {
                    lines.Add("Должность: " + position);
                }
            }

            if (profile.IncludeInn)
            {
                string inn = ExtractSubjectPart(certificate == null ? string.Empty : certificate.Subject, "ИНН");
                if (!string.IsNullOrWhiteSpace(inn))
                {
                    lines.Add("ИНН: " + inn);
                }
            }

            if (profile.IncludeSnils)
            {
                string snils = ExtractSubjectPart(certificate == null ? string.Empty : certificate.Subject, "СНИЛС");
                if (!string.IsNullOrWhiteSpace(snils))
                {
                    lines.Add("СНИЛС: " + snils);
                }
            }

            if (profile.IncludeThumbprint)
            {
                lines.Add("Отпечаток: " + FormatHash(certificate == null ? string.Empty : certificate.Thumbprint));
            }

            if (profile.IncludeIssuer && certificate != null)
            {
                lines.Add("Издатель: " + certificate.Issuer);
            }

            if (profile.IncludeReason && !string.IsNullOrWhiteSpace(reason))
            {
                lines.Add("Причина: " + reason);
            }

            if (profile.IncludeCustomText && !string.IsNullOrWhiteSpace(profile.CustomText))
            {
                string[] customLines = profile.CustomText.Replace("\r\n", "\n").Split('\n');
                foreach (string customLine in customLines)
                {
                    if (!string.IsNullOrWhiteSpace(customLine))
                    {
                        lines.Add(customLine.Trim());
                    }
                }
            }

            return string.Join(Environment.NewLine, lines.ToArray());
        }

        public static string ExpandTemplate(string template, StampProfile profile, AppCertificateInfo certificate, string reason, DateTime signDate, bool hasTrustedTimestamp)
        {
            string value = template ?? string.Empty;
            value = value.Replace("{CertificateSerialNumber}", CertificateSerial(certificate));
            value = value.Replace("{OwnerFullName}", OwnerName(certificate));
            value = value.Replace("{ValidFrom}", DateOnly(certificate == null ? (DateTime?)null : certificate.NotBefore));
            value = value.Replace("{ValidTo}", DateOnly(certificate == null ? (DateTime?)null : certificate.NotAfter));
            value = value.Replace("{SigningDateTime}", hasTrustedTimestamp ? signDate.ToString("dd.MM.yyyy HH:mm:ss") : string.Empty);
            value = value.Replace("{Organization}", ExtractSubjectPart(certificate == null ? string.Empty : certificate.Subject, "O"));
            value = value.Replace("{Inn}", ExtractSubjectPart(certificate == null ? string.Empty : certificate.Subject, "ИНН"));
            value = value.Replace("{Snils}", ExtractSubjectPart(certificate == null ? string.Empty : certificate.Subject, "СНИЛС"));
            value = value.Replace("{Thumbprint}", FormatHash(certificate == null ? string.Empty : certificate.Thumbprint));
            value = value.Replace("{Issuer}", certificate == null ? string.Empty : certificate.Issuer);
            value = value.Replace("{Reason}", reason ?? string.Empty);
            return value.Trim();
        }

        public static string WrapText(string text, int maxLineLength)
        {
            if (string.IsNullOrWhiteSpace(text) || maxLineLength <= 0)
            {
                return text ?? string.Empty;
            }

            List<string> result = new List<string>();
            string[] inputLines = text.Replace("\r\n", "\n").Split('\n');
            foreach (string inputLine in inputLines)
            {
                string line = inputLine.Trim();
                while (line.Length > maxLineLength)
                {
                    int split = line.LastIndexOf(' ', Math.Min(maxLineLength, line.Length - 1));
                    if (split <= 0)
                    {
                        split = maxLineLength;
                    }

                    result.Add(line.Substring(0, split).Trim());
                    line = line.Substring(split).Trim();
                }

                result.Add(line);
            }

            return string.Join(Environment.NewLine, result.ToArray());
        }

        public static string FormatHash(string hash)
        {
            if (string.IsNullOrWhiteSpace(hash))
            {
                return string.Empty;
            }

            string normalized = hash.Replace(" ", string.Empty).ToUpperInvariant();
            if (normalized.Length <= 16)
            {
                return normalized;
            }

            return normalized.Substring(0, 16) + "..." + normalized.Substring(normalized.Length - 8);
        }

        private static string ExtractSubjectPart(string subject, string key)
        {
            if (string.IsNullOrWhiteSpace(subject))
            {
                return string.Empty;
            }

            Match match = Regex.Match(subject, "(^|,\\s*)" + Regex.Escape(key) + "=([^,]+)");
            return match.Success ? match.Groups[2].Value.Trim() : string.Empty;
        }

        private static string CertificateSerial(AppCertificateInfo certificate)
        {
            if (certificate == null)
            {
                return "-";
            }

            if (certificate.Certificate != null)
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(certificate.Certificate.SerialNumber))
                    {
                        return certificate.Certificate.SerialNumber;
                    }
                }
                catch
                {
                }
            }

            string serial = ExtractSubjectPart(certificate.Subject, "SERIALNUMBER");
            return string.IsNullOrWhiteSpace(serial) ? "-" : serial;
        }

        private static string OwnerName(AppCertificateInfo certificate)
        {
            if (certificate == null || string.IsNullOrWhiteSpace(certificate.DisplayName))
            {
                return "-";
            }

            return certificate.DisplayName;
        }

        private static string DateOnly(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("dd.MM.yyyy") : "-";
        }
    }
}
