using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public sealed class SettingsTransferService
    {
        public void ExportSettings(string path, ApplicationSettings settings)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Settings export path is required.", "path");
            }

            if (settings == null)
            {
                settings = new ApplicationSettings();
            }

            if (settings.StampProfile == null)
            {
                settings.StampProfile = new StampProfile();
            }

            settings.StampProfile.Normalize();
            ExportedSettings exported = new ExportedSettings
            {
                AppVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString(),
                ExportedAtUtc = DateTime.UtcNow,
                Settings = settings
            };

            WriteJson(path, exported);
        }

        public ApplicationSettings ImportSettings(string path, ApplicationSettings currentSettings)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Settings import path is required.", "path");
            }

            ApplicationSettings imported = ReadImportedSettings(path);
            if (imported == null)
            {
                throw new InvalidDataException("Settings file does not contain application settings.");
            }

            if (imported.StampProfile == null)
            {
                imported.StampProfile = new StampProfile();
            }

            imported.StampProfile.Normalize();
            if (string.IsNullOrWhiteSpace(imported.LastStampProfileName))
            {
                imported.LastStampProfileName = imported.StampProfile.Name;
            }

            if (string.IsNullOrWhiteSpace(imported.VerificationView))
            {
                imported.VerificationView = currentSettings == null ? "Summary" : currentSettings.VerificationView;
            }

            return imported;
        }

        private static ApplicationSettings ReadImportedSettings(string path)
        {
            try
            {
                ExportedSettings exported = ReadJson<ExportedSettings>(path);
                if (exported != null && exported.Settings != null)
                {
                    return exported.Settings;
                }
            }
            catch
            {
            }

            try
            {
                return ReadJson<ApplicationSettings>(path);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Settings JSON is damaged or has an unsupported format.", ex);
            }
        }

        private static T ReadJson<T>(string path)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
                return (T)serializer.ReadObject(stream);
            }
        }

        private static void WriteJson<T>(string path, T value)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream memory = new MemoryStream())
            {
                serializer.WriteObject(memory, value);
                File.WriteAllText(path, Encoding.UTF8.GetString(memory.ToArray()), new UTF8Encoding(false));
            }
        }

        [DataContract]
        private sealed class ExportedSettings
        {
            [DataMember(Name = "appVersion")]
            public string AppVersion { get; set; }

            [DataMember(Name = "exportedAtUtc")]
            public DateTime ExportedAtUtc { get; set; }

            [DataMember(Name = "settings")]
            public ApplicationSettings Settings { get; set; }
        }
    }
}
