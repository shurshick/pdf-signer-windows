using System.Collections.Generic;

namespace PdfSignerWindows.Models
{
    public sealed class StampValidationResult
    {
        public StampValidationResult()
        {
            Warnings = new List<string>();
            Errors = new List<string>();
            FontSize = 7f;
            WrappedText = string.Empty;
        }

        public bool IsValid { get { return Errors.Count == 0; } }
        public bool HasWarnings { get { return Warnings.Count > 0; } }
        public IList<string> Warnings { get; private set; }
        public IList<string> Errors { get; private set; }
        public float FontSize { get; set; }
        public string WrappedText { get; set; }
    }
}
