namespace PdfSignerWindows.Models
{
    public sealed class ReleaseInfo
    {
        public ReleaseInfo(string tagName, string url)
        {
            TagName = tagName;
            Url = url;
        }

        public string TagName { get; private set; }

        public string Url { get; private set; }
    }
}
