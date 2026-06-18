using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public sealed class StampProfileService
    {
        public static string SettingsDirectory
        {
            get
            {
                string overrideDirectory = Environment.GetEnvironmentVariable("PDF_SIGNER_WINDOWS_SETTINGS_DIR");
                if (!string.IsNullOrWhiteSpace(overrideDirectory))
                {
                    return overrideDirectory;
                }

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PDF Signer Windows");
            }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(SettingsDirectory, "settings.json"); }
        }

        public IList<StampProfile> BuiltInProfiles()
        {
            StampProfile defaultProfile = new StampProfile { Name = "Default" };

            StampProfile minimal = new StampProfile
            {
                Name = "Minimal",
                SizeMode = StampSizeMode.Small,
                IncludeReason = false,
                IncludeSerialNumber = false,
                IncludeThumbprint = false,
                IncludeOrganization = false
            };
            minimal.Normalize();

            StampProfile corporate = new StampProfile
            {
                Name = "Corporate",
                SizeMode = StampSizeMode.Large,
                IncludeOrganization = true,
                IncludeSerialNumber = true,
                IncludeThumbprint = true,
                IncludeReason = true,
                IncludeCustomText = true,
                CustomText = "Approved document"
            };
            corporate.Normalize();

            return new[] { defaultProfile, minimal, corporate };
        }

        public ApplicationSettings LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                {
                    return new ApplicationSettings();
                }

                ApplicationSettings settings = ReadJson<ApplicationSettings>(SettingsPath);
                if (settings == null)
                {
                    return new ApplicationSettings();
                }

                if (settings.StampProfile == null)
                {
                    settings.StampProfile = new StampProfile();
                }

                settings.StampProfile.Normalize();
                return settings;
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to load settings", ex);
                return new ApplicationSettings();
            }
        }

        public void SaveSettings(ApplicationSettings settings)
        {
            if (settings == null)
            {
                settings = new ApplicationSettings();
            }

            if (settings.StampProfile == null)
            {
                settings.StampProfile = new StampProfile();
            }

            settings.StampProfile.Normalize();
            Directory.CreateDirectory(SettingsDirectory);
            WriteJson(SettingsPath, settings);
        }

        public StampProfile LoadProfile(string path)
        {
            StampProfile profile = ReadJson<StampProfile>(path);
            if (profile == null)
            {
                profile = new StampProfile();
            }

            profile.Normalize();
            return profile;
        }

        public void SaveProfile(string path, StampProfile profile)
        {
            if (profile == null)
            {
                profile = new StampProfile();
            }

            profile.Normalize();
            WriteJson(path, profile);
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
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream memory = new MemoryStream())
            {
                serializer.WriteObject(memory, value);
                string json = Encoding.UTF8.GetString(memory.ToArray());
                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
        }
    }
}
