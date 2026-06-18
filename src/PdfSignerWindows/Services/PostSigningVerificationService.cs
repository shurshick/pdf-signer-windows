using System.IO;
using PdfSignerWindows.Models;

namespace PdfSignerWindows.Services
{
    public sealed class PostSigningVerificationService
    {
        private readonly ISignatureVerifier _verifier;

        public PostSigningVerificationService()
            : this(new SignatureVerificationService())
        {
        }

        public PostSigningVerificationService(ISignatureVerifier verifier)
        {
            _verifier = verifier;
        }

        public SignatureVerificationReport VerifyCreatedSignature(string signedPath)
        {
            AppLogger.Info("Post-signing verification started: " + Path.GetFileName(signedPath));
            SignatureVerificationReport report = _verifier.Verify(signedPath);
            AppLogger.Info("Post-signing verification completed: " + Path.GetFileName(signedPath) + " -> " + report.Status);
            return report;
        }
    }
}
