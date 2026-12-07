using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;


namespace JExporter
{
    /// <summary>
    /// AFC 설계 벤더사 전용 — FRM 대조 + Feedback DWG + 벤더 Excel.
    /// </summary>
    public class CheckAfcDataOrchestrator
    {
        private readonly FrmDatabaseService _frmDb = new FrmDatabaseService();
        private readonly DwgFileProcessor _dwgProcessor = new DwgFileProcessor();
        private readonly VendorFeedbackDwgService _feedbackDwg = new VendorFeedbackDwgService();
        private readonly VendorFeedbackExcelExporter _feedbackExcel = new VendorFeedbackExcelExporter();

        public void Run(Document document, string project)
        {
            Run(document, new CheckAfcRunOptions { Project = project, FolderScope = true });
        }

        public void Run(Document document, CheckAfcRunOptions options)
        {
            Logger.Configure();
            Logger.Info("==== CheckAFCData 시작 (AFC 설계 벤더 Feedback) ====");

            options = options ?? new CheckAfcRunOptions();
            string project = string.IsNullOrWhiteSpace(options.Project) ? "X1" : options.Project.Trim();
            Logger.Info("Project={Project}, FolderScope={Folder}", project, options.FolderScope);

            Editor ed = document.Editor;
            string currentFilePath = document.Database.Filename;
            if (string.IsNullOrEmpty(currentFilePath))
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n[CheckAFCData] 저장되지 않은 도면입니다. DWG를 저장한 후 다시 시도하세요.");
                return;
            }

            string folderPath = Path.GetDirectoryName(currentFilePath);
            string[] dwgFiles = options.FolderScope && Directory.Exists(folderPath)
                ? Directory.GetFiles(folderPath, "*.dwg")
                : new[] { currentFilePath };

            // 현재 열린 파일은 마지막에 Active DB로 처리 — 공유 잠금/순서 문제 회피
            dwgFiles = OrderFilesForProcessing(dwgFiles, currentFilePath);

            var targets = new List<TargetEQPInfo>();
            var vendorRows = new List<VendorFeedbackRow>();
            var htmlSections = new List<CheckAfcHtmlFileSection>();
            int nProcessed = 0;
            int nOk = 0;

            if (!_frmDb.Open())
            {
                CadEditorHelper.WriteEdAndLog(ed, "[CheckAFCData] FRM DB 접속 실패 — DB Safer / 네트워크를 확인하세요.");
                return;
            }

            CadEditorHelper.WriteEdAndLog(
                ed,
                $"\n[CheckAFCData] Project={project}, Scope={(options.FolderScope ? $"폴더 {dwgFiles.Length}개" : "현재 파일")} — FRM 대조 + Feedback DWG/Excel");

            try
            {
                foreach (string filePath in dwgFiles)
                {
                    string nameOnly = Path.GetFileNameWithoutExtension(filePath) ?? string.Empty;
                    if (nameOnly.IndexOf("_SDS_Feedback_", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;

                    nProcessed++;
                    try
                    {
                        CadEditorHelper.WriteEdAndLog(ed, $"\n>>>[{nProcessed}] {Path.GetFileName(filePath)}");

                        var result = _dwgProcessor.Process(
                            filePath,
                            targets,
                            _frmDb,
                            requireKnownFloor: false,
                            activeDocument: document);

                        if (result.IsSkipped || result.File == null)
                        {
                            CadEditorHelper.WriteEdAndLog(ed, " — SKIP");
                            htmlSections.Add(new CheckAfcHtmlFileSection
                            {
                                FileName = nameOnly,
                                FilePath = filePath,
                                Skipped = true,
                                SkipMessage = "Floor Unknown 또는 추출 불가"
                            });
                            continue;
                        }

                        nOk++;
                        htmlSections.Add(CheckAfcCompareRowBuilder.FromFileResult(result.File));
                        var fb = _feedbackDwg.Create(result.File, document);
                        CadEditorHelper.WriteEdAndLog(ed, $"\n  {fb.Message}");
                        if (!string.IsNullOrEmpty(fb.OutputPath))
                            CadEditorHelper.WriteEdAndLog(ed, $"\n  DWG → {fb.OutputPath}");

                        foreach (VendorFeedbackRow row in fb.Rows)
                        {
                            row.FeedbackDwgPath = fb.OutputPath;
                            vendorRows.Add(row);
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Warning(ex, "[CheckAFCData] 파일 처리 실패 — {Path}", filePath);
                        CadEditorHelper.WriteEdAndLog(ed, $"\n  오류: {ex.Message}");
                    }
                }

                if (vendorRows.Count > 0)
                {
                    string xlsx = _feedbackExcel.Export(folderPath, project, vendorRows);
                    if (!string.IsNullOrEmpty(xlsx))
                        CadEditorHelper.WriteEdAndLog(ed, $"\n[CheckAFCData] Excel → {xlsx}");
                }
                else
                {
                    CadEditorHelper.WriteEdAndLog(ed, "\n[CheckAFCData] Feedback 대상(차이/오류) 없음 — Excel 미생성");
                }

                if (options.ExportHtmlReport && htmlSections.Count > 0)
                {
                    CheckAfcHtmlReport report = CheckAfcCompareRowBuilder.BuildReport(project, htmlSections);
                    string htmlPath = CheckAfcCompareHtmlExporter.Export(report, folderPath);
                    if (!string.IsNullOrEmpty(htmlPath))
                    {
                        CadEditorHelper.WriteEdAndLog(ed, $"\n[CheckAFCData] HTML 리포트 → {htmlPath}");
                        CheckAfcCompareHtmlExporter.TryOpen(htmlPath);
                    }
                }

                CadEditorHelper.WriteEdAndLog(
                    ed,
                    $"\n[CheckAFCData] 완료 — 처리 {nOk} EA, Feedback 행 {vendorRows.Count} EA");
            }
            finally
            {
                _frmDb.Dispose();
            }

            Logger.Info("==== CheckAFCData 종료 ====");
        }

        /// <summary>현재 열린 DWG는 맨 뒤로 — Active Document 경로로 처리.</summary>
        private static string[] OrderFilesForProcessing(string[] files, string currentFilePath)
        {
            if (files == null || files.Length <= 1)
                return files ?? Array.Empty<string>();

            string currentFull = Path.GetFullPath(currentFilePath);
            var others = new List<string>();
            string current = null;
            foreach (string f in files)
            {
                if (string.Equals(Path.GetFullPath(f), currentFull, StringComparison.OrdinalIgnoreCase))
                    current = f;
                else
                    others.Add(f);
            }

            if (current != null)
                others.Add(current);
            return others.ToArray();
        }
    }
}
