using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using OfficeOpenXml;

namespace JExporter
{
    /// <summary>
    /// ChangedOnly/Full Export Preview — CAD|FRM 대조, ChangeDetail, Search, Excel, multi-select.
    /// Warning은 Preview만 표시 — JSON Export / Revit Apply 제외.
    /// </summary>
    public sealed class MLinkExportPreviewForm : Form
    {
        private static readonly Color HeaderBack = Color.FromArgb(28, 42, 58);
        private static readonly Color PanelBack = Color.FromArgb(245, 247, 250);
        private static readonly Color WarningRow = Color.FromArgb(255, 236, 179);

        private readonly MLinkDesignPayload _source;
        private readonly MLinkExportBatchStats _batchStats;
        private readonly List<MLinkAutoDesignDTO> _allNozzles;
        private readonly DataGridView _nozGrid;
        private readonly DataGridView _pipeGrid;
        private readonly DataGridView _fileGrid;
        private readonly TextBox _searchBox;
        private readonly Label _summaryLabel;
        private readonly Label _originLabel;
        private readonly string _excelDefaultDirectory;

        public bool Accepted { get; private set; }
        public MLinkDesignPayload FilteredPayload { get; private set; }

        public MLinkExportPreviewForm(
            MLinkDesignPayload payload,
            string excelDefaultDirectory = null,
            MLinkExportBatchStats batchStats = null)
        {
            _source = payload ?? new MLinkDesignPayload();
            _batchStats = batchStats;
            _allNozzles = (_source.StandaloneNozzles ?? new List<MLinkAutoDesignDTO>())
                .Where(n => n != null)
                .ToList();
            EnrichCadFileTimes(_allNozzles);
            _excelDefaultDirectory = ResolveExistingDirectory(excelDefaultDirectory);

            Text = "M-Link Export Preview";
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = true;
            ClientSize = new Size(1380, 720);
            MinimumSize = new Size(1100, 560);
            BackColor = PanelBack;
            Font = new Font("Segoe UI", 9f);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 96,
                BackColor = HeaderBack,
                Padding = new Padding(16, 10, 16, 8)
            };

            var title = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Text = "M-Link JSON Export Preview — FRM(전) vs AFC(후)"
            };

            _summaryLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = Color.FromArgb(200, 220, 235),
                Text = BuildSummaryText()
            };

            _originLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                ForeColor = Color.FromArgb(160, 200, 180),
                Text = BuildOriginText()
            };

            header.Controls.Add(_originLabel);
            header.Controls.Add(_summaryLabel);
            header.Controls.Add(title);

            var tabs = new TabControl { Dock = DockStyle.Fill };

            _fileGrid = CreateGrid();
            BuildFileColumns(_fileGrid);
            LoadFileRows();
            var filePage = new TabPage("File Summary");
            filePage.Controls.Add(_fileGrid);
            tabs.TabPages.Add(filePage);

            // —— Standalone tab with search ——
            var nozHost = new Panel { Dock = DockStyle.Fill };
            var searchBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(8, 4, 8, 4)
            };
            var searchLabel = new Label
            {
                Text = "Search:",
                AutoSize = true,
                Left = 8,
                Top = 8
            };
            _searchBox = new TextBox
            {
                Left = 70,
                Top = 4,
                Width = 360,
                Height = 24,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _searchBox.TextChanged += (s, e) => ApplyNozzleFilter();
            searchBar.Controls.Add(searchLabel);
            searchBar.Controls.Add(_searchBox);
            searchBar.Resize += (s, e) =>
            {
                _searchBox.Width = Math.Max(200, searchBar.ClientSize.Width - 90);
            };

            _nozGrid = CreateGrid();
            BuildNozzleColumns(_nozGrid);
            nozHost.Controls.Add(_nozGrid);
            nozHost.Controls.Add(searchBar);

            var nozPage = new TabPage("Standalone");
            nozPage.Controls.Add(nozHost);
            tabs.TabPages.Add(nozPage);

            _pipeGrid = CreateGrid();
            BuildPipeColumns(_pipeGrid);
            var pipePage = new TabPage("New Pipes");
            pipePage.Controls.Add(_pipeGrid);
            tabs.TabPages.Add(pipePage);

            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(12, 8, 12, 8)
            };

            var btnAll = new Button { Text = "전체 선택", Width = 90, Height = 32, Left = 12, Top = 8 };
            var btnNone = new Button { Text = "전체 해제", Width = 90, Height = 32, Left = 108, Top = 8 };
            var btnExcel = new Button { Text = "Excel 저장", Width = 100, Height = 32, Left = 210, Top = 8 };
            var btnCancel = new Button { Text = "취소", Width = 100, Height = 32, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            var btnExport = new Button
            {
                Text = "Export JSON",
                Width = 120,
                Height = 32,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            void LayoutFooterButtons(object s, EventArgs e)
            {
                btnCancel.Left = footer.ClientSize.Width - btnCancel.Width - 12;
                btnExport.Left = btnCancel.Left - btnExport.Width - 8;
            }

            footer.Resize += LayoutFooterButtons;
            btnAll.Click += (s, e) => SetAllChecks(true);
            btnNone.Click += (s, e) => SetAllChecks(false);
            btnExcel.Click += (s, e) => ExportExcel();
            btnCancel.Click += (s, e) =>
            {
                Accepted = false;
                DialogResult = DialogResult.Cancel;
                Close();
            };
            btnExport.Click += (s, e) => AcceptExport();

            footer.Controls.Add(btnAll);
            footer.Controls.Add(btnNone);
            footer.Controls.Add(btnExcel);
            footer.Controls.Add(btnCancel);
            footer.Controls.Add(btnExport);

            Controls.Add(tabs);
            Controls.Add(footer);
            Controls.Add(header);

            LoadNozzleRows(_allNozzles);
            LoadPipeRows();
            LayoutFooterButtons(null, EventArgs.Empty);
            AcceptButton = btnExport;
            CancelButton = btnCancel;

            UiTheme.ApplyToPlainForm(this);
        }

        private string BuildSummaryText()
        {
            int warn = _allNozzles.Count(n => n.IsWarning);
            int chg = _allNozzles.Count - warn;
            return $"IntentMode={_source.IntentMode ?? "Full"}  |  Project={_source.Project ?? "-"}  |  " +
                   $"Changes={chg}  ·  Warnings={warn}(JSON제외)  ·  NewPipes={_source.NewPipes?.Count ?? 0}";
        }

        private string BuildOriginText()
        {
            var o = _source.OriginAlignment;
            if (o == null)
                return "Origin: (none)";
            return $"Origin[{o.Method}] samples={o.SampleCount}  offset=({o.OffsetX:0.##}, {o.OffsetY:0.##})  " +
                   $"anchor={o.AnchorKey ?? "-"}  |  Pos = CAD + offset → FRM frame";
        }

        private static DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToResizeColumns = true,
                MultiSelect = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                // Fill/DisplayedCells는 열이 잘림 — None + 가로 스크롤로 우측 drag 가능
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                ScrollBars = ScrollBars.Both,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                ReadOnly = false,
                StandardTab = true
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(230, 235, 240);
            grid.EnableHeadersVisualStyles = false;
            grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            // 드래그로 여러 행 선택 + 선택 행 체크 토글(Space)
            grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Space)
                {
                    foreach (DataGridViewRow row in grid.SelectedRows)
                    {
                        bool cur = row.Cells["Sel"].Value is bool b && b;
                        row.Cells["Sel"].Value = !cur;
                    }
                    e.Handled = true;
                }
            };
            return grid;
        }

        private static void BuildNozzleColumns(DataGridView grid)
        {
            grid.Columns.Clear();
            // Flag / CAD·FRM UT·Size 열 제거. Change(ChangeKind)에 UT/SIZE 기록.
            // FRM·CAD pair는 FRM 우선. C.Tag → FRM C.Tag. BDI Update 판정용 Update(O/X) 열.
            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "Sel",
                HeaderText = "",
                Width = 36,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            });
            AddTextCol(grid, "ChangeKind", "Change", 100);
            AddTextCol(grid, "MappingResult", "Result", 110);
            AddTextCol(grid, "UpdateOx", "Update", 60);
            AddTextCol(grid, "ChangeDetail", "Change Detail (FRM→AFC)", 220);
            AddTextCol(grid, "LateralNumber", "Lateral", 90);
            AddTextCol(grid, "NozzleNumber", "NO", 50);
            AddTextCol(grid, "FrmBdi", "FRM BDI", 120);
            AddTextCol(grid, "CadBdi", "CAD BDI", 120);
            AddTextCol(grid, "FrmLink", "LINK", 50);
            AddTextCol(grid, "FrmRevitId", "Revit ID", 80);
            AddTextCol(grid, "FrmBimGroup", "Revit File (BIM Group)", 180);
            AddTextCol(grid, "FrmCTag", "FRM C.Tag", 120);
            AddTextCol(grid, "AsOf", "FRM OPTIME", 130);
            AddTextCol(grid, "CadFileTime", "CAD File Time", 130);
            AddTextCol(grid, "GapDays", "Gap(일)", 70);
            AddTextCol(grid, "SourceFileName", "AFC CAD File Name", 180);
            LockTextColumns(grid);
        }

        private static void AddTextCol(DataGridView grid, string name, string header, int width)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                MinimumWidth = 40,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            });
        }

        private static void BuildPipeColumns(DataGridView grid)
        {
            grid.Columns.Clear();
            grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Sel", HeaderText = "", Width = 36, AutoSizeMode = DataGridViewAutoSizeColumnMode.None });
            grid.Columns.Add("ChangeKind", "Change");
            grid.Columns.Add("MappingResult", "Result");
            grid.Columns.Add("ChangeDetail", "Detail");
            grid.Columns.Add("LateralNumber", "Lateral");
            grid.Columns.Add("Utility", "UT");
            grid.Columns.Add("Size", "Size");
            grid.Columns.Add("Vertices", "Vtx");
            grid.Columns.Add("Children", "Children");
            LockTextColumns(grid);
        }

        private static void BuildFileColumns(DataGridView grid)
        {
            grid.Columns.Clear();
            grid.Columns.Add("File", "CAD File");
            grid.Columns.Add("Standalone", "Standalone");
            grid.Columns.Add("Warnings", "Warnings");
            grid.Columns.Add("NewPipes", "NewPipes");
            grid.Columns.Add("MappedRevit", "Mapped Revit File");
            LockTextColumns(grid);
        }

        private void LoadFileRows()
        {
            _fileGrid.Rows.Clear();
            var q = (_source.StandaloneNozzles ?? new List<MLinkAutoDesignDTO>())
                .Where(n => n != null)
                .GroupBy(n => string.IsNullOrWhiteSpace(n.SourceFileName) ? "(unknown)" : n.SourceFileName, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var g in q)
            {
                string revit = g.Select(x => x.FrmBimGroupName).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "(unmapped)";
                _fileGrid.Rows.Add(
                    g.Key,
                    g.Count(),
                    g.Count(x => x.IsWarning),
                    (_source.NewPipes ?? new List<MLinkPipeDTO>()).Count(p => p != null && p.ChildNozzles != null && p.ChildNozzles.Any(c => string.Equals(c.SourceFileName, g.Key, StringComparison.OrdinalIgnoreCase))),
                    revit);
            }
        }

        private static void LockTextColumns(DataGridView grid)
        {
            foreach (DataGridViewColumn col in grid.Columns)
                col.ReadOnly = col.Name != "Sel";
        }

        private void ApplyNozzleFilter()
        {
            string q = (_searchBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(q))
            {
                LoadNozzleRows(_allNozzles);
                return;
            }

            var filtered = _allNozzles.Where(n => RowMatches(n, q)).ToList();
            LoadNozzleRows(filtered);
        }

        private static bool RowMatches(MLinkAutoDesignDTO n, string q)
        {
            string blob = string.Join(" ",
                n.LateralNumber, n.NozzleNumber, n.BDI, n.FrmBdi, n.Utility, n.FrmUtility,
                n.ChangeKind, n.MappingResult, n.ChangeDetail, n.SourceFileName, n.AsOf,
                n.FrmRevitElementId, n.FrmBimGroupName, n.FrmConnectionTag,
                n.WarningCode, n.IsWarning ? "WARNING" : "CHANGE");
            return blob.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void LoadNozzleRows(IList<MLinkAutoDesignDTO> nozzles)
        {
            _nozGrid.Rows.Clear();
            foreach (MLinkAutoDesignDTO n in nozzles)
            {
                if (n == null) continue;
                string frmOptime = MLinkCadFileTimeHelper.FormatFrmOptime(n.AsOf);
                string cadTime = MLinkCadFileTimeHelper.FormatLocal(n.CadFileEarliestLocal);
                int? gap = MLinkCadFileTimeHelper.GapDays(n.CadFileEarliestLocal, n.AsOf);
                string changeKind = FormatChangeKindForDisplay(n);
                string updateOx = FormatBdiUpdateOx(n, gap);
                // Warning은 기본 체크 해제 — JSON Export 대상 아님
                bool selected = !n.IsWarning;
                int i = _nozGrid.Rows.Add(
                    selected,
                    changeKind,
                    n.MappingResult ?? "",
                    updateOx,
                    n.ChangeDetail ?? "",
                    n.LateralNumber ?? "",
                    n.NozzleNumber ?? "",
                    n.FrmBdi ?? "",
                    n.BDI ?? "",
                    n.FrmLink ?? "",
                    n.FrmRevitElementId ?? "",
                    n.FrmBimGroupName ?? "",
                    n.FrmConnectionTag ?? "",
                    frmOptime,
                    cadTime,
                    gap.HasValue ? gap.Value.ToString(CultureInfo.InvariantCulture) : "",
                    n.SourceFileName ?? "");
                _nozGrid.Rows[i].Tag = n;
                if (n.IsWarning)
                    _nozGrid.Rows[i].DefaultCellStyle.BackColor = WarningRow;
            }
        }

        /// <summary>
        /// Change 열 — UT/SIZE/BDI 변경 종류 (별도 UT·Size 열 대체).
        /// </summary>
        private static string FormatChangeKindForDisplay(MLinkAutoDesignDTO n)
        {
            if (n == null) return string.Empty;
            if (!string.IsNullOrWhiteSpace(n.ChangeKind))
                return n.ChangeKind.Trim();

            // ChangeKind 비어 있으면 FRM 스냅샷 대비 추정
            var kinds = new List<string>();
            if (!string.IsNullOrWhiteSpace(n.FrmBdi) &&
                !string.Equals((n.BDI ?? "").Trim(), n.FrmBdi.Trim(), StringComparison.OrdinalIgnoreCase))
                kinds.Add("BDI");
            if (!string.IsNullOrWhiteSpace(n.FrmUtility) &&
                !string.Equals((n.Utility ?? "").Trim(), n.FrmUtility.Trim(), StringComparison.OrdinalIgnoreCase))
                kinds.Add("UT");
            if (!string.IsNullOrWhiteSpace(n.FrmSize))
            {
                string cadSize = n.Size.ToString("0.###", CultureInfo.InvariantCulture);
                if (!string.Equals(cadSize, n.FrmSize.Trim(), StringComparison.OrdinalIgnoreCase))
                    kinds.Add("SIZE");
            }
            return kinds.Count == 0 ? string.Empty : string.Join(",", kinds);
        }

        /// <summary>
        /// BDI 변경 행만 Update O/X — Gap(일)=CAD−FRM OPTIME &gt; 0 이면 O, 아니면 X.
        /// </summary>
        private static string FormatBdiUpdateOx(MLinkAutoDesignDTO n, int? gapDays)
        {
            if (n == null) return string.Empty;
            string kind = n.ChangeKind ?? string.Empty;
            bool isBdi =
                kind.IndexOf("BDI", StringComparison.OrdinalIgnoreCase) >= 0 ||
                string.Equals(n.ActionType, MLinkActionTypes.BdiMetaUpdate, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(n.MappingResult, nameof(MAPPING_RESULT.BDI_UPDATED), StringComparison.OrdinalIgnoreCase);
            if (!isBdi)
                return string.Empty;
            return gapDays.HasValue && gapDays.Value > 0 ? "O" : "X";
        }

        private void LoadPipeRows()
        {
            _pipeGrid.Rows.Clear();
            foreach (MLinkPipeDTO p in _source.NewPipes ?? new List<MLinkPipeDTO>())
            {
                if (p == null) continue;
                int i = _pipeGrid.Rows.Add(
                    true,
                    p.ChangeKind ?? "",
                    p.MappingResult ?? "",
                    p.ChangeDetail ?? "",
                    p.LateralNumber ?? "",
                    p.Utility ?? "",
                    p.Size.ToString("0.###"),
                    (p.Vertices?.Count ?? 0).ToString(),
                    (p.ChildNozzles?.Count ?? 0).ToString());
                _pipeGrid.Rows[i].Tag = p;
            }
        }

        private void SetAllChecks(bool value)
        {
            foreach (DataGridViewRow row in _nozGrid.Rows)
                row.Cells["Sel"].Value = value;
            foreach (DataGridViewRow row in _pipeGrid.Rows)
                row.Cells["Sel"].Value = value;
        }

        private void ExportExcel()
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = $"AFC_Updates_MLink_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
                InitialDirectory = _excelDefaultDirectory ?? string.Empty
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                    using (var pkg = new ExcelPackage())
                    {
                        WriteStatsSheet(pkg);
                        WriteStandaloneSheet(pkg);
                        WriteNewPipesSheet(pkg);
                        WriteOriginSheet(pkg);
                        pkg.SaveAs(new FileInfo(dlg.FileName));
                    }

                    MessageBox.Show(this, $"Excel 저장 완료:\n{dlg.FileName}", "M-Link Preview",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, $"Excel 저장 실패:\n{ex.Message}", "M-Link Preview",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void WriteStatsSheet(ExcelPackage pkg)
        {
            var ws = pkg.Workbook.Worksheets.Add("통계");
            ws.Cells[1, 1].Value = "M-Link AFC Updates — 분석 통계";
            ws.Cells[1, 1, 1, 10].Merge = true;
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 14;

            ws.Cells[2, 1].Value = "Project";
            ws.Cells[2, 2].Value = _source.Project ?? "-";
            ws.Cells[3, 1].Value = "IntentMode";
            ws.Cells[3, 2].Value = _source.IntentMode ?? "-";
            ws.Cells[4, 1].Value = "Generated";
            ws.Cells[4, 2].Value = DateTime.Now.ToString(MLinkCadFileTimeHelper.DisplayFormat, CultureInfo.InvariantCulture);

            string[] fileHeaders =
            {
                "AFC CAD File Name","전체블록","유효블록","비유효블록",
                "Created","Modified","Accessed","Earliest",
                "ExtractedNozzles","ExtractedNewPipes","Target","Message"
            };
            const int headerRow = 6;
            ExcelFormattingHelper.WriteHeaderRow(ws, headerRow, fileHeaders);

            int r = headerRow + 1;
            var files = _batchStats?.Files ?? new List<MLinkCadFileStat>();
            if (files.Count == 0)
            {
                // fallback: SourceFileName 기준 집계
                foreach (string name in _allNozzles.Select(n => n.SourceFileName).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    ws.Cells[r, 1].Value = name;
                    r++;
                }
            }
            else
            {
                foreach (MLinkCadFileStat f in files.OrderBy(x => x.FileName, StringComparer.OrdinalIgnoreCase))
                {
                    ws.Cells[r, 1].Value = f.FileName;
                    ws.Cells[r, 2].Value = f.TotalNozzleBlocks;
                    ws.Cells[r, 3].Value = f.StandardBlocks;
                    ws.Cells[r, 4].Value = f.InvalidBlocks;
                    ws.Cells[r, 5].Value = MLinkCadFileTimeHelper.FormatUtcAsLocal(f.CreatedUtc);
                    ws.Cells[r, 6].Value = MLinkCadFileTimeHelper.FormatUtcAsLocal(f.ModifiedUtc);
                    ws.Cells[r, 7].Value = MLinkCadFileTimeHelper.FormatUtcAsLocal(f.AccessedUtc);
                    ws.Cells[r, 8].Value = MLinkCadFileTimeHelper.FormatLocal(f.EarliestLocal);
                    ws.Cells[r, 9].Value = f.ExtractedNozzles;
                    ws.Cells[r, 10].Value = f.ExtractedNewPipes;
                    ws.Cells[r, 11].Value = f.IsTarget ? "Y" : "";
                    ws.Cells[r, 12].Value = f.Message;
                    r++;
                }
            }

            int fileLast = Math.Max(headerRow, r - 1);
            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, headerRow, fileHeaders.Length, fileLast);

            // ChangeKind 집계
            int kindHeader = fileLast + 3;
            ws.Cells[kindHeader, 1].Value = "ChangeKind 집계 (Preview)";
            ws.Cells[kindHeader, 1].Style.Font.Bold = true;
            ws.Cells[kindHeader + 1, 1].Value = "ChangeKind";
            ws.Cells[kindHeader + 1, 2].Value = "Count";
            var kindCounts = _allNozzles
                .GroupBy(n => string.IsNullOrWhiteSpace(n.ChangeKind) ? "(empty)" : n.ChangeKind.Trim(), StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();
            int kr = kindHeader + 2;
            foreach (var g in kindCounts)
            {
                ws.Cells[kr, 1].Value = g.Key;
                ws.Cells[kr, 2].Value = g.Count();
                kr++;
            }
            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, kindHeader + 1, 2, Math.Max(kindHeader + 1, kr - 1), Color.LightSkyBlue);

            ws.Cells[2, 1, 4, 1].Style.Font.Bold = true;
        }

        private void WriteStandaloneSheet(ExcelPackage pkg)
        {
            var ws = pkg.Workbook.Worksheets.Add("Standalone");
            string[] headers =
            {
                "Change","Result","Update","ChangeDetail","Lateral","NO",
                "FRM_BDI","CAD_BDI","LINK","Revit_ID","Revit_File_BIM_Group","FRM_C_Tag",
                "FRM_OPTIME","CAD_File_Time","Gap_Days","AFC_CAD_File_Name","IsWarning","WarningCode"
            };
            ExcelFormattingHelper.WriteHeaderRow(ws, 1, headers);

            int rowIndex = 2;
            foreach (DataGridViewRow row in _nozGrid.Rows)
            {
                if (!(row.Tag is MLinkAutoDesignDTO n)) continue;
                int? gap = MLinkCadFileTimeHelper.GapDays(n.CadFileEarliestLocal, n.AsOf);
                ws.Cells[rowIndex, 1].Value = FormatChangeKindForDisplay(n);
                ws.Cells[rowIndex, 2].Value = n.MappingResult;
                ws.Cells[rowIndex, 3].Value = FormatBdiUpdateOx(n, gap);
                ws.Cells[rowIndex, 4].Value = n.ChangeDetail;
                ws.Cells[rowIndex, 5].Value = n.LateralNumber;
                ws.Cells[rowIndex, 6].Value = n.NozzleNumber;
                ws.Cells[rowIndex, 7].Value = n.FrmBdi;
                ws.Cells[rowIndex, 8].Value = n.BDI;
                ws.Cells[rowIndex, 9].Value = n.FrmLink;
                ws.Cells[rowIndex, 10].Value = n.FrmRevitElementId;
                ws.Cells[rowIndex, 11].Value = n.FrmBimGroupName;
                ws.Cells[rowIndex, 12].Value = n.FrmConnectionTag;
                ws.Cells[rowIndex, 13].Value = MLinkCadFileTimeHelper.FormatFrmOptime(n.AsOf);
                ws.Cells[rowIndex, 14].Value = MLinkCadFileTimeHelper.FormatLocal(n.CadFileEarliestLocal);
                ws.Cells[rowIndex, 15].Value = gap.HasValue ? (object)gap.Value : "";
                ws.Cells[rowIndex, 16].Value = n.SourceFileName;
                ws.Cells[rowIndex, 17].Value = n.IsWarning;
                ws.Cells[rowIndex, 18].Value = n.WarningCode;
                rowIndex++;
            }

            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, headers.Length, Math.Max(1, rowIndex - 1));
        }

        private void WriteNewPipesSheet(ExcelPackage pkg)
        {
            var ws = pkg.Workbook.Worksheets.Add("NewPipes");
            string[] headers = { "ChangeKind","Result","Detail","Lateral","UT","Size","Vertices","Children" };
            ExcelFormattingHelper.WriteHeaderRow(ws, 1, headers);
            int rowIndex = 2;
            foreach (var p in _source.NewPipes ?? new List<MLinkPipeDTO>())
            {
                if (p == null) continue;
                ws.Cells[rowIndex, 1].Value = p.ChangeKind;
                ws.Cells[rowIndex, 2].Value = p.MappingResult;
                ws.Cells[rowIndex, 3].Value = p.ChangeDetail;
                ws.Cells[rowIndex, 4].Value = p.LateralNumber;
                ws.Cells[rowIndex, 5].Value = p.Utility;
                ws.Cells[rowIndex, 6].Value = p.Size;
                ws.Cells[rowIndex, 7].Value = p.Vertices?.Count ?? 0;
                ws.Cells[rowIndex, 8].Value = p.ChildNozzles?.Count ?? 0;
                rowIndex++;
            }
            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, headers.Length, Math.Max(1, rowIndex - 1));
        }

        private void WriteOriginSheet(ExcelPackage pkg)
        {
            if (_source.OriginAlignment == null) return;
            var ws = pkg.Workbook.Worksheets.Add("Origin");
            string[] headers = { "Key", "Value" };
            ExcelFormattingHelper.WriteHeaderRow(ws, 1, headers);
            ws.Cells[2, 1].Value = "Method";
            ws.Cells[2, 2].Value = _source.OriginAlignment.Method;
            ws.Cells[3, 1].Value = "OffsetX";
            ws.Cells[3, 2].Value = _source.OriginAlignment.OffsetX;
            ws.Cells[4, 1].Value = "OffsetY";
            ws.Cells[4, 2].Value = _source.OriginAlignment.OffsetY;
            ws.Cells[5, 1].Value = "Samples";
            ws.Cells[5, 2].Value = _source.OriginAlignment.SampleCount;
            ws.Cells[6, 1].Value = "Anchor";
            ws.Cells[6, 2].Value = _source.OriginAlignment.AnchorKey;
            ws.Cells[7, 1].Value = "Note";
            ws.Cells[7, 2].Value = _source.OriginAlignment.Note;
            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, 2, 7);
        }

        private void AcceptExport()
        {
            // 체크된 행 중 Warning 제외 → JSON (LINK=Y 등 Warning은 Revit Insert 오인 방지)
            var nozzles = new List<MLinkAutoDesignDTO>();
            int skippedWarn = 0;
            foreach (DataGridViewRow row in _nozGrid.Rows)
            {
                if (!(row.Tag is MLinkAutoDesignDTO dto) || !IsChecked(row))
                    continue;
                if (dto.IsWarning)
                {
                    skippedWarn++;
                    continue;
                }
                nozzles.Add(CloneNozzle(dto));
            }

            var pipes = new List<MLinkPipeDTO>();
            foreach (DataGridViewRow row in _pipeGrid.Rows)
            {
                if (row.Tag is MLinkPipeDTO pipe && IsChecked(row))
                {
                    MLinkPipeDTO copy = ClonePipe(pipe);
                    // Child Warning도 제외
                    copy.ChildNozzles = (copy.ChildNozzles ?? new List<MLinkAutoDesignDTO>())
                        .Where(c => c != null && !c.IsWarning)
                        .ToList();
                    pipes.Add(copy);
                }
            }

            if (nozzles.Count == 0 && pipes.Count == 0)
            {
                MessageBox.Show(this,
                    skippedWarn > 0
                        ? $"Export할 변경 항목이 없습니다.\n(Warning {skippedWarn}건은 JSON에 포함하지 않습니다)"
                        : "Export할 항목을 하나 이상 선택하세요.",
                    "M-Link Preview", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (skippedWarn > 0)
            {
                MessageBox.Show(this,
                    $"Warning {skippedWarn}건은 JSON Export에서 제외됩니다.\n(LINK=Y 사용중 등 — Revit Apply 대상 아님)",
                    "M-Link Preview", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            FilteredPayload = new MLinkDesignPayload
            {
                SchemaVersion = _source.SchemaVersion > 0 ? _source.SchemaVersion : 2,
                IntentMode = _source.IntentMode,
                Project = _source.Project,
                OriginAlignment = _source.OriginAlignment,
                StandaloneNozzles = nozzles,
                NewPipes = pipes,
                Warnings = new List<MLinkExportWarning>()
            };
            FilteredPayload.RecalcActionCounts();

            Accepted = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void EnrichCadFileTimes(IList<MLinkAutoDesignDTO> nozzles)
        {
            if (nozzles == null) return;
            var byName = (_batchStats?.Files ?? new List<MLinkCadFileStat>())
                .Where(f => f != null && !string.IsNullOrWhiteSpace(f.FileName))
                .GroupBy(f => f.FileName.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (MLinkAutoDesignDTO n in nozzles)
            {
                if (n == null) continue;
                if (n.CadFileEarliestLocal.HasValue) continue;
                if (!string.IsNullOrWhiteSpace(n.SourceFileName) &&
                    byName.TryGetValue(n.SourceFileName.Trim(), out MLinkCadFileStat st))
                {
                    n.SourceFilePath = st.FilePath;
                    n.CadFileEarliestLocal = st.EarliestLocal;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(n.SourceFilePath) && File.Exists(n.SourceFilePath))
                {
                    var tmp = new MLinkCadFileStat { FilePath = n.SourceFilePath };
                    MLinkCadFileTimeHelper.FillFileTimes(tmp);
                    n.CadFileEarliestLocal = tmp.EarliestLocal;
                }
            }
        }

        private static bool IsChecked(DataGridViewRow row)
        {
            object v = row.Cells["Sel"].Value;
            return v is bool b && b;
        }

        private static string ResolveExistingDirectory(string pathOrDirectory)
        {
            if (string.IsNullOrWhiteSpace(pathOrDirectory))
                return null;

            try
            {
                string dir = pathOrDirectory.Trim();
                if (File.Exists(dir))
                    dir = Path.GetDirectoryName(dir);
                if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                    return dir;
            }
            catch
            {
                // ignore
            }

            return null;
        }

        private static MLinkAutoDesignDTO CloneNozzle(MLinkAutoDesignDTO src)
        {
            return new MLinkAutoDesignDTO
            {
                LateralNumber = src.LateralNumber,
                BDI = src.BDI,
                Utility = src.Utility,
                Size = src.Size,
                PosX = src.PosX,
                PosY = src.PosY,
                NozzleNumber = src.NozzleNumber,
                SourceFileName = src.SourceFileName,
                SourceFilePath = src.SourceFilePath,
                CadFileEarliestLocal = src.CadFileEarliestLocal,
                ActionType = src.ActionType,
                ChangeKind = src.ChangeKind,
                MappingResult = src.MappingResult,
                AsOf = src.AsOf,
                ChangeDetail = src.ChangeDetail,
                IsWarning = src.IsWarning,
                WarningCode = src.WarningCode,
                FrmBdi = src.FrmBdi,
                FrmUtility = src.FrmUtility,
                FrmSize = src.FrmSize,
                FrmPosX = src.FrmPosX,
                FrmPosY = src.FrmPosY,
                FrmLink = src.FrmLink,
                FrmRevitElementId = src.FrmRevitElementId,
                FrmBimGroupName = src.FrmBimGroupName,
                FrmConnectionTag = src.FrmConnectionTag,
                ExistingElementId = src.ExistingElementId,
                CadRawPosX = src.CadRawPosX,
                CadRawPosY = src.CadRawPosY
            };
        }

        private static MLinkPipeDTO ClonePipe(MLinkPipeDTO src)
        {
            return new MLinkPipeDTO
            {
                LateralNumber = src.LateralNumber,
                Utility = src.Utility,
                Size = src.Size,
                Vertices = src.Vertices != null
                    ? src.Vertices.Select(v => new MLinkPointDTO { X = v.X, Y = v.Y }).ToList()
                    : new List<MLinkPointDTO>(),
                ChildNozzles = (src.ChildNozzles ?? new List<MLinkAutoDesignDTO>())
                    .Select(CloneNozzle)
                    .ToList(),
                ActionType = src.ActionType,
                ChangeKind = src.ChangeKind,
                MappingResult = src.MappingResult,
                ChangeDetail = src.ChangeDetail
            };
        }
    }
}
