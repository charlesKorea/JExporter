using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;


using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace JExporter
{
    /// <summary>
    /// M-Link 추출 오케스트레이터.
    /// 현재 파일 또는 폴더 전체 → (선택) FRM Diff → WinForms Preview → JSON.
    /// </summary>
    public class MLinkExtractOrchestrator
    {
        private readonly MLinkDwgScanner _scanner = new MLinkDwgScanner();
        private readonly MLinkExportService _exporter = new MLinkExportService();
        private readonly MLinkFrmChangeDiffService _diff = new MLinkFrmChangeDiffService();
        private readonly RawFrmCompareExcelExporter _rawFrmExcel = new RawFrmCompareExcelExporter();

        public void Run(Document document)
        {
            Logger.Configure();
            Logger.Info("==== MakeJsonForRevit 시작 ====");

            Editor ed = document.Editor;
            string currentFilePath = document.Database.Filename;

            if (string.IsNullOrWhiteSpace(currentFilePath))
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] 저장되지 않은 도면입니다. DWG를 저장한 후 다시 시도하세요.");
                return;
            }

            if (!TryPromptProject(ed, out string project))
                return;
            if (!TryPromptScope(ed, currentFilePath, out bool folderScope, out string[] dwgFiles))
                return;
            if (!TryPromptExportPathMode(ed, out MLinkExportPathMode pathMode))
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] 내보내기 경로 선택이 취소되었습니다.");
                return;
            }
            var opts = new MLinkRunOptions
            {
                Project = project,
                FolderScope = folderScope,
                ExportPathMode = pathMode,
                ExportRawFrmCompareExcel = false,
                ExtractionMode = MLinkExtractionMode.ChangedOnly
            };
            Run(document, opts);
        }

        public void Run(Document document, MLinkRunOptions options)
        {
            Logger.Configure();
            Logger.Info("==== MakeJsonForRevit 시작 (UI Options) ====");

            Editor ed = document.Editor;
            string currentFilePath = document.Database.Filename;
            if (string.IsNullOrWhiteSpace(currentFilePath))
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] 저장되지 않은 도면입니다. DWG를 저장한 후 다시 시도하세요.");
                return;
            }

            options = options ?? new MLinkRunOptions();
            string project = string.IsNullOrWhiteSpace(options.Project) ? "X1" : options.Project;
            bool folderScope = options.FolderScope;
            string[] dwgFiles = folderScope
                ? (Directory.Exists(Path.GetDirectoryName(currentFilePath))
                    ? Directory.GetFiles(Path.GetDirectoryName(currentFilePath), "*.dwg")
                    : new[] { currentFilePath })
                : new[] { currentFilePath };
            MLinkExportPathMode pathMode = options.ExportPathMode;

            string exportDirectory = MLinkExportPathResolver.Resolve(pathMode, currentFilePath);
            if (string.IsNullOrWhiteSpace(exportDirectory))
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] 내보내기 경로를 결정할 수 없습니다.");
                return;
            }

            CadEditorHelper.WriteEdAndLog(
                ed,
                $"\n[M-Link] Project={project}, Scope={(folderScope ? $"폴더 {dwgFiles.Length}개" : "현재 파일")}, " +
                $"ExportDir={exportDirectory}");

            // 1) Scan (+ folder progress UI)
            List<MLinkScanResult> scans = ScanDocuments(
                document, ed, currentFilePath, folderScope, dwgFiles, out bool cancelled);

            if (cancelled)
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] 폴더 스캔이 취소되었습니다.");
                return;
            }

            var batchStats = BuildFileStatsFromScans(scans, project);

            MLinkDesignPayload fullPayload = MLinkPayloadSeparator.MergeScans(scans);
            fullPayload.Project = project;
            fullPayload.IntentMode = MLinkIntentModes.Full;

            int fullNoz = fullPayload.StandaloneNozzles?.Count ?? 0;
            int fullPipe = fullPayload.NewPipes?.Count ?? 0;
            CadEditorHelper.WriteEdAndLog(
                ed,
                $"\n[M-Link] 스캔 합계 — Standalone={fullNoz}, NewPipes={fullPipe}");

            if (fullNoz == 0 && fullPipe == 0)
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] 추출된 노즐/배관이 없습니다.");
                // 스캔 통계만이라도 HTML로 남김
                batchStats.IntentMode = "N/A";
                batchStats.ExportDirectory = exportDirectory;
                string emptyHtml = MLinkExportStatsHtml.Export(batchStats, exportDirectory);
                if (!string.IsNullOrEmpty(emptyHtml))
                {
                    CadEditorHelper.WriteEdAndLog(ed, $"\n[M-Link] Scan Stats HTML → {emptyHtml}");
                    MLinkExportStatsHtml.TryOpen(emptyHtml);
                }
                return;
            }

            // 2) FRM Diff (실패 시 Full)
            MLinkDesignPayload exportPayload = fullPayload;
            bool frmOk = false;
            List<FRMDBNozzleInfo> frmNozzles = null;

            bool useFrmDiff = options.ExtractionMode == MLinkExtractionMode.ChangedOnly;
            try
            {
                if (useFrmDiff || options.ExportRawFrmCompareExcel)
                {
                    using (var frmDb = new FrmDatabaseService())
                    {
                        if (frmDb.Open())
                        {
                            frmNozzles = frmDb.LoadNozzlesForProject(project);
                            frmOk = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "[M-Link] FRM 조회 실패 — Full Export로 폴백");
                CadEditorHelper.WriteEdAndLog(ed, $"\n[M-Link] FRM 조회 실패 → 전체 블록 Export: {ex.Message}");
            }

            if (useFrmDiff && frmOk && frmNozzles != null)
            {
                CadEditorHelper.WriteEdAndLog(ed, $"\n[M-Link] FRM 로드 OK — {frmNozzles.Count} EA (Project={project})");
                if (options.ExportRawFrmCompareExcel)
                    ExportRawFrmCompareExcel(ed, scans, frmNozzles, project, folderScope);
                exportPayload = _diff.BuildChangedPayload(fullPayload, frmNozzles, project);
                if (exportPayload.OriginAlignment != null)
                {
                    var o = exportPayload.OriginAlignment;
                    CadEditorHelper.WriteEdAndLog(
                        ed,
                        $"\n[M-Link] Origin {o.Method}: offset=({o.OffsetX:F2},{o.OffsetY:F2}), samples={o.SampleCount}, anchor={o.AnchorKey}");
                }
            }
            else if (useFrmDiff && !frmOk)
            {
                exportPayload.IntentMode = MLinkIntentModes.Full;
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] IntentMode=Full (FRM 미사용)");
            }
            else if (!useFrmDiff)
            {
                exportPayload.IntentMode = MLinkIntentModes.Full;
            }

            // 3) WinForms Preview (체크 선택) — Warning은 Preview만, JSON 제외
            if (!TryShowPreview(exportPayload, currentFilePath, batchStats, out MLinkDesignPayload selectedPayload))
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] 사용자가 Export를 취소했습니다.");
                return;
            }

            // 4) Export JSON (Target Revit file 단위 분할)
            IList<MLinkExportResult> exportResults = _exporter.ExportByRevitFile(selectedPayload, exportDirectory);
            if (exportResults == null || exportResults.Count == 0 || exportResults.All(r => !r.Success))
            {
                string err = exportResults == null ? "Export 결과 없음" : string.Join("; ", exportResults.Where(r => !r.Success).Select(r => r.ErrorMessage));
                CadEditorHelper.WriteEdAndLog(ed, $"\n[M-Link] Export 실패: {err}");
                return;
            }
            foreach (MLinkExportResult one in exportResults.Where(r => r.Success))
            {
                CadEditorHelper.WriteEdAndLog(ed, $"\n[M-Link] Export JSON → {one.FilePath}");
            }

            // 5) 다중 CAD 통계 HTML (Revit Design Assurance 대응)
            string firstJson = exportResults.FirstOrDefault(r => r.Success)?.FilePath;
            EnrichExportStats(batchStats, selectedPayload, firstJson, exportDirectory);
            string htmlPath = MLinkExportStatsHtml.Export(batchStats, exportDirectory);
            if (!string.IsNullOrEmpty(htmlPath))
            {
                CadEditorHelper.WriteEdAndLog(ed, $"\n[M-Link] Export Stats HTML → {htmlPath}");
                MLinkExportStatsHtml.TryOpen(htmlPath);
            }

            Logger.Info("==== MakeJsonForRevit 종료 ====");
        }

        private static MLinkExportBatchStats BuildFileStatsFromScans(IList<MLinkScanResult> scans, string project)
        {
            var stats = new MLinkExportBatchStats { Project = project };
            foreach (MLinkScanResult s in scans ?? Array.Empty<MLinkScanResult>())
            {
                if (s == null) continue;
                var fileStat = new MLinkCadFileStat
                {
                    FileName = s.SourceFileName,
                    FilePath = s.SourceFilePath,
                    IsTarget = s.IsTarget,
                    HasError = !s.IsTarget &&
                               !string.IsNullOrEmpty(s.SkipReason) &&
                               s.SkipReason.StartsWith("오류", StringComparison.OrdinalIgnoreCase),
                    Message = s.IsTarget ? "OK" : (s.SkipReason ?? "SKIP"),
                    ExtractedNozzles = s.Nozzles?.Count ?? 0,
                    ExtractedNewPipes = s.NewPipes?.Count ?? 0,
                    StandardBlocks = s.StandardBlockCount,
                    TotalNozzleBlocks = s.TotalNozzleBlockCount
                };
                MLinkCadFileTimeHelper.FillFileTimes(fileStat);
                stats.Files.Add(fileStat);

                // DTO에 파일 경로·시각 스냅샷
                void Enrich(MLinkAutoDesignDTO n)
                {
                    if (n == null) return;
                    n.SourceFilePath = s.SourceFilePath;
                    n.CadFileEarliestLocal = fileStat.EarliestLocal;
                    if (string.IsNullOrWhiteSpace(n.SourceFileName))
                        n.SourceFileName = s.SourceFileName;
                }

                foreach (MLinkAutoDesignDTO n in s.Nozzles ?? new List<MLinkAutoDesignDTO>())
                    Enrich(n);
                foreach (MLinkPipeDTO p in s.NewPipes ?? new List<MLinkPipeDTO>())
                {
                    foreach (MLinkAutoDesignDTO c in p?.ChildNozzles ?? new List<MLinkAutoDesignDTO>())
                        Enrich(c);
                }
            }
            return stats;
        }

        private void ExportRawFrmCompareExcel(
            Editor ed,
            IList<MLinkScanResult> scans,
            IList<FRMDBNozzleInfo> frmNozzles,
            string project,
            bool folderScope)
        {
            int exported = 0;
            foreach (MLinkScanResult scan in scans ?? Array.Empty<MLinkScanResult>())
            {
                if (scan == null || !scan.IsTarget || scan.DesignPayload == null)
                    continue;

                string dir = Path.GetDirectoryName(scan.SourceFilePath);
                if (string.IsNullOrWhiteSpace(dir))
                    continue;

                MLinkOriginAlignment origin = _diff.ComputeOriginForPayload(scan.DesignPayload, frmNozzles);
                IList<RawFrmCompareRow> rows = _diff.BuildRawCompareRows(
                    scan.DesignPayload, frmNozzles, project, origin);
                if (rows == null || rows.Count == 0)
                    continue;

                string path = _rawFrmExcel.Export(
                    dir,
                    scan.SourceFileName,
                    project,
                    rows,
                    origin,
                    includeDwgNameInFileName: folderScope);
                if (string.IsNullOrEmpty(path))
                    continue;

                exported++;
                CadEditorHelper.WriteEdAndLog(ed, $"\n[M-Link] Raw FRM Compare Excel → {path}");
            }

            if (exported == 0)
                CadEditorHelper.WriteEdAndLog(ed, "\n[M-Link] Raw FRM Compare Excel — 저장 대상 없음");
        }

        private static void EnrichExportStats(
            MLinkExportBatchStats stats,
            MLinkDesignPayload exported,
            string jsonPath,
            string exportDirectory)
        {
            if (stats == null || exported == null) return;

            stats.IntentMode = exported.IntentMode;
            stats.JsonPath = jsonPath;
            stats.ExportDirectory = exportDirectory;
            stats.OriginAlignment = exported.OriginAlignment;
            stats.ExportedStandalone = exported.StandaloneNozzles?.Count ?? 0;
            stats.ExportedWarnings = exported.StandaloneNozzles?.Count(n => n != null && n.IsWarning) ?? 0;
            stats.ExportedNewPipes = exported.NewPipes?.Count ?? 0;

            void Bump(Dictionary<string, int> map, string key)
            {
                if (string.IsNullOrWhiteSpace(key)) key = "(empty)";
                if (!map.ContainsKey(key)) map[key] = 0;
                map[key]++;
            }

            foreach (MLinkAutoDesignDTO n in exported.StandaloneNozzles ?? new List<MLinkAutoDesignDTO>())
            {
                if (n == null) continue;
                Bump(stats.ChangeKindCounts, n.ChangeKind);
                Bump(stats.MappingResultCounts, n.MappingResult);
                string file = string.IsNullOrWhiteSpace(n.SourceFileName) ? "(unknown)" : n.SourceFileName;
                Bump(stats.ExportedByFile, file);
                string revit = string.IsNullOrWhiteSpace(n.FrmBimGroupName) ? "(unmapped)" : n.FrmBimGroupName;
                Bump(stats.ExportedByRevitFile, revit);
            }

            foreach (MLinkPipeDTO p in exported.NewPipes ?? new List<MLinkPipeDTO>())
            {
                if (p == null) continue;
                Bump(stats.ChangeKindCounts, "PIPE:" + (p.ChangeKind ?? ""));
                Bump(stats.MappingResultCounts, "PIPE:" + (p.MappingResult ?? ""));
                foreach (MLinkAutoDesignDTO c in p.ChildNozzles ?? new List<MLinkAutoDesignDTO>())
                {
                    if (c == null) continue;
                    string revit = string.IsNullOrWhiteSpace(c.FrmBimGroupName) ? "(unmapped)" : c.FrmBimGroupName;
                    Bump(stats.ExportedByRevitFile, revit);
                }
            }
        }

        private List<MLinkScanResult> ScanDocuments(
            Document document,
            Editor ed,
            string currentFilePath,
            bool folderScope,
            string[] dwgFiles,
            out bool cancelled)
        {
            cancelled = false;
            var scans = new List<MLinkScanResult>();

            if (!folderScope)
            {
                MLinkScanResult one = _scanner.ScanActiveDocument(document);
                scans.Add(one);
                if (!one.IsTarget)
                    CadEditorHelper.WriteEdAndLog(ed, $"\n[M-Link] 비대상 — {one.SkipReason}");
                return scans;
            }

            int ok = 0, skip = 0, error = 0;
            using (var progress = new MLinkBatchProgressForm(dwgFiles.Length))
            {
                progress.Begin();
                progress.AppendLog($"폴더 스캔 시작 — {dwgFiles.Length}개 DWG");

            // 스캔 중 오류는 HasError로 표시
            for (int i = 0; i < dwgFiles.Length; i++)
            {
                if (progress.CancelRequested)
                {
                    cancelled = true;
                    progress.AppendLog("스캔 중단됨");
                    break;
                }

                string path = dwgFiles[i];
                string name = Path.GetFileName(path);
                progress.Report(i, dwgFiles.Length, name, $"스캔 중: {name}", ok, skip, error);

                try
                {
                    MLinkScanResult result;
                    if (string.Equals(path, currentFilePath, StringComparison.OrdinalIgnoreCase))
                        result = _scanner.ScanActiveDocument(document);
                    else
                        result = _scanner.ScanDwgFile(path);

                    scans.Add(result);

                    if (result.IsTarget)
                    {
                        ok++;
                        int noz = result.Nozzles?.Count ?? 0;
                        int pipe = result.NewPipes?.Count ?? 0;
                        progress.Report(
                            i + 1, dwgFiles.Length, name,
                            $"OK — Nozzles={noz}, NewPipes={pipe}",
                            ok, skip, error);
                    }
                    else
                    {
                        skip++;
                        progress.Report(
                            i + 1, dwgFiles.Length, name,
                            $"스킵 — {result.SkipReason}",
                            ok, skip, error);
                    }
                }
                catch (Exception ex)
                {
                    error++;
                    Logger.Warning(ex, "[M-Link] DWG 스캔 실패 {Path}", path);
                    scans.Add(new MLinkScanResult
                    {
                        IsTarget = false,
                        SourceFilePath = path,
                        SourceFileName = Path.GetFileNameWithoutExtension(path),
                        SkipReason = $"오류 — {ex.Message}"
                    });
                    progress.Report(
                        i + 1, dwgFiles.Length, name,
                        $"오류 — {ex.Message}",
                        ok, skip, error);
                }
            }

                if (!cancelled)
                {
                    progress.Report(dwgFiles.Length, dwgFiles.Length, "", "스캔 완료", ok, skip, error);
                    progress.Complete($"완료 — 대상 {ok} / 스킵 {skip} / 오류 {error}");
                    // 결과 확인용 짧은 대기 후 자동 닫기 (닫기 버튼으로도 가능)
                    var waitUntil = DateTime.UtcNow.AddMilliseconds(800);
                    while (DateTime.UtcNow < waitUntil && progress.Visible)
                        System.Windows.Forms.Application.DoEvents();
                }

                try { progress.Close(); }
                catch { /* ignore */ }
            }

            CadEditorHelper.WriteEdAndLog(
                ed,
                $"\n[M-Link] 폴더 스캔 결과 — 대상 {ok}, 스킵 {skip}, 오류 {error}" +
                (cancelled ? " (취소됨)" : string.Empty));

            return scans;
        }

        private static bool TryShowPreview(
            MLinkDesignPayload payload,
            string currentCadFilePath,
            MLinkExportBatchStats batchStats,
            out MLinkDesignPayload selected)
        {
            selected = null;
            string drawingDirectory = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(currentCadFilePath))
                    drawingDirectory = Path.GetDirectoryName(currentCadFilePath);
            }
            catch
            {
                drawingDirectory = null;
            }

            using (var form = new MLinkExportPreviewForm(payload, drawingDirectory, batchStats))
            {
                DialogResult dr;
                try
                {
                    dr = AcApp.ShowModalDialog(form);
                }
                catch
                {
                    dr = form.ShowDialog();
                }

                if (dr != DialogResult.OK || !form.Accepted || form.FilteredPayload == null)
                    return false;

                selected = form.FilteredPayload;
                return true;
            }
        }

        private static bool TryPromptProject(Editor ed, out string project)
        {
            project = null;
            var opts = new PromptStringOptions("\n프로젝트 라인 (X1/PH1/PH2): ")
            {
                AllowSpaces = false
            };
            PromptResult pr = ed.GetString(opts);
            if (pr.Status != PromptStatus.OK)
                return false;
            if (!ProjectLineResolver.TryParse(pr.StringResult, out project, out string err))
            {
                CadEditorHelper.WriteEdAndLog(ed, $"\n{err}");
                return false;
            }
            return true;
        }

        private static bool TryPromptScope(Editor ed, string currentFilePath, out bool folderScope, out string[] dwgFiles)
        {
            folderScope = false;
            dwgFiles = new[] { currentFilePath };

            string folder = Path.GetDirectoryName(currentFilePath);
            string[] all = Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.dwg")
                : new[] { currentFilePath };

            var opts = new PromptKeywordOptions(
                $"\n스캔 범위 [Current=현재파일/Folder=폴더전체 {all.Length}개] <Current>: ",
                "Current Folder")
            {
                AllowNone = true
            };
            opts.Keywords.Default = "Current";

            PromptResult pr = ed.GetKeywords(opts);
            if (pr.Status == PromptStatus.Cancel)
                return false;

            if (pr.Status != PromptStatus.None &&
                string.Equals(pr.StringResult, "Folder", StringComparison.OrdinalIgnoreCase))
            {
                folderScope = true;
                dwgFiles = all;
            }

            return true;
        }

        private static bool TryPromptExportPathMode(Editor ed, out MLinkExportPathMode mode)
        {
            mode = MLinkExportPathMode.CadFileDirectory;

            var opts = new PromptKeywordOptions(
                "\nM-Link JSON 저장 경로 [CAD=도면폴더/DLL=어셈블리폴더] <CAD>: ",
                "CAD DLL")
            {
                AllowNone = true
            };
            opts.Keywords.Default = "CAD";

            PromptResult pr = ed.GetKeywords(opts);
            if (pr.Status == PromptStatus.Cancel)
                return false;

            if (pr.Status != PromptStatus.None &&
                string.Equals(pr.StringResult, "DLL", StringComparison.OrdinalIgnoreCase))
            {
                mode = MLinkExportPathMode.DllDirectory;
            }

            return true;
        }
    }
}
