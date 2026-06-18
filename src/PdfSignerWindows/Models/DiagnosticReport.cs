using System.Collections.Generic;

namespace PdfSignerWindows.Models
{
    public sealed class DiagnosticReport
    {
        public DiagnosticReport()
        {
            Items = new List<DiagnosticItem>();
            Certificates = new List<CertificateDiagnosticInfo>();
        }

        public string AppVersion { get; set; }

        public string GeneratedAt { get; set; }

        public IList<DiagnosticItem> Items { get; private set; }

        public IList<CertificateDiagnosticInfo> Certificates { get; private set; }
    }
}
