using System;
using System.IO;
using System.Text.RegularExpressions;

namespace PdfSignerWindows.Services
{
    public static class AppLogger
    {
        private static readonly object SyncRoot = new object();

        public static string LogDirectory
        {
            get
            {
                string overrideDirectory = Environment.GetEnvironmentVariable("PDF_SIGNER_WINDOWS_LOG_DIR");
                if (!string.IsNullOrWhiteSpace(overrideDirectory))
                {
                    return overrideDirectory;
                }

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PDF Signer Windows",
                    "logs");
            }
        }

        public static string LogPath
        {
            get { return Path.Combine(LogDirectory, "app.log"); }
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Error(string message, Exception ex)
        {
            Write("ERROR", message, ex);
        }

        private static void Write(string level, string message, Exception ex)
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    + " [" + level + "] "
                    + Sanitize(message);

                if (ex != null)
                {
                    line += " | " + ex.GetType().Name + " 0x" + ex.HResult.ToString("X8");
                }

                lock (SyncRoot)
                {
                    File.AppendAllText(LogPath, line + Environment.NewLine);
                }
            }
            catch
            {
            }
        }

        public static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            string sanitized = value.Replace('\r', ' ').Replace('\n', ' ');
            sanitized = Regex.Replace(sanitized, "(pin|password|пароль|пин)\\s*[:=]\\s*\\S+", "$1=<redacted>", RegexOptions.IgnoreCase);
            sanitized = Regex.Replace(sanitized, "-----BEGIN [^-]+-----.*?-----END [^-]+-----", "<redacted-certificate>", RegexOptions.Singleline);
            return sanitized;
        }
    }
}
