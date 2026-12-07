using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

using JLic;

using MetroFramework;
using MetroFramework.Controls;
using MetroFramework.Drawing;
using MetroFramework.Forms;
using MetroFramework.Interfaces;

namespace JExporter
{
    /// <summary>
    /// JExporter 메뉴판. jsearchmk UIForm 과 같은 MetroFramework 탭 구성이다.
    /// 탭 순서: 작업, Help, Release Note, Setting. Setting 이 항상 맨 뒤다.
    /// </summary>
    public sealed class JExporterMainHubForm : MetroForm
    {
        private const int TabHeight = 38;
        private const bool HubExtractEnabled = false;
        private const bool HubMakeJsonEnabled = false;

        private readonly Action _runExtract;
        private readonly Action _runCheck;
        private readonly Action _runMakeJson;

        private MetroTabControl _tabs;
        private MetroTabPage _pageWork;
        private MetroTabPage _pageHelp;
        private MetroTabPage _pageRelease;
        private MetroTabPage _pageSetting;
        private int _hotTabIndex = -1;

        private Label _workHint;
        private MetroTile _tileExtract;
        private MetroTile _tileCheck;
        private MetroTile _tileJson;
        private Label _descExtract;
        private Label _descCheck;
        private Label _descJson;

        private DocPane _help;
        private DocPane _release;

        private Label _lblLanguage;
        private Label _lblTheme;
        private Label _lblAccent;
        private Label _lblLicense;
        private MetroComboBox _comboLanguage;
        private MetroComboBox _comboTheme;
        private MetroComboBox _comboAccent;
        private Label _licenseInfo;
        private MetroButton _btnLogs;
        private MetroButton _btnRecheck;
        private Label _settingSaved;

        private Panel _footer;
        private Label _status;
        private MetroButton _btnClose;

        private bool _loading;
        private Font _uiFont;
        private Font _tabFont;
        private Font _descFont;

        public JExporterMainHubForm(Action runExtract, Action runCheck, Action runMakeJson)
        {
            _runExtract = runExtract;
            _runCheck = runCheck;
            _runMakeJson = runMakeJson;

            Text = "JExporter";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1000, 640);
            MinimumSize = new Size(900, 560);
            Resizable = true;
            ShadowType = MetroFormShadowType.None;
            Padding = new Padding(20, 64, 20, 12);

            _loading = true;
            Build();
            ApplyLanguage();
            ApplyTheme();
            _loading = false;
        }

        private void Build()
        {
            _tabs = new MetroTabControl
            {
                Dock = DockStyle.Fill,
                SizeMode = TabSizeMode.Fixed,
                ItemSize = new Size(160, TabHeight),
                UseSelectable = true,
            };
            _tabs.CustomPaintForeground += OnTabCaption;
            _tabs.MouseMove += OnTabMouseMove;
            _tabs.MouseLeave += OnTabMouseLeave;
            _tabs.Resize += (s, e) => ApplyEqualTabWidths();

            _pageWork = NewPage("pageWork");
            _pageHelp = NewPage("pageHelp");
            _pageRelease = NewPage("pageRelease");
            _pageSetting = NewPage("pageSetting");
            _tabs.TabPages.Add(_pageWork);
            _tabs.TabPages.Add(_pageHelp);
            _tabs.TabPages.Add(_pageRelease);
            _tabs.TabPages.Add(_pageSetting);

            BuildWorkPage();
            _help = new DocPane(_pageHelp, HelpContent.Topics);
            _release = new DocPane(_pageRelease, ReleaseNotes.Entries);
            BuildSettingPage();
            BuildFooter();

            Controls.Add(_footer);
            Controls.Add(_tabs);
            _tabs.BringToFront();
            _tabs.SelectedIndex = 0;
        }

        private MetroTabPage NewPage(string name)
        {
            var page = new MetroTabPage { Name = name, Padding = new Padding(12) };
            page.Paint += OnPagePaint;
            return page;
        }

        // ───────────── 작업 ─────────────

        private void BuildWorkPage()
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 3,
                BackColor = Color.Transparent,
                Padding = new Padding(4),
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 38));

            _workHint = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
            grid.Controls.Add(_workHint, 0, 0);
            grid.SetColumnSpan(_workHint, 3);

            _tileExtract = NewTile(MetroColorStyle.Blue, "icon_extract.png", _runExtract);
            _tileCheck = NewTile(MetroColorStyle.Teal, "icon_check.png", _runCheck);
            _tileJson = NewTile(MetroColorStyle.Purple, "icon_json.png", _runMakeJson);
            grid.Controls.Add(_tileExtract, 0, 1);
            grid.Controls.Add(_tileCheck, 1, 1);
            grid.Controls.Add(_tileJson, 2, 1);

            _descExtract = NewDescription();
            _descCheck = NewDescription();
            _descJson = NewDescription();
            grid.Controls.Add(_descExtract, 0, 2);
            grid.Controls.Add(_descCheck, 1, 2);
            grid.Controls.Add(_descJson, 2, 2);

            _pageWork.Controls.Add(grid);
            ApplyHubCommandAvailability();
        }

        private void ApplyHubCommandAvailability()
        {
            SetCommandTileEnabled(_tileExtract, HubExtractEnabled);
            SetCommandTileEnabled(_tileCheck, true);
            SetCommandTileEnabled(_tileJson, HubMakeJsonEnabled);
        }

        private static void SetCommandTileEnabled(MetroTile tile, bool enabled)
        {
            if (tile == null)
                return;
            tile.Enabled = enabled;
            tile.UseSelectable = enabled;
        }

        private MetroTile NewTile(MetroColorStyle color, string iconFileName, Action action)
        {
            var tile = new MetroTile
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(8),
                Style = color,
                TileTextFontSize = MetroTileTextSize.Tall,
                TileTextFontWeight = MetroTileTextWeight.Bold,
                UseSelectable = true,
                UseStyleColors = false,
            };
            tile.Tag = color;

            try
            {
                string dir = Path.GetDirectoryName(typeof(JExporterMainHubForm).Assembly.Location) ?? string.Empty;
                string iconPath = Path.Combine(dir, "Assets", iconFileName);
                if (File.Exists(iconPath))
                {
                    tile.TileImage = Image.FromFile(iconPath);
                    tile.TileImageAlign = ContentAlignment.MiddleCenter;
                    tile.UseTileImage = true;
                }
            }
            catch (Exception ex)
            {
                Logger.StartupWarn("Hub", $"타일 아이콘을 읽지 못했습니다: {iconFileName} ({ex.Message})");
            }

            tile.Click += (s, e) => RunAndReturn(action);
            return tile;
        }

        private static Label NewDescription()
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(12, 4, 12, 4),
                TextAlign = ContentAlignment.TopLeft,
                BackColor = Color.Transparent,
            };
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
                RefreshLicenseInfo();
            }
        }

        // ───────────── Setting ─────────────

        private void BuildSettingPage()
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 8,
                BackColor = Color.Transparent,
                Padding = new Padding(8),
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int rowIndex = 0; rowIndex < 3; rowIndex++)
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _lblLanguage = NewFieldLabel();
            _comboLanguage = NewCombo();
            _comboLanguage.Items.AddRange(new object[] { "한국어", "中文" });
            _comboLanguage.SelectedIndex = AppUiState.CurrentLanguage == UiLanguage.Chinese ? 1 : 0;
            _comboLanguage.SelectedIndexChanged += OnLanguageChanged;

            _lblTheme = NewFieldLabel();
            _comboTheme = NewCombo();
            _comboTheme.Items.AddRange(new object[] { "Light", "Dark" });
            _comboTheme.SelectedIndex = AppUiState.IsDark ? 1 : 0;
            _comboTheme.SelectedIndexChanged += OnThemeChanged;

            _lblAccent = NewFieldLabel();
            _comboAccent = NewCombo();
            _comboAccent.Items.AddRange(UiSettings.Accents);
            _comboAccent.SelectedIndex = Math.Max(0, Array.IndexOf(UiSettings.Accents, AppUiState.Accent));
            _comboAccent.SelectedIndexChanged += OnAccentChanged;

            _lblLicense = NewFieldLabel();
            _lblLicense.TextAlign = ContentAlignment.TopLeft;
            _licenseInfo = new Label { Dock = DockStyle.Fill, BackColor = Color.Transparent, TextAlign = ContentAlignment.TopLeft };

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent, WrapContents = false };
            _btnRecheck = new MetroButton { Width = 180, Height = 32, UseSelectable = true };
            _btnRecheck.Click += (s, e) =>
            {
                JExporterLicense.Verify();
                RefreshLicenseInfo();
            };
            _btnLogs = new MetroButton { Width = 180, Height = 32, UseSelectable = true };
            _btnLogs.Click += (s, e) => OpenLogFolder();
            buttons.Controls.Add(_btnRecheck);
            buttons.Controls.Add(_btnLogs);

            _settingSaved = new Label { Dock = DockStyle.Fill, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft };

            grid.Controls.Add(_lblLanguage, 0, 0);
            grid.Controls.Add(_comboLanguage, 1, 0);
            grid.Controls.Add(_lblTheme, 0, 1);
            grid.Controls.Add(_comboTheme, 1, 1);
            grid.Controls.Add(_lblAccent, 0, 2);
            grid.Controls.Add(_comboAccent, 1, 2);
            grid.Controls.Add(_lblLicense, 0, 4);
            grid.Controls.Add(_licenseInfo, 1, 4);
            grid.Controls.Add(buttons, 1, 5);
            grid.Controls.Add(_settingSaved, 1, 6);

            _pageSetting.Controls.Add(grid);
        }

        private static Label NewFieldLabel()
        {
            return new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
        }

        private static MetroComboBox NewCombo()
        {
            return new MetroComboBox
            {
                Width = 260,
                Anchor = AnchorStyles.Left,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FormattingEnabled = true,
                UseSelectable = true,
            };
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;
            AppUiState.CurrentLanguage = _comboLanguage.SelectedIndex == 1 ? UiLanguage.Chinese : UiLanguage.Korean;
            SaveSettings();
            ApplyLanguage();
            ApplyTheme();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;
            AppUiState.Theme = _comboTheme.SelectedIndex == 1 ? UiThemeMode.Dark : UiThemeMode.Light;
            SaveSettings();
            ApplyTheme();
        }

        private void OnAccentChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;
            AppUiState.Accent = _comboAccent.SelectedItem as string;
            SaveSettings();
            ApplyTheme();
        }

        private void SaveSettings()
        {
            AppUiState.Save();
            _settingSaved.Text = UiText.T(AppUiState.CurrentLanguage, "set.saved") + UiSettingsStore.DefaultPath;
        }

        private void OpenLogFolder()
        {
            try
            {
                string dir = Path.GetDirectoryName(Logger.LogFilePath);
                if (string.IsNullOrEmpty(dir))
                    return;
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex)
            {
                Logger.StartupWarn("Hub", $"로그 폴더를 열지 못했습니다: {ex.Message}");
            }
        }

        private void RefreshLicenseInfo()
        {
            UiLanguage lang = AppUiState.CurrentLanguage;
            LicenseResult lic = JExporterLicense.Current;
            string state;
            string detail;
            if (lic == null)
            {
                state = UiText.T(lang, "lic.unknown");
                detail = state;
            }
            else if (lic.Success)
            {
                string expire = lic.ExpireDate.HasValue ? lic.ExpireDate.Value.ToString("yyyy-MM-dd") : UiText.T(lang, "lic.noexpire");
                state = $"{UiText.T(lang, "lic.ok")} · {lic.UserName} ({lic.Group}) ~ {expire}";
                detail = $"{UiText.T(lang, "lic.ok")}\n"
                    + $"{UiText.T(lang, "lic.user")}: {lic.UserName}\n"
                    + $"{UiText.T(lang, "lic.group")}: {lic.Group}\n"
                    + $"{UiText.T(lang, "lic.expire")}: {expire}";
            }
            else
            {
                state = UiText.T(lang, "lic.fail");
                detail = $"{UiText.T(lang, "lic.fail")}\n{UiText.LicenseFailure(lang, lic.ErrorCode)}";
            }

            _licenseInfo.Text = detail + $"\n{UiText.T(lang, "lic.file")}: {JExporterLicense.DefaultLicensePath}";
            _status.Text = $"JExporter v{AppVersion.Current}  ·  AutoCAD {JExporterApplication.BuildTargetAcadYear}  ·  {state}";
        }

        // ───────────── 하단 ─────────────

        private void BuildFooter()
        {
            _footer = new Panel { Dock = DockStyle.Bottom, Height = 44, BackColor = Color.Transparent };
            _status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
            _btnClose = new MetroButton { Dock = DockStyle.Right, Width = 110, UseSelectable = true };
            _btnClose.Click += (s, e) => Close();
            _footer.Controls.Add(_status);
            _footer.Controls.Add(_btnClose);
            _footer.Padding = new Padding(0, 8, 0, 4);
        }

        // ───────────── 언어 / 테마 ─────────────

        private void ApplyLanguage()
        {
            UiLanguage lang = AppUiState.CurrentLanguage;

            ReplaceFont(ref _uiFont, UiChrome.Face(lang, 10f));
            ReplaceFont(ref _descFont, UiChrome.Face(lang, 10.5f));
            ReplaceFont(ref _tabFont, UiChrome.Face(lang, 11f, FontStyle.Bold));

            Text = UiText.T(lang, "hub.title");
            _pageWork.Text = UiText.T(lang, "tab.work");
            _pageHelp.Text = UiText.T(lang, "tab.help");
            _pageRelease.Text = UiText.T(lang, "tab.release");
            _pageSetting.Text = UiText.T(lang, "tab.setting");

            _workHint.Text = UiText.T(lang, "hub.subtitle");
            _tileExtract.Text = UiText.T(lang, "hub.cmd.extract");
            _tileCheck.Text = UiText.T(lang, "hub.cmd.check");
            _tileJson.Text = UiText.T(lang, "hub.cmd.makejson");
            _descExtract.Text = UiText.T(lang, "hub.desc.extract");
            _descCheck.Text = UiText.T(lang, "hub.desc.check");
            _descJson.Text = UiText.T(lang, "hub.desc.makejson");

            _lblLanguage.Text = UiText.T(lang, "set.language");
            _lblTheme.Text = UiText.T(lang, "set.theme");
            _lblAccent.Text = UiText.T(lang, "set.accent");
            _lblLicense.Text = UiText.T(lang, "set.license");
            _btnRecheck.Text = UiText.T(lang, "set.recheck");
            _btnLogs.Text = UiText.T(lang, "set.logs");
            _btnClose.Text = UiText.T(lang, "hub.close");

            foreach (Control label in new Control[] { _workHint, _lblLanguage, _lblTheme, _lblAccent, _lblLicense, _licenseInfo, _settingSaved, _status })
                label.Font = _uiFont;
            foreach (Control label in new Control[] { _descExtract, _descCheck, _descJson })
                label.Font = _descFont;

            HelpLanguage helpLanguage = HelpContent.FromUiLanguage(lang);
            _help.SetLanguage(UiText.T(lang, "help.language"), helpLanguage, _uiFont);
            _release.SetLanguage(UiText.T(lang, "help.language"), helpLanguage, _uiFont);

            RefreshLicenseInfo();
            ApplyEqualTabWidths();
            _tabs.Invalidate();
        }

        private static void ReplaceFont(ref Font field, Font next)
        {
            Font old = field;
            field = next;
            old?.Dispose();
        }

        private void ApplyTheme()
        {
            bool dark = AppUiState.IsDark;
            MetroThemeStyle theme = UiTheme.MetroTheme;
            MetroColorStyle accent = UiTheme.MetroAccent;

            Theme = theme;
            Style = accent;
            ApplyMetro(this, theme, accent);

            Color canvas = dark ? UiChrome.Canvas : MetroPaint.BackColor.Form(theme);
            Color fore = dark ? UiChrome.Ivory : UiChrome.LightInk;
            Color muted = dark ? UiChrome.Muted : UiChrome.LightMuted;
            BackColor = canvas;

            foreach (MetroTabPage page in _tabs.TabPages)
            {
                page.UseCustomBackColor = dark;
                page.BackColor = canvas;
                page.ForeColor = fore;
            }
            _tabs.UseCustomBackColor = dark;
            _tabs.BackColor = canvas;

            foreach (Control label in new Control[] { _lblLanguage, _lblTheme, _lblAccent, _lblLicense, _licenseInfo, _descCheck })
                label.ForeColor = fore;
            _descExtract.ForeColor = HubExtractEnabled ? fore : muted;
            _descJson.ForeColor = HubMakeJsonEnabled ? fore : muted;
            _workHint.ForeColor = muted;
            _settingSaved.ForeColor = muted;
            _status.ForeColor = muted;

            foreach (MetroTile tile in new[] { _tileExtract, _tileCheck, _tileJson })
                tile.Style = (MetroColorStyle)tile.Tag;
            ApplyHubCommandAvailability();

            _help.ApplyTheme(dark);
            _release.ApplyTheme(dark);

            Invalidate(true);
            Refresh();
        }

        private static void ApplyMetro(Control parent, MetroThemeStyle theme, MetroColorStyle accent)
        {
            foreach (Control control in parent.Controls)
            {
                var metro = control as IMetroControl;
                if (metro != null)
                {
                    metro.Theme = theme;
                    if (!(control is MetroTile))
                        metro.Style = accent;
                }
                if (control.Controls.Count > 0)
                    ApplyMetro(control, theme, accent);
            }
        }

        // ───────────── 탭 그리기 (jsearchmk 와 같은 다크 그라데이션) ─────────────

        private void ApplyEqualTabWidths()
        {
            if (_tabs == null || _tabs.TabCount == 0)
                return;

            int width = Math.Max(90, (_tabs.Width - 2) / _tabs.TabCount);
            if (_tabs.ItemSize.Width != width || _tabs.ItemSize.Height != TabHeight)
                _tabs.ItemSize = new Size(width, TabHeight);
        }

        private void OnPagePaint(object sender, PaintEventArgs e)
        {
            var page = sender as Control;
            if (page == null || e == null || !AppUiState.IsDark)
                return;
            UiChrome.FillVertical(e.Graphics, page.ClientRectangle, UiChrome.PageTop, UiChrome.PageBottom);
        }

        private void OnTabMouseMove(object sender, MouseEventArgs e)
        {
            int hot = -1;
            for (int index = 0; index < _tabs.TabCount; index++)
            {
                if (_tabs.GetTabRect(index).Contains(e.Location))
                {
                    hot = index;
                    break;
                }
            }
            if (hot != _hotTabIndex)
            {
                _hotTabIndex = hot;
                _tabs.Invalidate();
            }
        }

        private void OnTabMouseLeave(object sender, EventArgs e)
        {
            if (_hotTabIndex < 0)
                return;
            _hotTabIndex = -1;
            _tabs.Invalidate();
        }

        private void OnTabCaption(object sender, MetroPaintEventArgs e)
        {
            if (e == null || e.Graphics == null || _tabFont == null)
                return;

            try
            {
                PaintTabCaptions(e.Graphics);
            }
            catch (ArgumentException)
            {
                _tabs.Invalidate();
            }
        }

        private void PaintTabCaptions(Graphics graphics)
        {
            bool dark = AppUiState.IsDark;
            Color accent = UiTheme.AccentColor;
            Color back = dark ? UiChrome.Canvas : MetroPaint.BackColor.Form(MetroThemeStyle.Light);
            const TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

            for (int index = 0; index < _tabs.TabCount; index++)
            {
                Rectangle tabRect = _tabs.GetTabRect(index);
                if (tabRect.Width <= 0 || tabRect.Height <= 0)
                    continue;

                bool selected = index == _tabs.SelectedIndex;
                bool hot = index == _hotTabIndex;
                Rectangle bg = tabRect;
                if (bg.Height > 4)
                    bg.Height -= 2;

                Color fore;
                if (dark)
                {
                    Color top = selected ? UiChrome.TabSelectedTop : (hot ? UiChrome.TabHotTop : UiChrome.TabIdleTop);
                    Color bottom = selected ? UiChrome.TabSelectedBottom : (hot ? UiChrome.TabHotBottom : UiChrome.TabIdleBottom);
                    UiChrome.FillVertical(graphics, bg, top, bottom);
                    using (var edge = new Pen(UiChrome.Canvas))
                        graphics.DrawLine(edge, bg.Right - 1, bg.Top + 3, bg.Right - 1, bg.Bottom - 3);
                    fore = selected ? Color.White : UiChrome.Ivory;
                }
                else
                {
                    Color fill = selected ? Color.FromArgb(232, 238, 246) : (hot ? Color.FromArgb(242, 245, 250) : back);
                    using (var brush = new SolidBrush(fill))
                        graphics.FillRectangle(brush, bg);
                    fore = selected ? UiChrome.LightInk : UiChrome.LightMuted;
                }

                if (selected)
                {
                    using (var line = new SolidBrush(accent))
                        graphics.FillRectangle(line, bg.Left, bg.Bottom - 3, bg.Width - 1, 3);
                }

                TextRenderer.DrawText(graphics, _tabs.TabPages[index].Text, _tabFont, bg, fore, flags);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _uiFont?.Dispose();
                _tabFont?.Dispose();
                _descFont?.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// Help / Release Note 탭 한 장: 위에 언어 선택, 왼쪽 목록, 오른쪽 본문(색 강조).
        /// </summary>
        private sealed class DocPane
        {
            private readonly System.Collections.Generic.IList<HelpTopic> _topics;
            private readonly Label _label;
            private readonly MetroComboBox _combo;
            private readonly ListBox _list;
            private readonly RichTextBox _body;
            private bool _refreshing;
            private bool _dark;

            public DocPane(MetroTabPage page, System.Collections.Generic.IList<HelpTopic> topics)
            {
                _topics = topics;

                var grid = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 2,
                    RowCount = 2,
                    BackColor = Color.Transparent,
                };
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

                var top = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent, WrapContents = false };
                _label = new Label { Width = 120, Height = 30, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
                _combo = new MetroComboBox
                {
                    Width = 200,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    FormattingEnabled = true,
                    UseSelectable = true,
                };
                _combo.Items.AddRange(new object[] { "한국어 + 中文", "한국어", "中文" });
                _combo.SelectedIndex = 1;
                _combo.SelectedIndexChanged += (s, e) => RefreshList();
                top.Controls.Add(_label);
                top.Controls.Add(_combo);

                _list = new ListBox
                {
                    Dock = DockStyle.Fill,
                    BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle,
                    IntegralHeight = false,
                    Margin = new Padding(0, 4, 6, 0),
                };
                _list.SelectedIndexChanged += (s, e) =>
                {
                    if (!_refreshing)
                        RefreshBody();
                };

                _body = new RichTextBox
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle,
                    DetectUrls = false,
                    ScrollBars = RichTextBoxScrollBars.Vertical,
                    WordWrap = true,
                    Margin = new Padding(6, 4, 0, 0),
                };

                grid.Controls.Add(top, 0, 0);
                grid.SetColumnSpan(top, 2);
                grid.Controls.Add(_list, 0, 1);
                grid.Controls.Add(_body, 1, 1);
                page.Controls.Add(grid);
            }

            public void SetLanguage(string caption, HelpLanguage language, Font font)
            {
                _label.Text = caption;
                _label.Font = font;
                _list.Font = font;
                _body.Font = font;
                if (_combo.SelectedIndex != (int)language)
                    _combo.SelectedIndex = (int)language;
                else
                    RefreshList();
            }

            public void ApplyTheme(bool dark)
            {
                _dark = dark;
                Color back = dark ? UiChrome.Surface : Color.White;
                Color fore = dark ? UiChrome.Ivory : UiChrome.LightInk;
                _label.ForeColor = fore;
                _list.BackColor = back;
                _list.ForeColor = fore;
                _body.BackColor = back;
                _body.ForeColor = fore;
                RefreshBody();
            }

            private HelpLanguage Current
            {
                get
                {
                    int index = _combo.SelectedIndex;
                    return index == 1 ? HelpLanguage.Korean : (index == 2 ? HelpLanguage.Chinese : HelpLanguage.KoreanAndChinese);
                }
            }

            private void RefreshList()
            {
                _refreshing = true;
                try
                {
                    int keep = _list.SelectedIndex;
                    _list.BeginUpdate();
                    _list.Items.Clear();
                    foreach (HelpTopic topic in _topics)
                        _list.Items.Add(HelpContent.TitleOf(topic, Current));
                    _list.EndUpdate();
                    if (_list.Items.Count > 0)
                        _list.SelectedIndex = keep >= 0 && keep < _list.Items.Count ? keep : 0;
                }
                finally
                {
                    _refreshing = false;
                }
                RefreshBody();
            }

            private void RefreshBody()
            {
                int index = _list.SelectedIndex;
                if (index < 0 || index >= _topics.Count)
                {
                    _body.Text = string.Empty;
                    return;
                }

                _body.Text = HelpContent.Render(_topics[index], Current);
                Highlight(_body, _dark);
                _body.Select(0, 0);
                _body.ScrollToCaret();
            }

            /// <summary>제목, 소제목, 단계, 항목 이름, 주의, 따옴표 문구에 색을 입힌다. (jsearchmk HighlightRichText)</summary>
            private static void Highlight(RichTextBox box, bool dark)
            {
                if (box == null || string.IsNullOrEmpty(box.Text))
                    return;

                Color title = dark ? UiChrome.Gold : Color.FromArgb(31, 73, 125);
                Color section = dark ? UiChrome.Mist : Color.FromArgb(21, 101, 192);
                Color step = dark ? UiChrome.Gold : Color.FromArgb(180, 95, 6);
                Color label = dark ? UiChrome.Sage : Color.FromArgb(46, 125, 50);
                Color warning = dark ? Color.FromArgb(244, 148, 118) : Color.FromArgb(192, 57, 43);
                Color quote = dark ? Color.FromArgb(255, 214, 140) : Color.FromArgb(136, 84, 0);

                using (var bold = new Font(box.Font, FontStyle.Bold))
                {
                    foreach (HighlightSpan span in HelpHighlighter.Spans(box.Text))
                    {
                        if (span.Start < 0 || span.Length <= 0 || span.Start + span.Length > box.TextLength)
                            continue;

                        box.Select(span.Start, span.Length);
                        switch (span.Kind)
                        {
                            case HighlightKind.Title:
                                box.SelectionColor = title;
                                box.SelectionFont = bold;
                                break;
                            case HighlightKind.Section:
                                box.SelectionColor = section;
                                box.SelectionFont = bold;
                                break;
                            case HighlightKind.Step:
                                box.SelectionColor = step;
                                box.SelectionFont = bold;
                                break;
                            case HighlightKind.Label:
                                box.SelectionColor = label;
                                box.SelectionFont = bold;
                                break;
                            case HighlightKind.Warning:
                                box.SelectionColor = warning;
                                break;
                            default:
                                box.SelectionColor = quote;
                                break;
                        }
                    }
                }
            }
        }
    }
}
