using System;
using System.Drawing;
using System.Windows.Forms;

namespace JExporter
{
    /// <summary>
    /// 폴더 배치 스캔 진행률 UI (modeless). CancelRequested로 중단 가능.
    /// </summary>
    public sealed class MLinkBatchProgressForm : Form
    {
        private readonly ProgressBar _bar;
        private readonly Label _titleLabel;
        private readonly Label _fileLabel;
        private readonly Label _statsLabel;
        private readonly ListBox _log;
        private readonly Button _btnCancel;

        public bool CancelRequested { get; private set; }

        public MLinkBatchProgressForm(int totalFiles)
        {
            Text = "M-Link Folder Scan";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = true;
            TopMost = true;
            ClientSize = new Size(560, 360);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(245, 247, 250);

            _titleLabel = new Label
            {
                Left = 16,
                Top = 14,
                Width = 520,
                Height = 24,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Text = $"폴더 배치 스캔 (0 / {Math.Max(totalFiles, 0)})"
            };

            _fileLabel = new Label
            {
                Left = 16,
                Top = 42,
                Width = 520,
                Height = 20,
                ForeColor = Color.FromArgb(60, 60, 60),
                Text = "대기 중…"
            };

            _bar = new ProgressBar
            {
                Left = 16,
                Top = 68,
                Width = 520,
                Height = 22,
                Minimum = 0,
                Maximum = Math.Max(totalFiles, 1),
                Value = 0,
                Style = ProgressBarStyle.Continuous
            };

            _statsLabel = new Label
            {
                Left = 16,
                Top = 98,
                Width = 520,
                Height = 20,
                Text = "대상 0 · 스킵 0 · 오류 0"
            };

            _log = new ListBox
            {
                Left = 16,
                Top = 124,
                Width = 520,
                Height = 180,
                Font = new Font("Consolas", 8.5f),
                IntegralHeight = false
            };

            _btnCancel = new Button
            {
                Text = "취소",
                Width = 100,
                Height = 30,
                Left = 436,
                Top = 316
            };
            _btnCancel.Click += OnCancelClick;

            Controls.Add(_titleLabel);
            Controls.Add(_fileLabel);
            Controls.Add(_bar);
            Controls.Add(_statsLabel);
            Controls.Add(_log);
            Controls.Add(_btnCancel);

            FormClosing += (s, e) =>
            {
                // 작업 중 X 버튼 = 취소 요청 (강제 종료는 막지 않음)
                if (_btnCancel.Text == "취소" && _btnCancel.Enabled)
                {
                    CancelRequested = true;
                    AppendLog("창 닫기 → 취소 요청");
                }
            };

            UiTheme.ApplyToPlainForm(this);
        }

        public void Begin()
        {
            Show();
            BringToFront();
            RefreshUi();
        }

        public void Report(
            int currentIndex,
            int total,
            string fileName,
            string detail,
            int okCount,
            int skipCount,
            int errorCount)
        {
            if (IsDisposed) return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() =>
                    Report(currentIndex, total, fileName, detail, okCount, skipCount, errorCount)));
                return;
            }

            _bar.Maximum = Math.Max(total, 1);
            _bar.Value = Math.Min(Math.Max(currentIndex, 0), _bar.Maximum);
            _titleLabel.Text = $"폴더 배치 스캔 ({currentIndex} / {total})";
            _fileLabel.Text = string.IsNullOrWhiteSpace(fileName) ? detail : fileName;
            _statsLabel.Text = $"대상 {okCount} · 스킵 {skipCount} · 오류 {errorCount}";
            if (!string.IsNullOrWhiteSpace(detail))
                AppendLog($"[{currentIndex}/{total}] {detail}");
            RefreshUi();
        }

        public void AppendLog(string message)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => AppendLog(message)));
                return;
            }

            string line = $"{DateTime.Now:HH:mm:ss}  {message}";
            _log.Items.Add(line);
            _log.TopIndex = _log.Items.Count - 1;
            RefreshUi();
        }

        public void Complete(string summary)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => Complete(summary)));
                return;
            }

            _btnCancel.Enabled = true;
            _btnCancel.Text = "닫기";
            // 기존 취소 핸들러 제거 후 닫기만
            _btnCancel.Click -= OnCancelClick;
            _btnCancel.Click -= OnCloseClick;
            _btnCancel.Click += OnCloseClick;

            if (!string.IsNullOrWhiteSpace(summary))
                AppendLog(summary);
            _fileLabel.Text = "완료";
            RefreshUi();
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            CancelRequested = true;
            _btnCancel.Enabled = false;
            _btnCancel.Text = "취소 중…";
            AppendLog("사용자가 취소를 요청했습니다. 현재 파일 완료 후 중단합니다.");
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            Close();
        }

        private void RefreshUi()
        {
            try
            {
                Update();
                Application.DoEvents();
            }
            catch
            {
                // ignore UI refresh races
            }
        }
    }
}
