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

        public SignatureVerificationReport VerifyCreatedSignature(string signedPath, bool detached = false)
        {
            if (detached) signedPath = Path.ChangeExtension(signedPath, ".sig");
            AppLogger.Info("Post-signing verification started");
            SignatureVerificationReport report = _verifier.Verify(signedPath);
            AppLogger.Info("Post-signing verification completed -> " + report.Status);
            return report;
        }
    }
}
