using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JExporter
{
    /// <summary>CheckAFCData — Line + 단일/폴더 범위 선택.</summary>
    public sealed class CheckAfcRunSettingsForm : Form
    {
        private readonly ComboBox _lineCombo;
        private readonly RadioButton _scopeCurrent;
        private readonly RadioButton _scopeFolder;
        private readonly CheckBox _exportHtml;

        public CheckAfcRunOptions Options { get; private set; }

        public CheckAfcRunSettingsForm(UiLanguage lang, string currentFilePath)
        {
            Text = UiText.T(lang, "check.title");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ClientSize = new Size(760, 330);
            Font = new Font("Segoe UI", 9f);

            string folder = Path.GetDirectoryName(currentFilePath) ?? string.Empty;
            int dwgCount = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.dwg").Length : 1;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6,
                Padding = new Padding(20)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

            _lineCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
            _lineCombo.Items.AddRange(new object[] { "X1", "X2-PH1", "X2-PH2" });
            _lineCombo.SelectedIndex = 0;

            _scopeCurrent = new RadioButton
            {
                Text = UiText.T(lang, "cfg.scope.current"),
                Checked = true,
                AutoSize = true
            };
            _scopeFolder = new RadioButton
            {
                Text = $"{UiText.T(lang, "cfg.scope.folder")} ({dwgCount})",
                AutoSize = true
            };

            layout.Controls.Add(MakeLabeledRow(UiText.T(lang, "cfg.project"), _lineCombo), 0, 0);
            layout.Controls.Add(MakeLabeledRow(UiText.T(lang, "cfg.scope"), _scopeCurrent, _scopeFolder), 0, 1);

            var guide = new Label
            {
                Text = UiText.T(lang, "check.guide"),
                ForeColor = Color.DarkSlateGray,
                AutoSize = true,
                MaximumSize = new Size(700, 0)
            };
            _exportHtml = new CheckBox
            {
                Text = UiText.T(lang, "check.exportHtml"),
                AutoSize = true,
                Checked = true
            };
            layout.Controls.Add(_exportHtml, 0, 2);

            layout.Controls.Add(guide, 0, 3);

            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill
            };
            var ok = new Button { Text = UiText.T(lang, "cfg.ok"), Width = 100, Height = 32 };
            var cancel = new Button { Text = UiText.T(lang, "cfg.cancel"), Width = 100, Height = 32 };
            ok.Click += (s, e) => Accept();
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 5);

            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;

            UiTheme.ApplyToPlainForm(this);
        }

        private static Control MakeLabeledRow(string caption, params Control[] controls)
        {
            var p = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true
            };
            p.Controls.Add(new Label
            {
                Text = caption + ": ",
                AutoSize = true,
                Width = 140,
                TextAlign = ContentAlignment.MiddleLeft
            });
            foreach (Control c in controls)
                p.Controls.Add(c);
            return p;
        }

        private void Accept()
        {
            string project = "X1";
            if (_lineCombo.SelectedIndex == 1) project = "X2";
            else if (_lineCombo.SelectedIndex == 2) project = "X2-2";

            Options = new CheckAfcRunOptions
            {
                Project = project,
                FolderScope = _scopeFolder.Checked,
                ExportHtmlReport = _exportHtml.Checked
            };
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
