using System;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public sealed class UpdateService
    {
        private const string LatestReleaseApiUrl = "https://api.github.com/repos/shurshick/pdf-signer-windows/releases/latest";

        public ReleaseInfo GetLatestRelease()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            using (WebClient client = new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent] = "PDF Signer Windows";
                string json = client.DownloadString(LatestReleaseApiUrl);
                string tagName = ExtractJsonString(json, "tag_name");
                string url = ExtractJsonString(json, "html_url");

                if (string.IsNullOrWhiteSpace(tagName) || string.IsNullOrWhiteSpace(url))
                {
                    throw new InvalidOperationException("GitHub release response did not contain release information.");
                }

                return new ReleaseInfo(tagName, url);
            }
        }

        public bool IsNewerThanCurrent(string tagName)
        {
            Version latest = ParseVersion(tagName);
            Version current = GetCurrentVersion();
            return latest != null && latest > current;
        }

        public Version GetCurrentVersion()
        {
            return Assembly.GetExecutingAssembly().GetName().Version;
        }

        public string GetCurrentVersionText()
        {
            Version version = GetCurrentVersion();
            return version.Major + "." + version.Minor + "." + version.Build;
        }

        private static Version ParseVersion(string tagName)
        {
            if (string.IsNullOrWhiteSpace(tagName))
            {
                return null;
            }

            string normalized = tagName.Trim();
            if (normalized.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(1);
            }

            Version version;
            return Version.TryParse(normalized, out version) ? version : null;
        }

        private static string ExtractJsonString(string json, string property)
        {
            Match match = Regex.Match(json ?? string.Empty, "\"" + Regex.Escape(property) + "\"\\s*:\\s*\"(?<value>(?:\\\\.|[^\"])*)\"");
            if (!match.Success)
            {
                return null;
            }

            return Regex.Unescape(match.Groups["value"].Value);
        }
    }
}
