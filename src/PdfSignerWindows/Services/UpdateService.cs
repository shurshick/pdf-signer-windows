using System;
using System.Net;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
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
                using (var stream = client.OpenRead(LatestReleaseApiUrl))
                {
                    var release = (ReleaseResponse)new DataContractJsonSerializer(typeof(ReleaseResponse)).ReadObject(stream);
                    if (ParseVersion(release?.Tag) == null)
                        throw new InvalidOperationException("GitHub release version is missing or invalid.");
                    return new ReleaseInfo(release.Tag,
                        "https://github.com/shurshick/pdf-signer-windows/releases/tag/" + Uri.EscapeDataString(release.Tag));
                }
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

        [DataContract]
        private sealed class ReleaseResponse
        {
            [DataMember(Name = "tag_name")]
            public string Tag { get; set; }
        }
    }
}
