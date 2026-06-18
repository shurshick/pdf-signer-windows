using System.Runtime.Serialization;

namespace PdfSignerWindows.Models
{
    [DataContract]
    public sealed class ApplicationSettings
    {
        public ApplicationSettings()
        {
            StampProfile = new StampProfile();
            LastStampProfileName = "Default";
            VerifyAfterSigning = false;
            VerificationView = "Summary";
        }

        [DataMember] public StampProfile StampProfile { get; set; }
        [DataMember] public string LastStampProfileName { get; set; }
        [DataMember] public bool VerifyAfterSigning { get; set; }
        [DataMember] public string VerificationView { get; set; }
    }
}
