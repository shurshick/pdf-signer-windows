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
        private readonly StampProfileService _profiles = new StampProfileService();
        private readonly Panel _preview = new Panel();
        private StampProfile _profile;
        private ComboBox _pageMode;
        private ComboBox _positionMode;
        private ComboBox _sizeMode;
        private ComboBox _builtInProfiles;
        private NumericUpDown _specificPage;
        private NumericUpDown _x;
        private NumericUpDown _y;
        private NumericUpDown _width;
        private NumericUpDown _height;
        private TrackBar _opacity;
        private CheckBox _owner;
        private CheckBox _organization;
        private CheckBox _date;
        private CheckBox _time;
        private CheckBox _serial;
        private CheckBox _thumbprint;
        private CheckBox _reason;
        private CheckBox _customEnabled;
        private TextBox _customText;
        private bool _loadingControls;

        public StampEditorForm(Localization text, StampProfile profile)
        {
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
            MinimumSize = new Size(860, 620);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 2;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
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
            previewGroup.Controls.Add(_preview);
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
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.Controls.Add(layout);

            _builtInProfiles = AddCombo(layout, _text.BuiltInProfile, new[] { "Default", "Minimal", "Corporate" });
            _builtInProfiles.SelectedIndexChanged += delegate { ApplyBuiltInProfile(); };

            Button load = AddButton(layout, _text.LoadProfile);
            load.Click += delegate { LoadProfileFile(); };
            Button save = AddButton(layout, _text.SaveProfile);
            save.Click += delegate { SaveProfileFile(); };

            _pageMode = AddCombo(layout, _text.StampPages, Enum.GetNames(typeof(StampPageMode)));
            _specificPage = AddNumber(layout, _text.SpecificPage, 1, 999, 1);
            _positionMode = AddCombo(layout, _text.StampPosition, Enum.GetNames(typeof(StampPositionMode)));
            _x = AddNumber(layout, "X", 0, 2000, 36);
            _y = AddNumber(layout, "Y", 0, 2000, 36);
            _sizeMode = AddCombo(layout, _text.StampSize, Enum.GetNames(typeof(StampSizeMode)));
            _width = AddNumber(layout, _text.Width, 120, 600, 220);
            _height = AddNumber(layout, _text.Height, 54, 300, 94);

            AddLabel(layout, _text.Opacity);
            _opacity = new TrackBar();
            _opacity.Minimum = 0;
            _opacity.Maximum = 100;
            _opacity.TickFrequency = 10;
            _opacity.Dock = DockStyle.Fill;
            _opacity.ValueChanged += delegate { UpdatePreview(); };
            layout.Controls.Add(_opacity, 1, layout.RowCount - 1);

            _owner = AddCheck(layout, _text.IncludeOwner);
            _organization = AddCheck(layout, _text.IncludeOrganization);
            _date = AddCheck(layout, _text.IncludeDate);
            _time = AddCheck(layout, _text.IncludeTime);
            _serial = AddCheck(layout, _text.IncludeSerial);
            _thumbprint = AddCheck(layout, _text.IncludeThumbprint);
            _reason = AddCheck(layout, _text.IncludeReason);
            _customEnabled = AddCheck(layout, _text.IncludeCustomText);

            AddLabel(layout, _text.CustomText);
            _customText = new TextBox();
            _customText.Multiline = true;
            _customText.Height = 70;
            _customText.Dock = DockStyle.Fill;
            _customText.TextChanged += delegate { UpdatePreview(); };
            layout.Controls.Add(_customText, 1, layout.RowCount - 1);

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
                _pageMode.SelectedItem = _profile.PageMode.ToString();
                _specificPage.Value = _profile.SpecificPage;
                _positionMode.SelectedItem = _profile.PositionMode.ToString();
                _sizeMode.SelectedItem = _profile.SizeMode.ToString();
                _x.Value = (decimal)_profile.X;
                _y.Value = (decimal)_profile.Y;
                _width.Value = (decimal)_profile.Width;
                _height.Value = (decimal)_profile.Height;
                _opacity.Value = _profile.OpacityPercent;
                _owner.Checked = _profile.IncludeOwner;
                _organization.Checked = _profile.IncludeOrganization;
                _date.Checked = _profile.IncludeDate;
                _time.Checked = _profile.IncludeTime;
                _serial.Checked = _profile.IncludeSerialNumber;
                _thumbprint.Checked = _profile.IncludeThumbprint;
                _reason.Checked = _profile.IncludeReason;
                _customEnabled.Checked = _profile.IncludeCustomText;
                _customText.Text = _profile.CustomText ?? string.Empty;
            }
            finally
            {
                _loadingControls = false;
            }

            UpdatePreview();
        }

        private void ReadProfileFromControls()
        {
            _profile.PageMode = (StampPageMode)Enum.Parse(typeof(StampPageMode), Convert.ToString(_pageMode.SelectedItem));
            _profile.SpecificPage = (int)_specificPage.Value;
            _profile.PositionMode = (StampPositionMode)Enum.Parse(typeof(StampPositionMode), Convert.ToString(_positionMode.SelectedItem));
            _profile.SizeMode = (StampSizeMode)Enum.Parse(typeof(StampSizeMode), Convert.ToString(_sizeMode.SelectedItem));
            _profile.X = (float)_x.Value;
            _profile.Y = (float)_y.Value;
            _profile.Width = (float)_width.Value;
            _profile.Height = (float)_height.Value;
            _profile.OpacityPercent = _opacity.Value;
            _profile.IncludeOwner = _owner.Checked;
            _profile.IncludeOrganization = _organization.Checked;
            _profile.IncludeDate = _date.Checked;
            _profile.IncludeTime = _time.Checked;
            _profile.IncludeSerialNumber = _serial.Checked;
            _profile.IncludeThumbprint = _thumbprint.Checked;
            _profile.IncludeReason = _reason.Checked;
            _profile.IncludeCustomText = _customEnabled.Checked;
            _profile.CustomText = _customText.Text;
            _profile.Normalize();
        }

        private void UpdatePreview()
        {
            if (_loadingControls || _pageMode == null || _pageMode.SelectedItem == null || _positionMode.SelectedItem == null || _sizeMode.SelectedItem == null)
            {
                return;
            }

            ReadProfileFromControls();
            _preview.Invalidate();
        }

        private void RedrawPreview(Graphics graphics)
        {
            string text = StampTextBuilder.Build(_profile, null, _text.DefaultReason, DateTime.Now);
            StampPreviewRenderer.Draw(graphics, _preview.ClientRectangle, _profile, text);
        }

        private void ApplyBuiltInProfile()
        {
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

            _profile = _profiles.LoadProfile(dialog.FileName);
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
    }
}
