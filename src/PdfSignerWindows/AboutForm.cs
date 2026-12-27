using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using PdfSignerWindows.Models;
using PdfSignerWindows.Services;

namespace PdfSignerWindows
{
    public sealed class AboutForm : Form
    {
        private const string ProjectUrl = "https://github.com/shurshick/pdf-signer-windows";
        private const string ContactEmail = "shurshick@bk.ru";

        private readonly Localization _text;
        private readonly UpdateService _updateService = new UpdateService();
        private Button _checkUpdatesButton;
        private Label _status;

        public AboutForm(Localization text)
        {
            _text = text;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = _text.AboutTitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(470, 326);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(16);
            layout.ColumnCount = 1;
            layout.RowCount = 8;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            Controls.Add(layout);

            Label title = new Label();
            title.Dock = DockStyle.Fill;
            title.Text = _text.AppTitle;
            title.Font = new Font("Segoe UI Semibold", 14f);
            title.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(title, 0, 0);

            layout.Controls.Add(CreateLabel(_text.VersionLabel + ": " + _updateService.GetCurrentVersionText()), 0, 1);
            layout.Controls.Add(CreateLabel(GetCopyrightText()), 0, 2);
            layout.Controls.Add(CreateLabel(_text.ContactLabel + ": " + ContactEmail), 0, 3);

            LinkLabel projectLink = new LinkLabel();
            projectLink.Dock = DockStyle.Fill;
            projectLink.Text = ProjectUrl;
            projectLink.TextAlign = ContentAlignment.MiddleLeft;
            projectLink.LinkClicked += delegate { DesktopStyle.Run(this, () => OpenUrl(ProjectUrl)); };
            layout.Controls.Add(projectLink, 0, 4);

            _checkUpdatesButton = new Button();
            _checkUpdatesButton.Text = _text.CheckUpdates;
            _checkUpdatesButton.Width = 210;
            _checkUpdatesButton.Height = 28;
            _checkUpdatesButton.Click += async delegate { await CheckUpdates(); };
            layout.Controls.Add(_checkUpdatesButton, 0, 5);

            _status = new Label();
            _status.Dock = DockStyle.Fill;
            _status.TextAlign = ContentAlignment.TopLeft;
            layout.Controls.Add(_status, 0, 6);

            FlowLayoutPanel bottom = new FlowLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.FlowDirection = FlowDirection.RightToLeft;

            Button close = new Button();
            close.Text = "OK";
            close.DialogResult = DialogResult.OK;
            close.Width = 90;
            bottom.Controls.Add(close);
            layout.Controls.Add(bottom, 0, 7);

            AcceptButton = close;
            DesktopStyle.Apply(this, _checkUpdatesButton);
        }

        private async Task CheckUpdates()
        {
            _checkUpdatesButton.Enabled = false;
            _status.Text = _text.CheckingUpdates;

            try
            {
                ReleaseInfo latest = await Task.Run(delegate { return _updateService.GetLatestRelease(); });
                if (IsDisposed || !Visible) return;
                if (_updateService.IsNewerThanCurrent(latest.TagName))
                {
                    _status.Text = _text.UpdateAvailable(latest.TagName);
                    DialogResult result = MessageBox.Show(
                        this,
                        _text.UpdateAvailablePrompt(latest.TagName),
                        _text.CheckUpdates,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);

                    if (result == DialogResult.Yes)
                    {
                        OpenUrl(latest.Url);
                    }
                }
                else
                {
                    _status.Text = _text.NoUpdates;
                    MessageBox.Show(this, _text.NoUpdates, _text.CheckUpdates, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (IsDisposed || !Visible) return;
                _status.Text = _text.UpdateCheckFailed + ": " + ex.Message;
                MessageBox.Show(this, ex.Message, _text.UpdateCheckFailed, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _checkUpdatesButton.Enabled = true;
            }
        }

        private static Label CreateLabel(string text)
        {
            Label label = new Label();
            label.Dock = DockStyle.Fill;
            label.Text = text;
            label.TextAlign = ContentAlignment.MiddleLeft;
            return label;
        }

        private static string GetCopyrightText()
        {
            object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyCopyrightAttribute), false);
            if (attributes.Length > 0)
            {
                return ((AssemblyCopyrightAttribute)attributes[0]).Copyright;
            }

            return "Copyright (c) 2026 Александр Коваленко";
        }

        private static void OpenUrl(string url)
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
    }
}
