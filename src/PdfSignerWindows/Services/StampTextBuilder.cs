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
            if (profile == null)
            {
                profile = new StampProfile();
            }

            List<string> lines = new List<string>();
            if (profile.IncludeOwner)
            {
                lines.Add("Digitally signed by: " + (certificate == null ? "-" : certificate.DisplayName));
            }

            if (profile.IncludeOrganization)
            {
                string organization = ExtractSubjectPart(certificate == null ? string.Empty : certificate.Subject, "O");
                if (!string.IsNullOrWhiteSpace(organization))
                {
                    lines.Add("Organization: " + organization);
                }
            }

            if (profile.IncludeDate && profile.IncludeTime)
            {
                lines.Add("Date: " + signDate.ToString("yyyy-MM-dd HH:mm:ss"));
            }
            else if (profile.IncludeDate)
            {
                lines.Add("Date: " + signDate.ToString("yyyy-MM-dd"));
            }
            else if (profile.IncludeTime)
            {
                lines.Add("Time: " + signDate.ToString("HH:mm:ss"));
            }

            if (profile.IncludeReason && !string.IsNullOrWhiteSpace(reason))
            {
                lines.Add("Reason: " + reason);
            }

            if (profile.IncludeSerialNumber && certificate != null && certificate.Certificate != null)
            {
                lines.Add("Serial: " + certificate.Certificate.SerialNumber);
            }

            if (profile.IncludeThumbprint)
            {
                lines.Add("Cert SHA-1: " + FormatHash(certificate == null ? string.Empty : certificate.Thumbprint));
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
    }
}
