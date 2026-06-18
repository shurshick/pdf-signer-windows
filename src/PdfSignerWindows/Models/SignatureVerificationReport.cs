using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace PdfSignerWindows.Models
{
    public sealed class SignatureVerificationReport
    {
        public SignatureVerificationReport()
        {
            Warnings = new List<string>();
            Errors = new List<string>();
            Certificate = new SignatureCertificateDetails();
            CheckedAt = DateTime.Now;
            ApplicationVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        }

        public string ApplicationVersion { get; set; }
        public DateTime CheckedAt { get; set; }
        public string FilePath { get; set; }
        public string FileName { get { return string.IsNullOrWhiteSpace(FilePath) ? string.Empty : Path.GetFileName(FilePath); } }
        public long FileSize { get; set; }
        public string Format { get; set; }
        public VerificationStatus Status { get; set; }
        public string StatusDescription { get; set; }
        public bool SignatureExists { get; set; }
        public bool SignatureContainerValid { get; set; }
        public bool PdfReadable { get; set; }
        public DateTime? SigningDate { get; set; }
        public bool HasTimestamp { get; set; }
        public string CertificateChainStatus { get; set; }
        public SignatureCertificateDetails Certificate { get; set; }
        public IList<string> Warnings { get; private set; }
        public IList<string> Errors { get; private set; }

        public string ToText()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("PDF Signer Windows verification report");
            builder.AppendLine("Application version: " + ApplicationVersion);
            builder.AppendLine("Checked at: " + CheckedAt.ToString("yyyy-MM-dd HH:mm:ss"));
            builder.AppendLine();
            builder.AppendLine("File: " + FilePath);
            builder.AppendLine("Format: " + Format);
            builder.AppendLine("Size: " + FileSize + " bytes");
            builder.AppendLine();
            builder.AppendLine("Status: " + Status);
            builder.AppendLine("Description: " + StatusDescription);
            builder.AppendLine("Signature exists: " + YesNo(SignatureExists));
            builder.AppendLine("Signature container valid: " + YesNo(SignatureContainerValid));
            builder.AppendLine("PDF readable: " + YesNo(PdfReadable));
            builder.AppendLine("Signing date: " + FormatDate(SigningDate));
            builder.AppendLine("Timestamp: " + YesNo(HasTimestamp));
            builder.AppendLine("Certificate chain: " + NullToDash(CertificateChainStatus));
            builder.AppendLine();
            builder.AppendLine("Certificate");
            builder.AppendLine("Subject: " + NullToDash(Certificate.Subject));
            builder.AppendLine("Issuer: " + NullToDash(Certificate.Issuer));
            builder.AppendLine("Serial number: " + NullToDash(Certificate.SerialNumber));
            builder.AppendLine("Thumbprint: " + NullToDash(Certificate.Thumbprint));
            builder.AppendLine("Signature algorithm: " + NullToDash(Certificate.SignatureAlgorithm));
            builder.AppendLine("Valid from: " + FormatDate(Certificate.NotBefore));
            builder.AppendLine("Valid to: " + FormatDate(Certificate.NotAfter));
            AppendList(builder, "Warnings", Warnings);
            AppendList(builder, "Errors", Errors);
            return builder.ToString();
        }

        public string ToHtml()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("<!doctype html>");
            builder.AppendLine("<html><head><meta charset=\"utf-8\"><title>Verification report</title>");
            builder.AppendLine("<style>body{font-family:Segoe UI,Arial,sans-serif;margin:24px;color:#1f2937}h1{font-size:20px}table{border-collapse:collapse;width:100%;margin:12px 0}td,th{border:1px solid #d1d5db;padding:6px 8px;text-align:left}.status{font-weight:700}.VALID{color:#0f7b35}.WARNING{color:#a15c00}.INVALID{color:#b42318}</style>");
            builder.AppendLine("</head><body>");
            builder.AppendLine("<h1>PDF Signer Windows verification report</h1>");
            builder.AppendLine("<p>Application version: " + Html(ApplicationVersion) + "<br>Checked at: " + Html(CheckedAt.ToString("yyyy-MM-dd HH:mm:ss")) + "</p>");
            builder.AppendLine("<table>");
            Row(builder, "File", FilePath);
            Row(builder, "Format", Format);
            Row(builder, "Size", FileSize + " bytes");
            Row(builder, "Status", "<span class=\"status " + Status + "\">" + Status + "</span>", true);
            Row(builder, "Description", StatusDescription);
            Row(builder, "Signature exists", YesNo(SignatureExists));
            Row(builder, "Signature container valid", YesNo(SignatureContainerValid));
            Row(builder, "PDF readable", YesNo(PdfReadable));
            Row(builder, "Signing date", FormatDate(SigningDate));
            Row(builder, "Timestamp", YesNo(HasTimestamp));
            Row(builder, "Certificate chain", CertificateChainStatus);
            builder.AppendLine("</table>");
            builder.AppendLine("<h2>Certificate</h2><table>");
            Row(builder, "Subject", Certificate.Subject);
            Row(builder, "Issuer", Certificate.Issuer);
            Row(builder, "Serial number", Certificate.SerialNumber);
            Row(builder, "Thumbprint", Certificate.Thumbprint);
            Row(builder, "Signature algorithm", Certificate.SignatureAlgorithm);
            Row(builder, "Valid from", FormatDate(Certificate.NotBefore));
            Row(builder, "Valid to", FormatDate(Certificate.NotAfter));
            builder.AppendLine("</table>");
            HtmlList(builder, "Warnings", Warnings);
            HtmlList(builder, "Errors", Errors);
            builder.AppendLine("</body></html>");
            return builder.ToString();
        }

        private static void AppendList(StringBuilder builder, string title, IEnumerable<string> items)
        {
            builder.AppendLine();
            builder.AppendLine(title);
            bool any = false;
            foreach (string item in items)
            {
                any = true;
                builder.AppendLine("- " + item);
            }

            if (!any)
            {
                builder.AppendLine("- none");
            }
        }

        private static void HtmlList(StringBuilder builder, string title, IEnumerable<string> items)
        {
            builder.AppendLine("<h2>" + Html(title) + "</h2><ul>");
            bool any = false;
            foreach (string item in items)
            {
                any = true;
                builder.AppendLine("<li>" + Html(item) + "</li>");
            }

            if (!any)
            {
                builder.AppendLine("<li>none</li>");
            }

            builder.AppendLine("</ul>");
        }

        private static void Row(StringBuilder builder, string name, string value)
        {
            Row(builder, name, value, false);
        }

        private static void Row(StringBuilder builder, string name, string value, bool rawValue)
        {
            builder.Append("<tr><th>").Append(Html(name)).Append("</th><td>");
            builder.Append(rawValue ? value : Html(NullToDash(value)));
            builder.AppendLine("</td></tr>");
        }

        private static string FormatDate(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("yyyy-MM-dd HH:mm:ss") : "-";
        }

        private static string YesNo(bool value)
        {
            return value ? "yes" : "no";
        }

        private static string NullToDash(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "-" : value;
        }

        private static string Html(string value)
        {
            return System.Net.WebUtility.HtmlEncode(NullToDash(value));
        }
    }
}
