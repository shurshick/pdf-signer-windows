using System;

namespace PdfSignerWindows.Models
{
    public sealed class SignatureCertificateDetails
    {
        public string Subject { get; set; }
        public string Issuer { get; set; }
        public string SerialNumber { get; set; }
        public string Thumbprint { get; set; }
        public string SignatureAlgorithm { get; set; }
        public DateTime? NotBefore { get; set; }
        public DateTime? NotAfter { get; set; }
    }
}
