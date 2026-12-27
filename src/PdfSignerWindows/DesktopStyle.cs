using System;
using System.Drawing;
using System.Windows.Forms;
using PdfSignerWindows.Services;

namespace PdfSignerWindows
{
    internal static class DesktopStyle
    {
        private static readonly Color Ink = Color.FromArgb(29, 45, 59);
        private static readonly Color Accent = Color.FromArgb(0, 100, 104);
        private static readonly Color Line = Color.FromArgb(199, 212, 219);
        private static readonly Color Surface = Color.FromArgb(243, 247, 249);
        private static readonly Font Body = new Font("Segoe UI", 9.5f);
        private static readonly Font Heading = new Font("Segoe UI Semibold", 12f);

        public static void Apply(Form form, Button primary)
        {
            form.Font = Body;
            form.AutoScaleDimensions = new SizeF(96, 96);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            if (SystemInformation.HighContrast) return;
            form.ForeColor = Ink;
            form.BackColor = Color.White;
            StyleChildren(form, primary);
        }

        private static void StyleChildren(Control parent, Button primary)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is Button button)
                {
                    bool main = button == primary;
                    button.FlatStyle = FlatStyle.Flat;
                    button.UseVisualStyleBackColor = false;
                    button.BackColor = main ? Accent : Color.White;
                    button.ForeColor = main ? Color.White : Ink;
                    button.FlatAppearance.BorderColor = main ? Accent : Line;
                    button.FlatAppearance.MouseOverBackColor = main ? Color.FromArgb(0, 80, 85) : Surface;
                    button.FlatAppearance.MouseDownBackColor = main ? Ink : Line;
                    button.Cursor = Cursors.Hand;
                    if (button.Dock == DockStyle.None) button.Height = Math.Max(28, button.Height);
                }
                else if (control is DataGridView grid)
                {
                    grid.RowHeadersVisible = false;
                    grid.EnableHeadersVisualStyles = false;
                    grid.BackgroundColor = Surface;
                    grid.BorderStyle = BorderStyle.None;
                    grid.GridColor = Color.White;
                    grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
                    grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
                    grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(227, 236, 240);
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
                    grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
                    grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
                    grid.ColumnHeadersHeight = 32;
                    grid.DefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
                    grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(204, 239, 233);
                    grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(0, 65, 66);
                    grid.AlternatingRowsDefaultCellStyle.BackColor = Surface;
                }
                else if (control is ListBox list)
                {
                    list.IntegralHeight = false;
                    list.BorderStyle = BorderStyle.None;
                    list.BackColor = Surface;
                }
                else if (control is TextBox box)
                {
                    box.BorderStyle = BorderStyle.FixedSingle;
                    if (box.ReadOnly) box.BackColor = Surface;
                }
                else if (control is Panel || control is GroupBox)
                    StyleChildren(control, primary);
            }
        }

        public static Label Title(string text)
        {
            return new Label { Text = text, AutoSize = true, Font = Heading, Anchor = AnchorStyles.Left };
        }

        public static void Run(Form owner, Action operation)
        {
            try { operation(); }
            catch (Exception ex)
            {
                AppLogger.Error("Desktop operation failed", ex);
                MessageBox.Show(owner, ErrorMessageMapper.ToUserMessage(ex), owner.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
