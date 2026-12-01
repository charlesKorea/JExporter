using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JExporter
{
    public sealed class MLinkRunSettingsForm : Form
    {
        private readonly ComboBox _lineCombo;
        private readonly RadioButton _scopeCurrent;
        private readonly RadioButton _scopeFolder;
        private readonly RadioButton _modeFull;
        private readonly RadioButton _modeDiff;
        private readonly CheckBox _rawCheck;
        private readonly ComboBox _pathCombo;

        public MLinkRunOptions Options { get; private set; }

        public MLinkRunSettingsForm(UiLanguage lang, string currentFilePath)
        {
            Text = UiText.T(lang, "cfg.title");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ClientSize = new Size(820, 520);
            MinimumSize = new Size(780, 480);
            Font = new Font("Segoe UI", 9f);

            string folder = Path.GetDirectoryName(currentFilePath) ?? string.Empty;
            int dwgCount = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.dwg").Length : 1;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 7,
                Padding = new Padding(20)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // line
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // scope
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // export path
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150)); // mode vertical
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // raw
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52)); // buttons

            _lineCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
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

            _pathCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
            _pathCombo.Items.AddRange(new object[] { "CAD", "DLL" });
            _pathCombo.SelectedIndex = 0;

            _modeFull = new RadioButton
            {
                Text = UiText.T(lang, "cfg.mode.full"),
                AutoSize = true,
                MaximumSize = new Size(740, 0)
            };
            _modeDiff = new RadioButton
            {
                Text = UiText.T(lang, "cfg.mode.diff"),
                AutoSize = true,
                Checked = true,
                MaximumSize = new Size(740, 0)
            };

            var modePanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(0)
            };
            modePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            modePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            modePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            modePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            modePanel.Controls.Add(new Label
            {
                Text = UiText.T(lang, "cfg.mode") + ":",
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            }, 0, 0);
            modePanel.Controls.Add(_modeFull, 0, 1);
            modePanel.Controls.Add(_modeDiff, 0, 2);
            modePanel.Controls.Add(new Label
            {
                Text = UiText.T(lang, "cfg.frm.guide"),
                ForeColor = Color.DarkRed,
                AutoSize = true,
                MaximumSize = new Size(760, 0),
                Padding = new Padding(18, 2, 0, 0)
            }, 0, 3);

            _rawCheck = new CheckBox
            {
                Text = $"{UiText.T(lang, "cfg.raw")} ({UiText.T(lang, "cfg.raw.off")})",
                AutoSize = true,
                Checked = false,
                MaximumSize = new Size(760, 0)
            };

            root.Controls.Add(MakeLabeledRow(UiText.T(lang, "cfg.project"), _lineCombo), 0, 0);
            root.Controls.Add(MakeLabeledRow(UiText.T(lang, "cfg.scope"), _scopeCurrent, _scopeFolder), 0, 1);
            root.Controls.Add(MakeLabeledRow(UiText.T(lang, "cfg.exportpath"), _pathCombo), 0, 2);
            root.Controls.Add(modePanel, 0, 3);
            root.Controls.Add(_rawCheck, 0, 4);

            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill
            };
            var ok = new Button { Text = UiText.T(lang, "cfg.ok"), Width = 110, Height = 32 };
            var cancel = new Button { Text = UiText.T(lang, "cfg.cancel"), Width = 110, Height = 32 };
            ok.Click += (s, e) => Accept();
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            root.Controls.Add(buttons, 0, 6);

            Controls.Add(root);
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

            Options = new MLinkRunOptions
            {
                Project = project,
                FolderScope = _scopeFolder.Checked,
                ExtractionMode = _modeFull.Checked ? MLinkExtractionMode.Full : MLinkExtractionMode.ChangedOnly,
                ExportRawFrmCompareExcel = _rawCheck.Checked,
                ExportPathMode = _pathCombo.SelectedIndex == 1
                    ? MLinkExportPathMode.DllDirectory
                    : MLinkExportPathMode.CadFileDirectory
            };

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
