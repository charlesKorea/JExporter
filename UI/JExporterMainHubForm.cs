using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JExporter
{
    public sealed class JExporterMainHubForm : Form
    {
        private readonly Action _runExtract;
        private readonly Action _runCheck;
        private readonly Action _runMakeJson;
        private UiLanguage _lang = UiLanguage.Korean;

        private Label _title;
        private Label _subtitle;
        private Button _btn1;
        private Button _btn2;
        private Button _btn3;
        private Button _btnClose;
        private ComboBox _langCombo;

        public JExporterMainHubForm(Action runExtract, Action runCheck, Action runMakeJson)
        {
            _runExtract = runExtract;
            _runCheck = runCheck;
            _runMakeJson = runMakeJson;
            _lang = AppUiState.CurrentLanguage;

            Text = "JExporter";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(930, 540);
            MinimumSize = new Size(880, 500);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(243, 246, 250);

            Build();
            ApplyLanguage();
        }

        private void Build()
        {
            _title = new Label { Left = 22, Top = 18, Width = 600, Height = 36, Font = new Font("Segoe UI", 16f, FontStyle.Bold) };
            _subtitle = new Label { Left = 24, Top = 56, Width = 640, Height = 24, ForeColor = Color.DimGray };
            _langCombo = new ComboBox { Left = 760, Top = 22, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _langCombo.Items.AddRange(new object[] { "한국어", "中文" });
            _langCombo.SelectedIndex = _lang == UiLanguage.Chinese ? 1 : 0;
            _langCombo.SelectedIndexChanged += (s, e) =>
            {
                _lang = _langCombo.SelectedIndex == 1 ? UiLanguage.Chinese : UiLanguage.Korean;
                AppUiState.CurrentLanguage = _lang;
                ApplyLanguage();
            };

            var host = new TableLayoutPanel
            {
                Left = 20,
                Top = 100,
                Width = 890,
                Height = 360,
                ColumnCount = 3,
                RowCount = 1
            };
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));

            _btn1 = CreateTileButton(Color.FromArgb(24, 118, 210), "icon_extract.png");
            _btn2 = CreateTileButton(Color.FromArgb(0, 150, 136), "icon_check.png");
            _btn3 = CreateTileButton(Color.FromArgb(126, 87, 194), "icon_json.png");

            _btn1.Click += (s, e) => RunAndReturn(_runExtract);
            _btn2.Click += (s, e) => RunAndReturn(_runCheck);
            _btn3.Click += (s, e) => RunAndReturn(_runMakeJson);

            host.Controls.Add(_btn1, 0, 0);
            host.Controls.Add(_btn2, 1, 0);
            host.Controls.Add(_btn3, 2, 0);

            _btnClose = new Button { Left = 810, Top = 475, Width = 100, Height = 34 };
            _btnClose.Click += (s, e) => Close();

            Controls.Add(_title);
            Controls.Add(_subtitle);
            Controls.Add(_langCombo);
            Controls.Add(host);
            Controls.Add(_btnClose);
        }

        private Button CreateTileButton(Color backColor, string iconFileName)
        {
            var btn = new Button
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(8),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                TextAlign = ContentAlignment.BottomCenter,
                BackColor = backColor
            };
            btn.FlatAppearance.BorderSize = 0;

            try
            {
                string iconPath = Path.Combine(Path.GetDirectoryName(typeof(JExporterMainHubForm).Assembly.Location) ?? "", "Assets", iconFileName);
                if (File.Exists(iconPath))
                {
                    btn.Image = Image.FromFile(iconPath);
                    btn.ImageAlign = ContentAlignment.TopCenter;
                }
            }
            catch
            {
                // ignore image load
            }

            return btn;
        }

        private void RunAndReturn(Action action)
        {
            Hide();
            try
            {
                action?.Invoke();
            }
            finally
            {
                Show();
                Activate();
            }
        }

        private void ApplyLanguage()
        {
            _title.Text = UiText.T(_lang, "hub.title");
            _subtitle.Text = UiText.T(_lang, "hub.subtitle");
            _btn1.Text = UiText.T(_lang, "hub.cmd.extract");
            _btn2.Text = UiText.T(_lang, "hub.cmd.check");
            _btn3.Text = UiText.T(_lang, "hub.cmd.makejson");
            _btnClose.Text = UiText.T(_lang, "hub.close");
        }
    }
}
