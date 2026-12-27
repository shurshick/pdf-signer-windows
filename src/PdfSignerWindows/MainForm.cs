using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using PdfSignerWindows.Models;
using PdfSignerWindows.Services;

namespace PdfSignerWindows
{
    public sealed class MainForm : Form
    {
        private readonly Localization _text = new Localization();
        private readonly CertificateService _certificateService = new CertificateService();
        private readonly CadesComSigner _cadesSigner = new CadesComSigner();
        private readonly StampProfileService _profileService = new StampProfileService();
        private readonly BindingList<string> _files = new BindingList<string>();
        private readonly BindingList<CertificateRow> _certificateRows = new BindingList<CertificateRow>();
        private readonly ToolTip _toolTip = new ToolTip();
        private ApplicationSettings _settings;
        private StampProfile _stampProfile;

        private ListBox _fileList;
        private Label _fileSummary;
        private DataGridView _certificateGrid;
        private TextBox _outputFolder;
        private TextBox _reason;
        private CheckBox _detachedSignature;
        private CheckBox _saveNextToSource;
        private CheckBox _verifyAfterSigning;
        private Button _signButton;
        private Button _aboutButton;
        private Button _diagnosticsButton;
        private Button _verifyButton;
        private Button _stampEditorButton;
        private ProgressBar _progress;
        private Label _status;

        public MainForm()
        {
            _settings = _profileService.LoadSettings();
            Disposed += delegate
            {
                _toolTip.Dispose();
                foreach (var row in _certificateRows) row.Certificate.Certificate.Dispose();
            };
            _stampProfile = _settings.StampProfile == null ? new StampProfile() : _settings.StampProfile.Clone();
            InitializeComponent();
            LoadCertificates();
        }

        private void InitializeComponent()
        {
            Text = _text.AppTitle;
            MinimumSize = new Size(880, 660);
            Size = new Size(1020, Math.Min(810, Screen.FromControl(this).WorkingArea.Height));
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
            Icon icon = LoadAppIcon();
            if (icon != null)
            {
                Icon = icon;
            }

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 8;
            root.Padding = new Padding(20, 10, 20, 10);
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 70));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 119));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            Controls.Add(root);

            _fileSummary = new Label { Anchor = AnchorStyles.Left, AutoSize = true };
            root.Controls.Add(Header(_text.Files, BuildFileButtons(), _fileSummary), 0, 0);
            root.Controls.Add(BuildFilesPanel(), 0, 1);
            var refresh = new Button { Text = _text.Refresh, Width = 108 };
            refresh.Click += delegate { LoadCertificates(); };
            root.Controls.Add(Header(_text.Certificates, refresh), 0, 2);
            root.Controls.Add(BuildCertificatesPanel(), 0, 3);
            root.Controls.Add(BuildOptionsPanel(root), 0, 5);
            root.Controls.Add(BuildActionPanel(), 0, 6);
            DesktopStyle.Apply(this, _signButton);
            FormClosing += (sender, args) => { if (!_signButton.Enabled) args.Cancel = true; };

            _status = new Label { AutoEllipsis = true };
            _status.Dock = DockStyle.Fill;
            _status.TextAlign = ContentAlignment.MiddleLeft;
            _status.Text = _text.Ready;
            root.Controls.Add(_status, 0, 7);
        }

        private static Control Header(string title, Control actions, Control detail = null)
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Margin = Padding.Empty };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.Controls.Add(DesktopStyle.Title(title), 0, 0);
            if (detail != null) row.Controls.Add(detail, 1, 0);
            if (actions is FlowLayoutPanel flow) flow.WrapContents = false;
            actions.Anchor = AnchorStyles.Right;
            row.Controls.Add(actions, 2, 0);
            return row;
        }

        private Control BuildFilesPanel()
        {
            _fileList = new ListBox { AccessibleName = _text.Files };
            _fileList.Dock = DockStyle.Fill;
            _fileList.HorizontalScrollbar = true;
            _fileList.SelectionMode = SelectionMode.MultiExtended;
            _fileList.DataSource = _files;
            _fileList.Format += (sender, args) =>
            {
                if (args.ListItem is string path) args.Value = Path.GetFileName(path) + "     " + Path.GetDirectoryName(path);
            };
            _fileList.FormattingEnabled = true;
            _fileList.KeyDown += OnFileListKeyDown;
            _fileList.DoubleClick += OnFileListDoubleClick;
            _fileList.MouseMove += OnFileListMouseMove;
            _fileList.MouseLeave += delegate { _toolTip.SetToolTip(_fileList, null); };
            _files.ListChanged += delegate { UpdateFileSummary(); };
            UpdateFileSummary();
            return _fileList;
        }

        private Control BuildFileButtons()
        {
            FlowLayoutPanel panel = new FlowLayoutPanel();
            panel.AutoSize = true;
            panel.Margin = Padding.Empty;
            panel.FlowDirection = FlowDirection.LeftToRight;

            Button add = new Button();
            add.Text = _text.AddFiles;
            add.Width = 120;
            add.Click += delegate { AddPdfFiles(); };
            panel.Controls.Add(add);

            Button remove = new Button();
            remove.Text = _text.RemoveFile;
            remove.Width = 90;
            remove.Click += delegate { RemoveSelectedFiles(); };
            panel.Controls.Add(remove);

            Button clear = new Button();
            clear.Text = _text.ClearFiles;
            clear.Width = 90;
            clear.Click += delegate { _files.Clear(); };
            panel.Controls.Add(clear);

            return panel;
        }

        private Control BuildCertificatesPanel()
        {
            _certificateGrid = new DataGridView { AccessibleName = _text.Certificates };
            _certificateGrid.Dock = DockStyle.Fill;
            _certificateGrid.AutoGenerateColumns = false;
            _certificateGrid.AllowUserToAddRows = false;
            _certificateGrid.AllowUserToDeleteRows = false;
            _certificateGrid.ReadOnly = true;
            _certificateGrid.MultiSelect = false;
            _certificateGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _certificateGrid.DataSource = _certificateRows;
            _certificateGrid.RowTemplate.Height = 30;
            _certificateGrid.ScrollBars = ScrollBars.Both;
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _text.CertificateOwner, DataPropertyName = "Name", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 220 });
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _text.CertificateOrganization, DataPropertyName = "Organization", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 145 });
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _text.CertificateValidTo, DataPropertyName = "ValidTo", Width = 110 });
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _text.CertificatePrivateKey, DataPropertyName = "PrivateKeyStatus", Width = 80 });
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = _text.CertificateStatus, DataPropertyName = "Status", Width = 115 });
            _certificateGrid.CellToolTipTextNeeded += (sender, args) =>
            {
                if (args.RowIndex >= 0 && _certificateGrid.Rows[args.RowIndex].DataBoundItem is CertificateRow row)
                    args.ToolTipText = row.Name + Environment.NewLine + row.Store + ": " + row.Thumbprint;
            };
            return _certificateGrid;
        }

        private Control BuildOptionsPanel(TableLayoutPanel root)
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.ColumnCount = 3;
            panel.RowCount = 3;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 158));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            Label outputLabel = new Label { Dock = DockStyle.Fill };
            outputLabel.Text = _text.OutputFolder;
            outputLabel.TextAlign = ContentAlignment.MiddleLeft;
            panel.Controls.Add(outputLabel, 0, 0);

            _outputFolder = new TextBox();
            _outputFolder.Dock = DockStyle.Fill;
            _outputFolder.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Signed PDFs");
            panel.Controls.Add(_outputFolder, 1, 0);

            Button browse = new Button();
            browse.Text = _text.Browse;
            browse.Dock = DockStyle.Fill;
            _outputFolder.Margin = new Padding(3, 8, 3, 3);
            browse.Click += delegate { SelectOutputFolder(); };
            panel.Controls.Add(browse, 2, 0);

            Label reasonLabel = new Label { Dock = DockStyle.Fill };
            reasonLabel.Text = _text.Reason;
            reasonLabel.TextAlign = ContentAlignment.MiddleLeft;
            panel.Controls.Add(reasonLabel, 0, 1);

            _reason = new TextBox();
            _reason.Dock = DockStyle.Fill;
            _reason.Margin = _outputFolder.Margin;
            _reason.Text = _text.DefaultReason;
            panel.Controls.Add(_reason, 1, 1);
            panel.SetColumnSpan(_reason, 2);

            _detachedSignature = new CheckBox();
            _detachedSignature.Text = _text.DetachedSignature;
            _detachedSignature.Dock = DockStyle.Fill;
            _detachedSignature.TextAlign = ContentAlignment.MiddleLeft;

            _saveNextToSource = new CheckBox();
            _saveNextToSource.Text = _text.SaveNextToSource;
            _saveNextToSource.Dock = DockStyle.Fill;
            _saveNextToSource.TextAlign = ContentAlignment.MiddleLeft;
            _saveNextToSource.CheckedChanged += delegate
            {
                browse.Enabled = _outputFolder.Enabled = !_saveNextToSource.Checked;
            };

            _verifyAfterSigning = new CheckBox();
            _verifyAfterSigning.Text = _text.VerifyAfterSigning;
            _verifyAfterSigning.Dock = DockStyle.Fill;
            _verifyAfterSigning.TextAlign = ContentAlignment.MiddleLeft;
            _verifyAfterSigning.Checked = _settings.VerifyAfterSigning;
            _verifyAfterSigning.CheckedChanged += delegate
            {
                if (_settings.VerifyAfterSigning != _verifyAfterSigning.Checked) SaveCurrentSettings();
            };
            var options = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Margin = Padding.Empty };
            for (int i = 0; i < 3; i++) options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            options.Controls.Add(_detachedSignature, 0, 0);
            options.Controls.Add(_saveNextToSource, 1, 0);
            options.Controls.Add(_verifyAfterSigning, 2, 0);
            panel.Controls.Add(options, 0, 2);
            panel.SetColumnSpan(options, 3);

            FlowLayoutPanel settingsButtons = new FlowLayoutPanel();
            settingsButtons.AutoSize = true;
            settingsButtons.FlowDirection = FlowDirection.LeftToRight;
            settingsButtons.Margin = new Padding(0);

            Button exportSettings = new Button();
            exportSettings.Text = _text.ExportSettings;
            exportSettings.Width = 150;
            exportSettings.Click += delegate { ExportCurrentSettings(); };
            settingsButtons.Controls.Add(exportSettings);

            Button importSettings = new Button();
            importSettings.Text = _text.ImportSettings;
            importSettings.Width = 150;
            importSettings.Click += delegate { ImportCurrentSettings(); };
            settingsButtons.Controls.Add(importSettings);

            root.Controls.Add(Header(_text.Options, settingsButtons), 0, 4);

            return panel;
        }

        private void UpdateFileSummary()
        {
            if (_fileSummary == null)
            {
                return;
            }

            long total = 0;
            foreach (string file in _files)
            {
                try
                {
                    if (File.Exists(file))
                    {
                        total += new FileInfo(file).Length;
                    }
                }
                catch
                {
                }
            }

            _fileSummary.Text = _text.FileSummary(_files.Count, FormatBytes(total));
        }

        private static string FormatBytes(long bytes)
        {
            bool ru = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
            if (bytes >= 1024L * 1024L * 1024L)
            {
                return (bytes / 1024d / 1024d / 1024d).ToString("0.##") + (ru ? " ГБ" : " GB");
            }

            if (bytes >= 1024L * 1024L)
            {
                return (bytes / 1024d / 1024d).ToString("0.##") + (ru ? " МБ" : " MB");
            }

            if (bytes >= 1024L)
            {
                return (bytes / 1024d).ToString("0.##") + (ru ? " КБ" : " KB");
            }

            return bytes + (ru ? " Б" : " B");
        }

        private void RemoveSelectedFiles()
        {
            List<string> selected = _fileList.SelectedItems.Cast<string>().ToList();
            foreach (string file in selected)
            {
                _files.Remove(file);
            }
        }

        private void OnFileListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                RemoveSelectedFiles();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.A)
            {
                for (int i = 0; i < _fileList.Items.Count; i++)
                {
                    _fileList.SetSelected(i, true);
                }

                e.Handled = true;
            }
        }

        private void OnFileListDoubleClick(object sender, EventArgs e)
        {
            string selected = _fileList.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(selected) || !File.Exists(selected))
            {
                return;
            }

            try
            {
                System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + selected + "\"");
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to open PDF location", ex);
            }
        }

        private void OnFileListMouseMove(object sender, MouseEventArgs e)
        {
            int index = _fileList.IndexFromPoint(e.Location);
            if (index >= 0 && index < _fileList.Items.Count)
            {
                string path = Convert.ToString(_fileList.Items[index]);
                if (_toolTip.GetToolTip(_fileList) != path)
                {
                    _toolTip.SetToolTip(_fileList, path);
                }
            }
        }

        private Control BuildActionPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.RowCount = 2;
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.ColumnCount = 5;
            for (int i = 0; i < 5; i++)
            {
                panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            }

            _progress = new ProgressBar();
            _progress.Dock = DockStyle.Fill;
            _progress.Minimum = 0;
            _progress.Height = 6;
            panel.Controls.Add(_progress, 0, 0);
            panel.SetColumnSpan(_progress, 5);

            _signButton = new Button();
            _signButton.Text = _text.Sign;
            _signButton.Dock = DockStyle.Fill;
            _signButton.Click += async delegate { await SignSelectedFiles(); };
            panel.Controls.Add(_signButton, 0, 1);

            _verifyButton = new Button();
            _verifyButton.Text = _text.VerifySignature;
            _verifyButton.Dock = DockStyle.Fill;
            _verifyButton.Click += delegate { ShowVerification(null); };
            panel.Controls.Add(_verifyButton, 1, 1);

            _stampEditorButton = new Button();
            _stampEditorButton.Text = _text.StampEditor;
            _stampEditorButton.Dock = DockStyle.Fill;
            _stampEditorButton.Click += delegate { ShowStampEditor(); };
            panel.Controls.Add(_stampEditorButton, 2, 1);

            _aboutButton = new Button();
            _aboutButton.Text = _text.About;
            _aboutButton.Dock = DockStyle.Fill;
            _aboutButton.Click += delegate { ShowAbout(); };
            panel.Controls.Add(_aboutButton, 3, 1);

            _diagnosticsButton = new Button();
            _diagnosticsButton.Text = _text.Diagnostics;
            _diagnosticsButton.Dock = DockStyle.Fill;
            _diagnosticsButton.Click += delegate { ShowDiagnostics(); };
            panel.Controls.Add(_diagnosticsButton, 4, 1);

            return panel;
        }

        private void AddPdfFiles()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = _text.SelectPdfFilter;
            dialog.Multiselect = true;
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            foreach (string fileName in dialog.FileNames)
            {
                if (!_files.Contains(fileName, StringComparer.OrdinalIgnoreCase))
                {
                    _files.Add(fileName);
                }
            }
        }

        private void SelectOutputFolder()
        {
            FolderBrowserDialog dialog = new FolderBrowserDialog();
            dialog.Description = _text.SelectOutputFolder;
            dialog.SelectedPath = _outputFolder.Text;
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _outputFolder.Text = dialog.SelectedPath;
            }
        }

        private void LoadCertificates()
        {
            var previous = GetSelectedCertificate();
            _status.Text = _text.LoadingCertificates;
            foreach (var row in _certificateRows) row.Certificate.Certificate.Dispose();
            _certificateRows.Clear();

            foreach (CertificateInfo certificate in _certificateService.LoadSigningCertificates())
            {
                _certificateRows.Add(new CertificateRow(certificate, _text));
            }

            if (previous != null)
            {
                var selected = _certificateRows.FirstOrDefault(r => r.Store == previous.StoreName && r.Thumbprint == previous.Thumbprint);
                _certificateGrid.CurrentCell = selected == null ? null : _certificateGrid.Rows[_certificateRows.IndexOf(selected)].Cells[0];
            }
            _status.Text = !_cadesSigner.IsAvailable() ? _text.CryptoProUnavailable :
                _certificateRows.Count == 0 ? _text.NoSuitableCertificate : _text.Ready;
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("PdfSignerWindows.Assets.app-icon.ico");
                if (stream != null)
                {
                    return new Icon(stream);
                }
            }
            catch
            {
            }

            return null;
        }

        private void ShowAbout()
        {
            using (AboutForm form = new AboutForm(_text))
            {
                form.ShowDialog(this);
            }
        }

        private void ShowDiagnostics()
        {
            using (DiagnosticsForm form = new DiagnosticsForm(_text))
            {
                form.ShowDialog(this);
            }
        }

        private void ShowVerification(string[] files)
        {
            using (VerificationForm form = new VerificationForm(_text))
            {
                if (files != null)
                {
                    form.AddFiles(files);
                }

                form.ShowDialog(this);
            }
        }

        private void ShowStampEditor()
        {
            using (StampEditorForm form = new StampEditorForm(_text, _stampProfile, GetSelectedCertificate(), _reason.Text))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    _stampProfile = form.Profile.Clone();
                    SaveCurrentSettings();
                }
            }
        }

        private CertificateInfo GetSelectedCertificate()
        {
            if (_certificateGrid.CurrentRow == null)
            {
                return null;
            }

            CertificateRow row = _certificateGrid.CurrentRow.DataBoundItem as CertificateRow;
            return row == null ? null : row.Certificate;
        }

        private async Task SignSelectedFiles()
        {
            if (_files.Count == 0)
            {
                MessageBox.Show(this, _text.NoFiles, _text.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            CertificateInfo certificate = GetSelectedCertificate();
            if (certificate == null)
            {
                MessageBox.Show(this, _text.NoCertificate, _text.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!_cadesSigner.IsAvailable())
            {
                MessageBox.Show(this, _text.CryptoProUnavailable, _text.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!ConfirmStampReadable(certificate))
            {
                return;
            }

            string[] files = _files.ToArray();
            string outputFolder = _outputFolder.Text;
            string reason = _reason.Text;
            bool createDetachedSignature = _detachedSignature.Checked;
            bool saveNextToSource = _saveNextToSource.Checked;
            bool verifyAfterSigning = _verifyAfterSigning.Checked;
            _progress.Maximum = files.Length;
            _progress.Value = 0;
            var profile = _stampProfile.Clone();
            var warnings = new List<string>();
            _signButton.Enabled = false;
            Controls[0].Enabled = false;
            AllowDrop = false;

            try
            {
                PdfSigningService pdfSigningService = new PdfSigningService(_cadesSigner);
                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i];
                    AppLogger.Info("Signing started");
                    _status.Text = _text.SignedCount(i, files.Length) + ": " + Path.GetFileName(file);
                    string signedPath = await Task.Run(delegate { return pdfSigningService.SignPdf(file, outputFolder, certificate, reason, createDetachedSignature, saveNextToSource, profile); });
                    AppLogger.Info("Signing completed");
                    if (verifyAfterSigning)
                    {
                        SignatureVerificationReport report = await Task.Run(delegate { return new PostSigningVerificationService().VerifyCreatedSignature(signedPath, createDetachedSignature); });
                        if (report.Status != VerificationStatus.VALID)
                            warnings.Add(Path.GetFileName(signedPath) + ": " + report.Status + " " + report.StatusDescription);
                    }

                    _progress.Value = i + 1;
                    _status.Text = _text.SignedCount(i + 1, files.Length);
                }

                _status.Text = warnings.Count == 0 ? _text.Done : _text.VerificationTitle + ": " + warnings.Count + " / " + files.Length;
                MessageBox.Show(this, warnings.Count == 0 ? _text.Done : string.Join(Environment.NewLine, warnings),
                    _text.AppTitle, MessageBoxButtons.OK, warnings.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Signing failed", ex);
                string message = ErrorMessageMapper.ToUserMessage(ex);
                _status.Text = _text.Failed + ": " + message;
                MessageBox.Show(this, message, _text.Failed, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Controls[0].Enabled = true;
                AllowDrop = true;
                _signButton.Enabled = true;
            }
        }

        private bool ConfirmStampReadable(CertificateInfo certificate)
        {
            string sampleText = StampTextBuilder.Build(_stampProfile, certificate, _reason.Text, DateTime.Now);
            StampValidationResult validation = StampLayoutValidator.Validate(_stampProfile, sampleText);
            if (!validation.IsValid)
            {
                MessageBox.Show(this, string.Join(Environment.NewLine, validation.Errors.ToArray()), _text.StampValidationTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (validation.HasWarnings)
            {
                string message = string.Join(Environment.NewLine, validation.Warnings.ToArray())
                    + Environment.NewLine
                    + Environment.NewLine
                    + _text.ContinueSigningPrompt;
                return MessageBox.Show(this, message, _text.StampValidationTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
            }

            return true;
        }

        private void SaveCurrentSettings()
        {
            _settings.StampProfile = _stampProfile == null ? new StampProfile() : _stampProfile.Clone();
            _settings.VerifyAfterSigning = _verifyAfterSigning != null && _verifyAfterSigning.Checked;
            _settings.LastStampProfileName = _settings.StampProfile.Name;
            DesktopStyle.Run(this, () => _profileService.SaveSettings(_settings));
        }

        private void ExportCurrentSettings()
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = _text.JsonFileFilter;
            dialog.FileName = "pdf-signer-windows-settings.json";
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                new SettingsTransferService().ExportSettings(dialog.FileName, _settings);
                MessageBox.Show(this, _text.SettingsExported, _text.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Settings export failed", ex);
                MessageBox.Show(this, ErrorMessageMapper.ToUserMessage(ex), _text.Failed, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ImportCurrentSettings()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = _text.JsonFileFilter;
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            ApplicationSettings imported;
            try
            {
                imported = new SettingsTransferService().ImportSettings(dialog.FileName, _settings);
                _profileService.SaveSettings(imported);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Settings import failed", ex);
                MessageBox.Show(this, _text.SettingsImportFailed + Environment.NewLine + ErrorMessageMapper.ToUserMessage(ex), _text.Failed, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _settings = imported;
            _stampProfile = _settings.StampProfile == null ? new StampProfile() : _settings.StampProfile.Clone();
            if (_verifyAfterSigning != null)
            {
                _verifyAfterSigning.Checked = _settings.VerifyAfterSigning;
            }

            MessageBox.Show(this, _text.SettingsImported, _text.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dropped == null || dropped.Length == 0)
            {
                return;
            }

            List<string> verificationFiles = new List<string>();
            foreach (string file in dropped)
            {
                string extension = Path.GetExtension(file).ToLowerInvariant();
                if (extension == ".sig" || extension == ".p7s")
                {
                    verificationFiles.Add(file);
                }
                else if (extension == ".pdf" && File.Exists(file) && !_files.Contains(file, StringComparer.OrdinalIgnoreCase))
                {
                    _files.Add(file);
                }
            }

            if (verificationFiles.Count > 0)
            {
                ShowVerification(verificationFiles.ToArray());
            }
        }

        private sealed class CertificateRow
        {
            public CertificateRow(CertificateInfo certificate, Localization text)
            {
                Certificate = certificate;
                Name = certificate.DisplayName;
                Organization = ExtractSubjectPart(certificate.Subject, "O");
                Store = certificate.StoreName;
                ValidTo = certificate.NotAfter.ToString("yyyy-MM-dd");
                Thumbprint = certificate.Thumbprint;
                PrivateKeyStatus = certificate.HasPrivateKey ? text.PrivateKeyPresent : text.PrivateKeyMissing;
                if (certificate.NotAfter < DateTime.Now)
                {
                    Status = text.CertificateExpired;
                }
                else if (certificate.NotBefore > DateTime.Now)
                {
                    Status = text.CertificateNotYetValid;
                }
                else if (!certificate.HasPrivateKey)
                {
                    Status = text.CertificateNoPrivateKey;
                }
                else
                {
                    Status = text.CertificateReady;
                }
            }

            public CertificateInfo Certificate { get; private set; }
            public string Name { get; private set; }
            public string Organization { get; private set; }
            public string Store { get; private set; }
            public string ValidTo { get; private set; }
            public string Thumbprint { get; private set; }
            public string PrivateKeyStatus { get; private set; }
            public string Status { get; private set; }

            private static string ExtractSubjectPart(string subject, string key)
            {
                if (string.IsNullOrWhiteSpace(subject))
                {
                    return string.Empty;
                }

                string marker = key + "=";
                foreach (string part in subject.Split(','))
                {
                    string trimmed = part.Trim();
                    if (trimmed.StartsWith(marker, StringComparison.OrdinalIgnoreCase))
                    {
                        return trimmed.Substring(marker.Length);
                    }
                }

                return string.Empty;
            }
        }
    }
}
