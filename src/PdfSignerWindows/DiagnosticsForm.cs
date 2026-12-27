using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using PdfSignerWindows.Models;
using PdfSignerWindows.Services;

namespace PdfSignerWindows
{
    public sealed class DiagnosticsForm : Form
    {
        private readonly Localization _text;
        private readonly CryptoProDiagnosticsService _diagnosticsService = new CryptoProDiagnosticsService();
        private TextBox _reportBox;
        private Button _runButton;
        private Button _copyButton;
        private Button _saveButton;

        public DiagnosticsForm(Localization text)
        {
            _text = text;
            InitializeComponent();
            DesktopStyle.Apply(this, _runButton);
        }

        private void InitializeComponent()
        {
            Text = _text.DiagnosticsTitle;
            MinimumSize = new Size(780, 520);
            StartPosition = FormStartPosition.CenterParent;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(12);
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.LeftToRight;

            _runButton = CreateButton(_text.RunDiagnostics, 195);
            _runButton.Click += async delegate { await RunDiagnostics(); };
            buttons.Controls.Add(_runButton);

            _copyButton = CreateButton(_text.CopyReport, 125);
            _copyButton.Click += delegate { DesktopStyle.Run(this, CopyReport); };
            buttons.Controls.Add(_copyButton);

            _saveButton = CreateButton(_text.SaveReport, 158);
            _saveButton.Click += delegate { DesktopStyle.Run(this, SaveReport); };
            buttons.Controls.Add(_saveButton);

            Button logs = CreateButton(_text.OpenLogsFolder, 180);
            logs.Click += delegate { DesktopStyle.Run(this, OpenLogsFolder); };
            buttons.Controls.Add(logs);

            layout.Controls.Add(buttons, 0, 0);

            _reportBox = new TextBox();
            _reportBox.Dock = DockStyle.Fill;
            _reportBox.Multiline = true;
            _reportBox.ScrollBars = ScrollBars.Both;
            _reportBox.ReadOnly = true;
            _reportBox.WordWrap = false;
            _reportBox.Font = new Font("Consolas", 9f);
            layout.Controls.Add(_reportBox, 0, 1);
        }

        private async Task RunDiagnostics()
        {
            _runButton.Enabled = false;
            _reportBox.Text = _text.DiagnosticsRunning;
            AppLogger.Info("Diagnostics requested from UI");

            try
            {
                DiagnosticReport report = await Task.Run(delegate { return _diagnosticsService.Run(); });
                _reportBox.Text = _diagnosticsService.FormatReport(report);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Diagnostics failed", ex);
                _reportBox.Text = ErrorMessageMapper.ToUserMessage(ex);
            }
            finally
            {
                _runButton.Enabled = true;
            }
        }

        private void CopyReport()
        {
            if (!string.IsNullOrEmpty(_reportBox.Text))
            {
                Clipboard.SetText(_reportBox.Text);
            }
        }

        private void SaveReport()
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = _text.TextFileFilter;
            dialog.FileName = "pdf-signer-windows-diagnostics.txt";
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                File.WriteAllText(dialog.FileName, _reportBox.Text);
            }
        }

        private static void OpenLogsFolder()
        {
            Directory.CreateDirectory(AppLogger.LogDirectory);
            Process.Start(new ProcessStartInfo(AppLogger.LogDirectory) { UseShellExecute = true });
        }

        private static Button CreateButton(string text, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.Width = width;
            button.Height = 28;
            return button;
        }
    }
}
