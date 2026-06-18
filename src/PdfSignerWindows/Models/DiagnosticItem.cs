namespace PdfSignerWindows.Models
{
    public sealed class DiagnosticItem
    {
        public DiagnosticItem(DiagnosticSeverity severity, string title, string message)
        {
            Severity = severity;
            Title = title;
            Message = message;
        }

        public DiagnosticSeverity Severity { get; private set; }

        public string Title { get; private set; }

        public string Message { get; private set; }
    }
}
