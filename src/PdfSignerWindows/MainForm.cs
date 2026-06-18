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
        private ApplicationSettings _settings;
        private StampProfile _stampProfile;

        private ListBox _fileList;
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
            _stampProfile = _settings.StampProfile == null ? new StampProfile() : _settings.StampProfile.Clone();
            InitializeComponent();
            LoadCertificates();
        }

        private void InitializeComponent()
        {
            Text = _text.AppTitle;
            MinimumSize = new Size(820, 660);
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
            root.RowCount = 6;
            root.Padding = new Padding(12);
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 28));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 72));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            Controls.Add(root);

            root.Controls.Add(BuildFilesPanel(), 0, 0);
            root.Controls.Add(BuildFileButtons(), 0, 1);
            root.Controls.Add(BuildCertificatesPanel(), 0, 2);
            root.Controls.Add(BuildOptionsPanel(), 0, 3);
            root.Controls.Add(BuildActionPanel(), 0, 4);

            _status = new Label();
            _status.Dock = DockStyle.Fill;
            _status.TextAlign = ContentAlignment.MiddleLeft;
            _status.Text = _text.Ready;
            root.Controls.Add(_status, 0, 5);
        }

        private Control BuildFilesPanel()
        {
            GroupBox group = new GroupBox();
            group.Text = _text.Files;
            group.Dock = DockStyle.Fill;

            _fileList = new ListBox();
            _fileList.Dock = DockStyle.Fill;
            _fileList.DataSource = _files;
            group.Controls.Add(_fileList);
            return group;
        }

        private Control BuildFileButtons()
        {
            FlowLayoutPanel panel = new FlowLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.FlowDirection = FlowDirection.LeftToRight;
            panel.Padding = new Padding(0, 6, 0, 0);

            Button add = new Button();
            add.Text = _text.AddFiles;
            add.Width = 120;
            add.Click += delegate { AddPdfFiles(); };
            panel.Controls.Add(add);

            Button remove = new Button();
            remove.Text = _text.RemoveFile;
            remove.Width = 90;
            remove.Click += delegate
            {
                string selected = _fileList.SelectedItem as string;
                if (selected != null)
                {
                    _files.Remove(selected);
                }
            };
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
            GroupBox group = new GroupBox();
            group.Text = _text.Certificates;
            group.Dock = DockStyle.Fill;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            group.Controls.Add(layout);

            _certificateGrid = new DataGridView();
            _certificateGrid.Dock = DockStyle.Fill;
            _certificateGrid.AutoGenerateColumns = false;
            _certificateGrid.AllowUserToAddRows = false;
            _certificateGrid.AllowUserToDeleteRows = false;
            _certificateGrid.ReadOnly = true;
            _certificateGrid.MultiSelect = false;
            _certificateGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _certificateGrid.DataSource = _certificateRows;
            _certificateGrid.RowTemplate.Height = 26;
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "CN", DataPropertyName = "Name", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Store", DataPropertyName = "Store", Width = 110 });
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Valid to", DataPropertyName = "ValidTo", Width = 120 });
            _certificateGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Thumbprint", DataPropertyName = "Thumbprint", Width = 220 });
            layout.Controls.Add(_certificateGrid, 0, 0);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.LeftToRight;
            buttons.Padding = new Padding(0, 6, 0, 0);

            Button refresh = new Button();
            refresh.Text = _text.Refresh;
            refresh.Width = 100;
            refresh.Click += delegate { LoadCertificates(); };
            buttons.Controls.Add(refresh);
            layout.Controls.Add(buttons, 0, 1);

            return group;
        }

        private Control BuildOptionsPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.ColumnCount = 3;
            panel.RowCount = 5;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            Label outputLabel = new Label();
            outputLabel.Text = _text.OutputFolder;
            outputLabel.TextAlign = ContentAlignment.MiddleLeft;
            panel.Controls.Add(outputLabel, 0, 0);

            _outputFolder = new TextBox();
            _outputFolder.Dock = DockStyle.Fill;
            _outputFolder.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Signed PDFs");
            panel.Controls.Add(_outputFolder, 1, 0);

            Button browse = new Button();
            browse.Text = _text.Browse;
            browse.Click += delegate { SelectOutputFolder(); };
            panel.Controls.Add(browse, 2, 0);

            Label reasonLabel = new Label();
            reasonLabel.Text = _text.Reason;
            reasonLabel.TextAlign = ContentAlignment.MiddleLeft;
            panel.Controls.Add(reasonLabel, 0, 1);

            _reason = new TextBox();
            _reason.Dock = DockStyle.Fill;
            _reason.Text = _text.DefaultReason;
            panel.Controls.Add(_reason, 1, 1);
            panel.SetColumnSpan(_reason, 2);

            _detachedSignature = new CheckBox();
            _detachedSignature.Text = _text.DetachedSignature;
            _detachedSignature.Dock = DockStyle.Fill;
            _detachedSignature.TextAlign = ContentAlignment.MiddleLeft;
            panel.Controls.Add(_detachedSignature, 1, 2);
            panel.SetColumnSpan(_detachedSignature, 2);

            _saveNextToSource = new CheckBox();
            _saveNextToSource.Text = _text.SaveNextToSource;
            _saveNextToSource.Dock = DockStyle.Fill;
            _saveNextToSource.TextAlign = ContentAlignment.MiddleLeft;
            panel.Controls.Add(_saveNextToSource, 1, 3);
            panel.SetColumnSpan(_saveNextToSource, 2);

            _verifyAfterSigning = new CheckBox();
            _verifyAfterSigning.Text = _text.VerifyAfterSigning;
            _verifyAfterSigning.Dock = DockStyle.Fill;
            _verifyAfterSigning.TextAlign = ContentAlignment.MiddleLeft;
            _verifyAfterSigning.Checked = _settings.VerifyAfterSigning;
            _verifyAfterSigning.CheckedChanged += delegate { SaveCurrentSettings(); };
            panel.Controls.Add(_verifyAfterSigning, 1, 4);
            panel.SetColumnSpan(_verifyAfterSigning, 2);

            return panel;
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
                if (!_files.Contains(fileName))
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
            _status.Text = _text.LoadingCertificates;
            _certificateRows.Clear();

            foreach (CertificateInfo certificate in _certificateService.LoadSigningCertificates())
            {
                _certificateRows.Add(new CertificateRow(certificate));
            }

            _status.Text = _cadesSigner.IsAvailable() ? _text.Ready : _text.CryptoProUnavailable;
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
            using (StampEditorForm form = new StampEditorForm(_text, _stampProfile))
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
            _signButton.Enabled = false;

            try
            {
                PdfSigningService pdfSigningService = new PdfSigningService(_cadesSigner);
                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i];
                    AppLogger.Info("Signing started: " + Path.GetFileName(file));
                    _status.Text = _text.SignedCount(i, files.Length) + ": " + Path.GetFileName(file);
                    string signedPath = await Task.Run(delegate { return pdfSigningService.SignPdf(file, outputFolder, certificate, reason, createDetachedSignature, saveNextToSource, _stampProfile); });
                    AppLogger.Info("Signing completed: " + Path.GetFileName(file));
                    if (verifyAfterSigning)
                    {
                        SignatureVerificationReport report = await Task.Run(delegate { return new PostSigningVerificationService().VerifyCreatedSignature(signedPath); });
                        MessageBoxIcon icon = report.Status == VerificationStatus.INVALID ? MessageBoxIcon.Warning : MessageBoxIcon.Information;
                        MessageBox.Show(this, report.Status + ": " + report.StatusDescription, _text.VerificationTitle, MessageBoxButtons.OK, icon);
                    }

                    _progress.Value = i + 1;
                    _status.Text = _text.SignedCount(i + 1, files.Length);
                }

                _status.Text = _text.Done;
                MessageBox.Show(this, _text.Done, _text.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            _profileService.SaveSettings(_settings);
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
                else if (extension == ".pdf" && !_files.Contains(file))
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
            public CertificateRow(CertificateInfo certificate)
            {
                Certificate = certificate;
                Name = certificate.DisplayName;
                Store = certificate.StoreName;
                ValidTo = certificate.NotAfter.ToString("yyyy-MM-dd");
                Thumbprint = certificate.Thumbprint;
            }

            public CertificateInfo Certificate { get; private set; }
            public string Name { get; private set; }
            public string Store { get; private set; }
            public string ValidTo { get; private set; }
            public string Thumbprint { get; private set; }
        }
    }
}
