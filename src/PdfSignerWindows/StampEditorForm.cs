using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using PdfSignerWindows.Models;
using PdfSignerWindows.Services;

namespace PdfSignerWindows
{
    public sealed class StampEditorForm : Form
    {
        private readonly Localization _text;
        private readonly CertificateInfo _certificate;
        private readonly string _reasonText;
        private readonly StampProfileService _profiles = new StampProfileService();
        private readonly Panel _preview = new Panel();
        private StampProfile _profile;
        private readonly CheckBox _zoom = new CheckBox { AutoSize = true, Dock = DockStyle.Bottom };
        private ComboBox _pageMode;
        private ComboBox _positionMode;
        private ComboBox _sizeMode;
        private ComboBox _templateName;
        private ComboBox _builtInProfiles;
        private NumericUpDown _specificPage;
        private NumericUpDown _x;
        private NumericUpDown _y;
        private NumericUpDown _width;
        private NumericUpDown _height;
        private NumericUpDown _fontSize;
        private NumericUpDown _minFontSize;
        private NumericUpDown _logoScale;
        private TrackBar _opacity;
        private CheckBox _autoPlace;
        private CheckBox _owner;
        private CheckBox _organization;
        private CheckBox _position;
        private CheckBox _inn;
        private CheckBox _snils;
        private CheckBox _date;
        private CheckBox _time;
        private CheckBox _serial;
        private CheckBox _thumbprint;
        private CheckBox _issuer;
        private CheckBox _reason;
        private CheckBox _signingDateTime;
        private CheckBox _customEnabled;
        private TextBox _customText;
        private TextBox _logoPath;
        private Label _coordinates;
        private Label _warning;
        private bool _loadingControls;
        private bool _draggingStamp;

        public StampEditorForm(Localization text, StampProfile profile) : this(text, profile, null, text.DefaultReason) { }

        public StampEditorForm(Localization text, StampProfile profile, CertificateInfo certificate, string reason)
        {
            _certificate = certificate;
            _reasonText = reason;
            _text = text;
            _profile = profile == null ? new StampProfile() : profile.Clone();
            _profile.Normalize();
            InitializeComponent();
            LoadProfileToControls();
        }

        public StampProfile Profile
        {
            get { return _profile; }
        }

        private void InitializeComponent()
        {
            Text = _text.StampEditorTitle;
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(960, 690);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 2;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 428));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            Controls.Add(root);

            root.Controls.Add(BuildSettingsPanel(), 0, 0);

            GroupBox previewGroup = new GroupBox();
            previewGroup.Text = _text.Preview;
            previewGroup.Dock = DockStyle.Fill;
            _preview.Dock = DockStyle.Fill;
            _preview.Paint += delegate(object sender, PaintEventArgs e) { RedrawPreview(e.Graphics); };
            _preview.MouseDown += OnPreviewMouseDown;
            _preview.MouseMove += OnPreviewMouseMove;
            _preview.MouseUp += delegate { _draggingStamp = false; };
            previewGroup.Controls.Add(_preview);
            _zoom.Text = _text.ZoomStamp;
            _zoom.CheckedChanged += delegate { _preview.Invalidate(); };
            previewGroup.Controls.Add(_zoom);
            _preview.Resize += delegate { _preview.Invalidate(); };
            root.Controls.Add(previewGroup, 1, 0);

            FlowLayoutPanel bottom = new FlowLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.FlowDirection = FlowDirection.RightToLeft;

            Button ok = new Button();
            ok.Text = "OK";
            ok.Width = 90;
            ok.Click += delegate
            {
                ReadProfileFromControls();
                DialogResult = DialogResult.OK;
                Close();
            };
            bottom.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = _text.Cancel;
            cancel.Width = 90;
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            bottom.Controls.Add(cancel);
            root.Controls.Add(bottom, 0, 1);
            root.SetColumnSpan(bottom, 2);
            DesktopStyle.Apply(this, ok);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        private Control BuildSettingsPanel()
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.AutoScroll = true;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Top;
            layout.AutoSize = true;
            layout.ColumnCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.Controls.Add(layout);

            _builtInProfiles = AddCombo(layout, _text.BuiltInProfile, new[] { UiText.Template(StampTemplateName.GostMinimal), UiText.Template(StampTemplateName.GostStandard), UiText.Template(StampTemplateName.GostDetailed) });
            _builtInProfiles.SelectedIndexChanged += delegate { ApplyBuiltInProfile(); };

            Button load = AddButton(layout, _text.LoadProfile);
            load.Click += delegate { DesktopStyle.Run(this, LoadProfileFile); };
            Button save = AddButton(layout, _text.SaveProfile);
            save.Click += delegate { DesktopStyle.Run(this, SaveProfileFile); };
            Button resetPosition = AddButton(layout, _text.ResetStampPosition);
            resetPosition.Click += delegate
            {
                _autoPlace.Checked = false;
                _positionMode.SelectedItem = UiText.PositionMode(StampPositionMode.BottomRight);
                _x.Value = 36;
                _y.Value = 36;
                UpdatePreview();
            };

            _templateName = AddCombo(layout, _text.StampTemplate, new[] { UiText.Template(StampTemplateName.GostMinimal), UiText.Template(StampTemplateName.GostStandard), UiText.Template(StampTemplateName.GostDetailed), UiText.Template(StampTemplateName.Custom) });
            _pageMode = AddCombo(layout, _text.StampPages, new[] { UiText.PageMode(StampPageMode.First), UiText.PageMode(StampPageMode.Last), UiText.PageMode(StampPageMode.All), UiText.PageMode(StampPageMode.Specific) });
            _specificPage = AddNumber(layout, _text.SpecificPage, 1, 999, 1);
            _positionMode = AddCombo(layout, _text.StampPosition, new[] { UiText.PositionMode(StampPositionMode.TopLeft), UiText.PositionMode(StampPositionMode.TopRight), UiText.PositionMode(StampPositionMode.BottomLeft), UiText.PositionMode(StampPositionMode.BottomRight), UiText.PositionMode(StampPositionMode.Custom) });
            _x = AddNumber(layout, "X", 0, 2000, 36);
            _y = AddNumber(layout, "Y", 0, 2000, 36);
            AddLabel(layout, _text.StampCoordinates);
            _coordinates = new Label();
            _coordinates.Dock = DockStyle.Fill;
            _coordinates.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(_coordinates, 1, layout.RowCount - 1);
            _sizeMode = AddCombo(layout, _text.StampSize, new[] { UiText.SizeMode(StampSizeMode.Minimal), UiText.SizeMode(StampSizeMode.Standard), UiText.SizeMode(StampSizeMode.Detailed), UiText.SizeMode(StampSizeMode.Custom) });
            _width = AddNumber(layout, _text.WidthMm, 60, 200, 90);
            _height = AddNumber(layout, _text.HeightMm, 20, 100, 35);
            _fontSize = AddNumber(layout, _text.FontSize, 6, 16, 7);
            _fontSize.DecimalPlaces = 1;
            _fontSize.Increment = 0.5M;
            _minFontSize = AddNumber(layout, _text.MinFontSize, 6, 16, 7);
            _minFontSize.DecimalPlaces = 1;
            _minFontSize.Increment = 0.5M;

            AddLabel(layout, _text.Opacity);
            layout.RowStyles[layout.RowCount - 1].Height = 48;
            _opacity = new TrackBar();
            _opacity.Minimum = 0;
            _opacity.Maximum = 100;
            _opacity.TickFrequency = 10;
            _opacity.Dock = DockStyle.Fill;
            _opacity.ValueChanged += delegate { UpdatePreview(); };
            layout.Controls.Add(_opacity, 1, layout.RowCount - 1);

            _autoPlace = AddCheck(layout, _text.AutoPlaceStamp);
            _owner = AddCheck(layout, _text.IncludeOwner);
            _organization = AddCheck(layout, _text.IncludeOrganization);
            _position = AddCheck(layout, _text.IncludePosition);
            _inn = AddCheck(layout, _text.IncludeInn);
            _snils = AddCheck(layout, _text.IncludeSnils);
            _date = AddCheck(layout, _text.IncludeDate);
            _time = AddCheck(layout, _text.IncludeTime);
            _serial = AddCheck(layout, _text.IncludeSerial);
            _thumbprint = AddCheck(layout, _text.IncludeThumbprint);
            _issuer = AddCheck(layout, _text.IncludeIssuer);
            _reason = AddCheck(layout, _text.IncludeReason);
            _signingDateTime = AddCheck(layout, _text.IncludeSigningDateTime);
            _signingDateTime.Enabled = false;
            _customEnabled = AddCheck(layout, _text.IncludeCustomText);

            AddLabel(layout, _text.CustomText);
            layout.RowStyles[layout.RowCount - 1].Height = 82;
            _customText = new TextBox { ScrollBars = ScrollBars.Vertical };
            _customText.Multiline = true;
            _customText.Height = 70;
            _customText.Dock = DockStyle.Fill;
            _customText.TextChanged += delegate { UpdatePreview(); };
            layout.Controls.Add(_customText, 1, layout.RowCount - 1);

            AddLabel(layout, _text.LogoPath);
            layout.RowStyles[layout.RowCount - 1].Height = 42;
            TableLayoutPanel logoPanel = new TableLayoutPanel();
            logoPanel.Dock = DockStyle.Fill;
            logoPanel.ColumnCount = 3;
            logoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            logoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
            logoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
            _logoPath = new TextBox();
            _logoPath.Dock = DockStyle.Fill;
            _logoPath.ReadOnly = true;
            logoPanel.Controls.Add(_logoPath, 0, 0);
            Button chooseLogo = new Button();
            chooseLogo.Text = _text.ChooseLogo;
            chooseLogo.Dock = DockStyle.Fill;
            chooseLogo.Click += delegate { ChooseLogo(); };
            logoPanel.Controls.Add(chooseLogo, 1, 0);
            Button removeLogo = new Button();
            removeLogo.Text = _text.RemoveLogo;
            removeLogo.Dock = DockStyle.Fill;
            removeLogo.Click += delegate { _logoPath.Text = string.Empty; UpdatePreview(); };
            logoPanel.Controls.Add(removeLogo, 2, 0);
            layout.Controls.Add(logoPanel, 1, layout.RowCount - 1);
            _logoScale = AddNumber(layout, _text.LogoScale, 10, 300, 100);

            layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            _warning = new Label();
            _warning.Dock = DockStyle.Fill;
            _warning.ForeColor = Color.FromArgb(180, 40, 30);
            _warning.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(_warning, 0, layout.RowCount - 1);
            layout.SetColumnSpan(_warning, 2);

            return panel;
        }

        private Label AddLabel(TableLayoutPanel layout, string text)
        {
            layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            Label label = new Label();
            label.Text = text;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Dock = DockStyle.Fill;
            layout.Controls.Add(label, 0, layout.RowCount - 1);
            return label;
        }

        private ComboBox AddCombo(TableLayoutPanel layout, string label, string[] values)
        {
            AddLabel(layout, label);
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Dock = DockStyle.Fill;
            combo.Items.AddRange(values);
            combo.SelectedIndexChanged += delegate { UpdatePreview(); };
            layout.Controls.Add(combo, 1, layout.RowCount - 1);
            return combo;
        }

        private NumericUpDown AddNumber(TableLayoutPanel layout, string label, decimal min, decimal max, decimal value)
        {
            AddLabel(layout, label);
            NumericUpDown number = new NumericUpDown();
            number.Minimum = min;
            number.Maximum = max;
            number.Value = value;
            number.Dock = DockStyle.Fill;
            number.ValueChanged += delegate { UpdatePreview(); };
            layout.Controls.Add(number, 1, layout.RowCount - 1);
            return number;
        }

        private CheckBox AddCheck(TableLayoutPanel layout, string text)
        {
            layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            CheckBox check = new CheckBox();
            check.Text = text;
            check.Dock = DockStyle.Fill;
            check.CheckedChanged += delegate { UpdatePreview(); };
            layout.Controls.Add(check, 0, layout.RowCount - 1);
            layout.SetColumnSpan(check, 2);
            return check;
        }

        private Button AddButton(TableLayoutPanel layout, string text)
        {
            layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            Button button = new Button();
            button.Text = text;
            button.Dock = DockStyle.Fill;
            layout.Controls.Add(button, 0, layout.RowCount - 1);
            layout.SetColumnSpan(button, 2);
            return button;
        }

        private void LoadProfileToControls()
        {
            _loadingControls = true;
            try
            {
                _builtInProfiles.SelectedIndex = _builtInProfiles.Items.IndexOf(_profile.Name);
                _templateName.SelectedItem = UiText.Template(_profile.TemplateName);
                _pageMode.SelectedItem = UiText.PageMode(_profile.PageMode);
                _specificPage.Value = _profile.SpecificPage;
                _positionMode.SelectedItem = UiText.PositionMode(_profile.PositionMode);
                _sizeMode.SelectedItem = ToEditorSize(_profile.SizeMode);
                _x.Value = (decimal)_profile.X;
                _y.Value = (decimal)_profile.Y;
                _width.Value = Clamp(_profile.WidthMm, _width.Minimum, _width.Maximum);
                _height.Value = Clamp(_profile.HeightMm, _height.Minimum, _height.Maximum);
                _fontSize.Value = Clamp((decimal)_profile.FontSize, _fontSize.Minimum, _fontSize.Maximum);
                _minFontSize.Value = Clamp((decimal)_profile.MinFontSize, _minFontSize.Minimum, _minFontSize.Maximum);
                _opacity.Value = _profile.OpacityPercent;
                _autoPlace.Checked = _profile.AutoPlace;
                _owner.Checked = _profile.IncludeOwner;
                _organization.Checked = _profile.IncludeOrganization;
                _position.Checked = _profile.IncludePosition;
                _inn.Checked = _profile.IncludeInn;
                _snils.Checked = _profile.IncludeSnils;
                _date.Checked = _profile.IncludeDate;
                _time.Checked = _profile.IncludeTime;
                _serial.Checked = _profile.IncludeSerialNumber;
                _thumbprint.Checked = _profile.IncludeThumbprint;
                _issuer.Checked = _profile.IncludeIssuer;
                _reason.Checked = _profile.IncludeReason;
                _signingDateTime.Checked = _profile.IncludeSigningDateTime;
                _customEnabled.Checked = _profile.IncludeCustomText;
                _customText.Text = _profile.CustomText ?? string.Empty;
                _logoPath.Text = _profile.LogoPath ?? string.Empty;
                _logoScale.Value = Clamp((decimal)_profile.LogoScalePercent, _logoScale.Minimum, _logoScale.Maximum);
            }
            finally
            {
                _loadingControls = false;
            }

            UpdatePreview();
        }

        private void ReadProfileFromControls()
        {
            _profile.TemplateName = UiText.ParseByText(Convert.ToString(_templateName.SelectedItem), UiText.Template, StampTemplateName.GostStandard);
            _profile.PageMode = UiText.ParseByText(Convert.ToString(_pageMode.SelectedItem), UiText.PageMode, StampPageMode.Last);
            _profile.SpecificPage = (int)_specificPage.Value;
            _profile.PositionMode = UiText.ParseByText(Convert.ToString(_positionMode.SelectedItem), UiText.PositionMode, StampPositionMode.BottomRight);
            _profile.SizeMode = ParseEditorSize(Convert.ToString(_sizeMode.SelectedItem));
            _profile.X = (float)_x.Value;
            _profile.Y = (float)_y.Value;
            _profile.WidthMm = (float)_width.Value;
            _profile.HeightMm = (float)_height.Value;
            _profile.FontSize = (float)_fontSize.Value;
            _profile.MinFontSize = (float)_minFontSize.Value;
            _profile.OpacityPercent = _opacity.Value;
            _profile.AutoPlace = _autoPlace.Checked;
            _profile.IncludeOwner = _owner.Checked;
            _profile.IncludeOrganization = _organization.Checked;
            _profile.IncludePosition = _position.Checked;
            _profile.IncludeInn = _inn.Checked;
            _profile.IncludeSnils = _snils.Checked;
            _profile.IncludeDate = _date.Checked;
            _profile.IncludeTime = _time.Checked;
            _profile.IncludeSerialNumber = _serial.Checked;
            _profile.IncludeThumbprint = _thumbprint.Checked;
            _profile.IncludeIssuer = _issuer.Checked;
            _profile.IncludeReason = _reason.Checked;
            _profile.IncludeSigningDateTime = _signingDateTime.Checked;
            _profile.IncludeCustomText = _customEnabled.Checked;
            _profile.CustomText = _customText.Text;
            _profile.LogoPath = _logoPath == null ? string.Empty : _logoPath.Text;
            _profile.LogoScalePercent = _logoScale == null ? 100 : (int)_logoScale.Value;
            _profile.Normalize();
        }

        private void UpdatePreview()
        {
            if (_loadingControls || _templateName == null || _templateName.SelectedItem == null || _pageMode == null || _pageMode.SelectedItem == null || _positionMode.SelectedItem == null || _sizeMode.SelectedItem == null)
            {
                return;
            }

            ReadProfileFromControls();
            StampValidationResult validation = StampLayoutValidator.Validate(_profile, StampTextBuilder.Build(_profile, _certificate, _reasonText, DateTime.Now));
            string logoWarning = !string.IsNullOrWhiteSpace(_profile.LogoPath) && !File.Exists(_profile.LogoPath) ? _text.LogoMissing : string.Empty;
            if (!validation.IsValid)
            {
                _warning.Text = JoinWarnings(string.Join(" ", validation.Errors), logoWarning);
            }
            else if (validation.HasWarnings)
            {
                _warning.Text = JoinWarnings(string.Join(" ", validation.Warnings), logoWarning);
            }
            else
            {
                _warning.Text = logoWarning;
            }
            UpdateCoordinatesLabel();
            _owner.Enabled = _serial.Enabled = _profile.TemplateName == StampTemplateName.Custom;
            if (!_owner.Enabled) _owner.Checked = _serial.Checked = true;
            _specificPage.Enabled = _profile.PageMode == StampPageMode.Specific;
            _width.Enabled = _height.Enabled = _profile.SizeMode == StampSizeMode.Custom;
            _width.Value = (decimal)_profile.WidthMm;
            _height.Value = (decimal)_profile.HeightMm;
            _x.Enabled = _y.Enabled = _profile.PositionMode == StampPositionMode.Custom && !_profile.AutoPlace;
            _preview.Invalidate();
        }

        private static string JoinWarnings(string first, string second)
        {
            if (string.IsNullOrWhiteSpace(first))
            {
                return second ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(second))
            {
                return first;
            }

            return first + " " + second;
        }

        private void UpdateCoordinatesLabel()
        {
            if (_coordinates == null || _profile == null)
            {
                return;
            }

            float xMm = StampProfile.PointsToMm(_profile.X);
            float yMm = StampProfile.PointsToMm(_profile.Y);
            string unit = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? "мм" : "mm";
            _coordinates.Text = string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                "X {0:0.#} {4} / {1:0.#} pt; Y {2:0.#} {4} / {3:0.#} pt",
                xMm,
                _profile.X,
                yMm,
                _profile.Y, unit);
        }

        private void RedrawPreview(Graphics graphics)
        {
            string text = StampTextBuilder.Build(_profile, _certificate, _reasonText, DateTime.Now);
            StampPreviewRenderer.Draw(graphics, _preview.ClientRectangle, _profile, text, _zoom.Checked);
        }

        private void ApplyBuiltInProfile()
        {
            if (_loadingControls) return;
            string selected = Convert.ToString(_builtInProfiles.SelectedItem);
            foreach (StampProfile profile in _profiles.BuiltInProfiles())
            {
                if (string.Equals(profile.Name, selected, StringComparison.OrdinalIgnoreCase))
                {
                    _profile = profile.Clone();
                    LoadProfileToControls();
                    return;
                }
            }
        }

        private void LoadProfileFile()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = _text.JsonFileFilter;
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            _profile = _profiles.LoadProfile(dialog.FileName, true);
            LoadProfileToControls();
        }

        private void SaveProfileFile()
        {
            ReadProfileFromControls();
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = _text.JsonFileFilter;
            dialog.FileName = string.IsNullOrWhiteSpace(_profile.Name) ? "stamp-profile.json" : _profile.Name + ".json";
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _profiles.SaveProfile(dialog.FileName, _profile);
            }
        }

        private void ChooseLogo()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = _text.LogoFileFilter;
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                FileInfo file = new FileInfo(dialog.FileName);
                if (file.Length > 1024 * 1024)
                {
                    MessageBox.Show(this, _text.LogoTooLarge, _text.StampEditorTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _logoPath.Text = dialog.FileName;
                UpdatePreview();
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to choose logo", ex);
                MessageBox.Show(this, ErrorMessageMapper.ToUserMessage(ex), _text.StampEditorTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnPreviewMouseDown(object sender, MouseEventArgs e)
        {
            if (!_zoom.Checked && e.Button == MouseButtons.Left)
            {
                _draggingStamp = true;
                MoveStampToPreviewPoint(e.Location);
            }
        }

        private void OnPreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (_draggingStamp)
            {
                MoveStampToPreviewPoint(e.Location);
            }
        }

        private void MoveStampToPreviewPoint(Point point)
        {
            Rectangle page = PreviewPageRectangle();
            if (!page.Contains(point))
            {
                return;
            }

            ReadProfileFromControls();
            float scale = Math.Min(page.Width / 595f, page.Height / 842f);
            float width = _profile.Width * scale;
            float height = _profile.Height * scale;
            float x = (point.X - page.Left - width / 2f) / scale;
            float y = (page.Bottom - point.Y - height / 2f) / scale;
            _autoPlace.Checked = false;
            _positionMode.SelectedItem = UiText.PositionMode(StampPositionMode.Custom);
            _x.Value = Clamp((decimal)Math.Max(0, x), _x.Minimum, _x.Maximum);
            _y.Value = Clamp((decimal)Math.Max(0, y), _y.Minimum, _y.Maximum);
            UpdatePreview();
        }

        private Rectangle PreviewPageRectangle()
        {
            return StampPreviewRenderer.PageBounds(_preview.ClientRectangle);
        }

        private static StampSizeMode ParseEditorSize(string value)
        {
            if (string.Equals(value, UiText.SizeMode(StampSizeMode.Minimal), StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Minimal", StringComparison.OrdinalIgnoreCase)) return StampSizeMode.Minimal;
            if (string.Equals(value, UiText.SizeMode(StampSizeMode.Standard), StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Standard", StringComparison.OrdinalIgnoreCase)) return StampSizeMode.Standard;
            if (string.Equals(value, UiText.SizeMode(StampSizeMode.Detailed), StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Detailed", StringComparison.OrdinalIgnoreCase)) return StampSizeMode.Detailed;
            return StampSizeMode.Custom;
        }

        private static string ToEditorSize(StampSizeMode mode)
        {
            if (mode == StampSizeMode.Small || mode == StampSizeMode.Minimal) return UiText.SizeMode(StampSizeMode.Minimal);
            if (mode == StampSizeMode.Large || mode == StampSizeMode.Detailed) return UiText.SizeMode(StampSizeMode.Detailed);
            if (mode == StampSizeMode.Custom) return UiText.SizeMode(StampSizeMode.Custom);
            return UiText.SizeMode(StampSizeMode.Standard);
        }

        private static decimal Clamp(float value, decimal min, decimal max)
        {
            decimal result = (decimal)value;
            if (result < min) return min;
            if (result > max) return max;
            return result;
        }

        private static decimal Clamp(decimal value, decimal min, decimal max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
