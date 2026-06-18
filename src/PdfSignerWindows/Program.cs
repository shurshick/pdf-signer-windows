using System;
using System.Windows.Forms;
using PdfSignerWindows.Services;

namespace PdfSignerWindows
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            UpdateService updateService = new UpdateService();
            AppLogger.Info("Application started. Version " + updateService.GetCurrentVersionText());
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
