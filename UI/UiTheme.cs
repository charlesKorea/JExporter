using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

using MetroFramework;
using MetroFramework.Drawing;

namespace JExporter
{
    /// <summary>
    /// 다크 테마 색과 글꼴. jsearchmk UiChrome / UiShade 와 같은 값이다.
    /// 위쪽이 아래쪽보다 몇 단계 밝은 정도로만 그라데이션을 준다(과하지 않게).
    /// </summary>
    internal static class UiChrome
    {
        public static readonly Color Canvas = Color.FromArgb(22, 24, 29);
        public static readonly Color Surface = Color.FromArgb(34, 38, 46);
        public static readonly Color Control = Color.FromArgb(44, 49, 60);
        public static readonly Color Line = Color.FromArgb(70, 78, 92);
        public static readonly Color Ivory = Color.FromArgb(243, 240, 232);
        public static readonly Color Mist = Color.FromArgb(168, 196, 255);
        public static readonly Color Sage = Color.FromArgb(184, 201, 176);
        public static readonly Color Muted = Color.FromArgb(154, 154, 148);
        public static readonly Color Gold = Color.FromArgb(228, 177, 90);
        public static readonly Color Header = Color.FromArgb(36, 48, 72);
        public static readonly Color HeaderText = Color.FromArgb(215, 227, 255);
        public static readonly Color Select = Color.FromArgb(61, 90, 128);
        public static readonly Color LightInk = Color.FromArgb(28, 28, 30);
        public static readonly Color LightMuted = Color.FromArgb(96, 100, 108);

        public static readonly Color PageTop = Color.FromArgb(31, 36, 46);
        public static readonly Color PageBottom = Canvas;
        public static readonly Color TabIdleTop = Color.FromArgb(44, 50, 63);
        public static readonly Color TabIdleBottom = Color.FromArgb(32, 36, 45);
        public static readonly Color TabHotTop = Color.FromArgb(56, 64, 82);
        public static readonly Color TabHotBottom = Color.FromArgb(40, 46, 58);
        public static readonly Color TabSelectedTop = Color.FromArgb(74, 94, 130);
        public static readonly Color TabSelectedBottom = Color.FromArgb(47, 61, 90);

        /// <summary>한국어는 맑은 고딕, 중문은 획이 굵은 Microsoft YaHei 를 먼저 쓴다.</summary>
        public static Font Face(UiLanguage language, float size, FontStyle style = FontStyle.Regular)
        {
            string[] names = language == UiLanguage.Chinese
                ? new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Segoe UI" }
                : new[] { "Malgun Gothic", "맑은 고딕", "Segoe UI", "Arial" };
            foreach (string name in names)
            {
                try
                {
                    var font = new Font(name, size, style, GraphicsUnit.Point);
                    if (string.Equals(font.FontFamily.Name, name, StringComparison.OrdinalIgnoreCase))
                        return font;
                    font.Dispose();
                }
                catch (ArgumentException)
                {
                }
            }
            return new Font(SystemFonts.MessageBoxFont.FontFamily, size, style, GraphicsUnit.Point);
        }

        public static void FillVertical(Graphics graphics, Rectangle bounds, Color top, Color bottom)
        {
            if (graphics == null || bounds.Width <= 0 || bounds.Height <= 0)
                return;

            // 브러시 사각형을 위아래로 1px 넓혀 가장자리 줄무늬를 막는다.
            var brushBounds = new Rectangle(bounds.X, bounds.Y - 1, bounds.Width, bounds.Height + 2);
            using (var brush = new LinearGradientBrush(brushBounds, top, bottom, LinearGradientMode.Vertical))
                graphics.FillRectangle(brush, bounds);
        }
    }

    internal static class UiTheme
    {
        public static MetroThemeStyle MetroTheme
        {
            get { return AppUiState.IsDark ? MetroThemeStyle.Dark : MetroThemeStyle.Light; }
        }

        public static MetroColorStyle MetroAccent
        {
            get
            {
                MetroColorStyle style;
                return Enum.TryParse(AppUiState.Accent, true, out style) ? style : MetroColorStyle.Blue;
            }
        }

        public static Color AccentColor
        {
            get { return MetroPaint.GetStyleColor(MetroAccent); }
        }

        /// <summary>
        /// MetroFramework 가 아닌 기존 WinForms 창(설정·진행·미리보기)에 Dark 테마를 입힌다.
        /// Light 이면 원래 색을 그대로 둔다. 따로 색을 정한 버튼(예: 실행 버튼)은 바꾸지 않는다.
        /// </summary>
        public static void ApplyToPlainForm(Form form)
        {
            if (form == null || !AppUiState.IsDark)
                return;

            form.BackColor = UiChrome.Canvas;
            form.ForeColor = UiChrome.Ivory;
            ApplyDark(form.Controls);
        }

        private static void ApplyDark(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                ApplyDark(control);
                if (control.Controls.Count > 0 && !(control is DataGridView))
                    ApplyDark(control.Controls);
            }
        }

        private static void ApplyDark(Control control)
        {
            var grid = control as DataGridView;
            if (grid != null)
            {
                StyleGrid(grid);
                return;
            }

            var button = control as ButtonBase;
            if (button != null && !(button is CheckBox) && !(button is RadioButton))
            {
                if (IsDefaultBack(button.BackColor))
                {
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderColor = UiChrome.Line;
                    button.BackColor = UiChrome.Control;
                    button.ForeColor = UiChrome.Ivory;
                }
                return;
            }

            if (control is TextBoxBase || control is ComboBox || control is ListBox || control is NumericUpDown)
            {
                control.BackColor = UiChrome.Control;
                control.ForeColor = UiChrome.Ivory;
                return;
            }

            if (control is ProgressBar)
                return;

            var tabs = control as TabControl;
            if (tabs != null)
            {
                foreach (TabPage page in tabs.TabPages)
                {
                    page.UseVisualStyleBackColor = false;
                    page.BackColor = UiChrome.Canvas;
                    page.ForeColor = UiChrome.Ivory;
                }
                return;
            }

            if (control is Label || control is CheckBox || control is RadioButton || control is GroupBox)
            {
                control.ForeColor = IsWarningText(control.ForeColor)
                    ? WarningText
                    : (IsMutedText(control.ForeColor) ? UiChrome.Muted : UiChrome.Ivory);
                if (IsDefaultBack(control.BackColor) || control.BackColor == Color.White)
                    control.BackColor = Color.Transparent;
                return;
            }

            if (control is Panel || control is TableLayoutPanel || control is FlowLayoutPanel || control is SplitContainer)
            {
                if (IsDefaultBack(control.BackColor) || control.BackColor == Color.White || control.BackColor == Color.Transparent)
                    control.BackColor = UiChrome.Canvas;
                control.ForeColor = UiChrome.Ivory;
            }
        }

        public static void StyleGrid(DataGridView grid)
        {
            if (grid == null || !AppUiState.IsDark)
                return;

            grid.EnableHeadersVisualStyles = false;
            grid.BackgroundColor = UiChrome.Surface;
            grid.GridColor = UiChrome.Line;
            grid.BorderStyle = BorderStyle.None;
            grid.DefaultCellStyle.BackColor = UiChrome.Surface;
            grid.DefaultCellStyle.ForeColor = UiChrome.Ivory;
            grid.DefaultCellStyle.SelectionBackColor = UiChrome.Select;
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = UiChrome.Control;
            grid.ColumnHeadersDefaultCellStyle.BackColor = UiChrome.Header;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = UiChrome.HeaderText;
            grid.RowHeadersDefaultCellStyle.BackColor = UiChrome.Header;
            grid.RowHeadersDefaultCellStyle.ForeColor = UiChrome.HeaderText;
            grid.RowPrePaint -= OnDarkGridRowPrePaint;
            grid.RowPrePaint += OnDarkGridRowPrePaint;
        }

        /// <summary>경고 행처럼 밝은 바탕을 따로 정한 행은 글자를 어둡게 해 읽히게 한다.</summary>
        private static void OnDarkGridRowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count)
                return;

            DataGridViewCellStyle style = grid.Rows[e.RowIndex].DefaultCellStyle;
            if (!style.BackColor.IsEmpty && style.BackColor.GetBrightness() > 0.6f)
                style.ForeColor = UiChrome.LightInk;
        }

        private static readonly Color WarningText = Color.FromArgb(244, 148, 118);

        private static bool IsDefaultBack(Color color)
        {
            return color == SystemColors.Control || color == SystemColors.Window || color.IsEmpty;
        }

        private static bool IsMutedText(Color color)
        {
            return color == Color.DimGray || color == Color.Gray || color == SystemColors.GrayText
                || color == Color.DarkSlateGray || color.ToArgb() == Color.FromArgb(60, 60, 60).ToArgb();
        }

        private static bool IsWarningText(Color color)
        {
            return color == Color.DarkRed || color == Color.Red || color == Color.Firebrick;
        }
    }
}
