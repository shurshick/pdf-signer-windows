using System;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using PdfSignerWindows.Models;
using PdfSignerWindows.Services;

namespace PdfSignerWindows
{
    public sealed class VerificationForm : Form
    {
        private readonly Localization _text;
        private readonly ISignatureVerifier _verifier;
        private readonly BindingList<string> _files = new BindingList<string>();
        private TextBox _report;
        private ListBox _fileList;
        private Button _verifyButton;

        public VerificationForm(Localization text)
            : this(text, new SignatureVerificationService())
        {
        }

        public VerificationForm(Localization text, ISignatureVerifier verifier)
        {
            _text = text;
            _verifier = verifier;
            InitializeComponent();
        }

        public void AddFiles(string[] files)
        {
            foreach (string file in files)
            {
                AddFile(file);
            }
        }

        private void InitializeComponent()
        {
            Text = _text.VerificationTitle;
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new System.Drawing.Size(860, 560);
            AllowDrop = true;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.RowCount = 3;
            root.ColumnCount = 1;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            _fileList = new ListBox();
            _fileList.Dock = DockStyle.Fill;
            _fileList.DataSource = _files;
            GroupBox filesGroup = new GroupBox();
            filesGroup.Text = "PDF / SIG / P7S";
            _fileList.HorizontalScrollbar = true;
            filesGroup.Dock = DockStyle.Fill;
            filesGroup.Controls.Add(_fileList);
            root.Controls.Add(filesGroup, 0, 0);

            TableLayoutPanel buttons = new TableLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.ColumnCount = 7;
            foreach (int weight in new[] { 20, 13, 14, 17, 16, 10, 10 })
                buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, weight));

            Button add = new Button();
            add.Text = _text.AddForVerification;
            add.Dock = DockStyle.Fill;
            add.Click += delegate { SelectFiles(); };
            buttons.Controls.Add(add, 0, 0);

            Button remove = new Button();
            remove.Text = _text.RemoveFile;
            remove.Dock = DockStyle.Fill;
            remove.Click += delegate
            {
                string selected = _fileList.SelectedItem as string;
                if (selected != null)
                {
                    _files.Remove(selected);
                }
            };
            buttons.Controls.Add(remove, 1, 0);

            Button clear = new Button();
            clear.Text = _text.ClearFiles;
            clear.Dock = DockStyle.Fill;
            clear.Click += delegate
            {
                _files.Clear();
                _report.Clear();
            };
            buttons.Controls.Add(clear, 2, 0);

            _verifyButton = new Button();
            _verifyButton.Text = _text.RunVerification;
            _verifyButton.Dock = DockStyle.Fill;
            _verifyButton.Click += async delegate { await VerifyFiles(); };
            buttons.Controls.Add(_verifyButton, 3, 0);

            Button copy = new Button();
            copy.Text = _text.CopyReport;
            copy.Dock = DockStyle.Fill;
            copy.Click += delegate { if (!string.IsNullOrWhiteSpace(_report.Text)) DesktopStyle.Run(this, () => Clipboard.SetText(_report.Text)); };
            buttons.Controls.Add(copy, 4, 0);

            Button saveTxt = new Button();
            saveTxt.Text = _text.ExportTxt;
            saveTxt.Dock = DockStyle.Fill;
            saveTxt.Click += delegate { DesktopStyle.Run(this, () => SaveReport("txt")); };
            buttons.Controls.Add(saveTxt, 5, 0);

            Button saveHtml = new Button();
            saveHtml.Text = _text.ExportHtml;
            saveHtml.Dock = DockStyle.Fill;
            saveHtml.Click += delegate { DesktopStyle.Run(this, () => SaveReport("html")); };
            buttons.Controls.Add(saveHtml, 6, 0);

            root.Controls.Add(buttons, 0, 1);

            _report = new TextBox();
            _report.Dock = DockStyle.Fill;
            _report.Multiline = true;
            _report.ScrollBars = ScrollBars.Both;
            _report.ReadOnly = true;
            _report.Font = new System.Drawing.Font("Consolas", 9f);
            root.Controls.Add(_report, 0, 2);
            DesktopStyle.Apply(this, _verifyButton);
            _files.ListChanged += delegate { _report.Clear(); };
            FormClosing += (sender, args) => { if (!_verifyButton.Enabled) args.Cancel = true; };
        }

        private void SelectFiles()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = _text.VerificationFileFilter;
            dialog.Multiselect = true;
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            AddFiles(dialog.FileNames);
        }

        private async Task VerifyFiles()
        {
            if (_files.Count == 0)
            {
                MessageBox.Show(this, _text.NoVerificationFiles, _text.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _report.Clear();
            _verifyButton.Enabled = false;
            Controls[0].Enabled = false;
            AllowDrop = false;
            try
            {
                StringBuilder builder = new StringBuilder();
                foreach (string file in _files)
                {
                    SignatureVerificationReport report = await Task.Run(delegate { return _verifier.Verify(file); });
                    builder.AppendLine(report.ToText());
                    builder.AppendLine(new string('-', 72));
                }

                _report.Text = builder.ToString();
            }
            catch (Exception ex)
            {
                AppLogger.Error("Verification failed", ex);
                _report.Text = ErrorMessageMapper.ToUserMessage(ex);
            }
            finally
            {
                AllowDrop = true;
                Controls[0].Enabled = true;
                _verifyButton.Enabled = true;
            }
        }

        private void SaveReport(string extension)
        {
            if (string.IsNullOrWhiteSpace(_report.Text))
            {
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = extension == "html" ? _text.HtmlFileFilter : _text.TextFileFilter;
            dialog.FileName = "verification-report." + extension;
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            if (extension == "html")
            {
                File.WriteAllText(dialog.FileName, BuildHtmlFromText(_report.Text), Encoding.UTF8);
            }
            else
            {
                File.WriteAllText(dialog.FileName, _report.Text, Encoding.UTF8);
            }
        }

        private static string BuildHtmlFromText(string text)
        {
            return "<!doctype html><html><head><meta charset=\"utf-8\"><title>Verification report</title></head><body><pre>"
                + System.Net.WebUtility.HtmlEncode(text)
                + "</pre></body></html>";
        }

        private void AddFile(string file)
        {
            if (IsSupported(file) && !_files.Contains(file))
            {
                _files.Add(file);
            }
        }

        private static bool IsSupported(string file)
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            return extension == ".pdf" || extension == ".sig" || extension == ".p7s";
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
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null)
            {
                AddFiles(files);
            }
        }
    }
}
