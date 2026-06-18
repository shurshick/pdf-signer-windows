using System;

namespace PdfSignerWindows.Models
{
    public sealed class CertificateDiagnosticInfo
    {
        public string Subject { get; set; }

        public string Issuer { get; set; }

        public string Thumbprint { get; set; }

        public string StoreName { get; set; }

        public DateTime NotBefore { get; set; }

        public DateTime NotAfter { get; set; }

        public bool HasPrivateKey { get; set; }

        public bool IsTimeValid { get; set; }

        public bool IsSuitableForSigning { get; set; }

        public string SuitabilityMessage { get; set; }
    }
}
