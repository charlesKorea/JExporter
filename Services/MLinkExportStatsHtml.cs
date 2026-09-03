using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;


namespace JExporter
{
    /// <summary>
    /// 다중 CAD Export 통계 HTML — Revit MLinkDesignAssuranceHtml 과 동일 톤.
    /// </summary>
    public static class MLinkExportStatsHtml
    {
        public static string Export(MLinkExportBatchStats stats, string exportDirectory)
        {
            if (stats == null)
                return null;

            try
            {
                string folder = string.IsNullOrWhiteSpace(exportDirectory)
                    ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                    : exportDirectory;
                Directory.CreateDirectory(folder);

                string fileName = $"MLink_ExportStats_{DateTime.Now:yyMMdd_HHmmss}.html";
                string savePath = Path.Combine(folder, fileName);
                File.WriteAllText(savePath, BuildHtml(stats), Encoding.UTF8);
                Logger.Info("[M-Link][ExportStatsHTML] 생성 완료 — {Path}", savePath);
                return savePath;
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "[M-Link][ExportStatsHTML] 생성 실패");
                return null;
            }
        }

        public static bool TryOpen(string htmlPath)
        {
            if (string.IsNullOrWhiteSpace(htmlPath) || !File.Exists(htmlPath))
                return false;
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = htmlPath,
                    UseShellExecute = true
                });
                return true;
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "[M-Link][ExportStatsHTML] 브라우저 오픈 실패");
                return false;
            }
        }

        private static string BuildHtml(MLinkExportBatchStats s)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"ko\"><head><meta charset=\"utf-8\"/>");
            sb.AppendLine("<title>M-Link CAD Export Stats</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body{font-family:Segoe UI,sans-serif;margin:24px;color:#1f2a33;background:#f5f7fa;}");
            sb.AppendLine("h1{font-size:20px;margin:0 0 8px;}");
            sb.AppendLine("h2{font-size:16px;margin:20px 0 8px;}");
            sb.AppendLine(".meta{color:#667;font-size:13px;margin-bottom:16px;}");
            sb.AppendLine(".cards{display:flex;gap:12px;flex-wrap:wrap;margin-bottom:20px;}");
            sb.AppendLine(".card{background:#fff;border:1px solid #dde3ea;border-radius:6px;padding:12px 16px;min-width:110px;}");
            sb.AppendLine(".card b{display:block;font-size:22px;}");
            sb.AppendLine(".card.warn b{color:#b45309;}");
            sb.AppendLine("table{border-collapse:collapse;width:100%;background:#fff;margin-bottom:12px;}");
            sb.AppendLine("th,td{border:1px solid #dde3ea;padding:6px 8px;font-size:12px;text-align:left;}");
            sb.AppendLine("th{background:#2c3e50;color:#fff;}");
            sb.AppendLine("tr.skip{background:#f0f0f0;color:#666;}");
            sb.AppendLine("tr.err{background:#fde8e8;}");
            sb.AppendLine("tr.ok{background:#fff;}");
            sb.AppendLine(".note{margin-top:16px;font-size:12px;color:#666;}");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine("<h1>M-Link CAD Export Stats</h1>");
            sb.AppendLine(
                $"<div class=\"meta\">Project: <b>{H(s.Project)}</b> · IntentMode: <b>{H(s.IntentMode)}</b> · " +
                $"생성: {s.GeneratedAt:yyyy-MM-dd HH:mm:ss}</div>");

            if (!string.IsNullOrWhiteSpace(s.JsonPath))
                sb.AppendLine($"<div class=\"meta\">JSON: {H(s.JsonPath)}</div>");

            // KPI cards
            sb.AppendLine("<div class=\"cards\">");
            sb.AppendLine($"<div class=\"card\"><span>CAD Files</span><b>{s.TotalFiles}</b></div>");
            sb.AppendLine($"<div class=\"card\"><span>Target</span><b>{s.TargetFiles}</b></div>");
            sb.AppendLine($"<div class=\"card\"><span>Skipped</span><b>{s.SkippedFiles}</b></div>");
            sb.AppendLine($"<div class=\"card{(s.ErrorFiles > 0 ? " warn" : "")}\"><span>Errors</span><b>{s.ErrorFiles}</b></div>");
            sb.AppendLine($"<div class=\"card\"><span>Export Standalone</span><b>{s.ExportedStandalone}</b></div>");
            sb.AppendLine($"<div class=\"card warn\"><span>Export Warnings</span><b>{s.ExportedWarnings}</b></div>");
            sb.AppendLine($"<div class=\"card\"><span>Export NewPipes</span><b>{s.ExportedNewPipes}</b></div>");
            sb.AppendLine("</div>");

            // Origin
            if (s.OriginAlignment != null)
            {
                var o = s.OriginAlignment;
                sb.AppendLine("<h2>Origin Alignment (CAD → FRM frame)</h2>");
                sb.AppendLine("<table><tr><th>Method</th><th>Offset X</th><th>Offset Y</th><th>Samples</th><th>Anchor</th><th>Note</th></tr>");
                sb.AppendLine("<tr>" +
                    $"<td>{H(o.Method)}</td>" +
                    $"<td>{o.OffsetX:0.##}</td>" +
                    $"<td>{o.OffsetY:0.##}</td>" +
                    $"<td>{o.SampleCount}</td>" +
                    $"<td>{H(o.AnchorKey)}</td>" +
                    $"<td>{H(o.Note)}</td>" +
                    "</tr></table>");
                sb.AppendLine("<p class=\"meta\">Revit Autopilot: Offset = BIM − CAD(anchor). CAD Diff: Offset = FRM − CAD(first matched LN+NO).</p>");
            }

            // ChangeKind / MappingResult
            sb.AppendLine("<h2>Change Kind (Exported)</h2>");
            AppendCountTable(sb, s.ChangeKindCounts);

            sb.AppendLine("<h2>Mapping Result (Exported)</h2>");
            AppendCountTable(sb, s.MappingResultCounts);

            // Per-file contribution to export
            if (s.ExportedByFile != null && s.ExportedByFile.Count > 0)
            {
                sb.AppendLine("<h2>Exported rows by Source CAD</h2>");
                sb.AppendLine("<table><tr><th>CAD File</th><th>Standalone rows</th></tr>");
                foreach (var kv in s.ExportedByFile.OrderByDescending(k => k.Value))
                    sb.AppendLine($"<tr><td>{H(kv.Key)}</td><td>{kv.Value}</td></tr>");
                sb.AppendLine("</table>");
            }

            // Target Revit file (BIM Group) — AFC CAD → 어느 Revit 중앙파일로 가는지
            if (s.ExportedByRevitFile != null && s.ExportedByRevitFile.Count > 0)
            {
                sb.AppendLine("<h2>Target Revit File (BIM Group)</h2>");
                sb.AppendLine("<p class=\"meta\">FRM configurationlog.name — LN+NO → bimID → BIM Group 맵핑 결과</p>");
                sb.AppendLine("<table><tr><th>Revit File (BIM Group)</th><th>Nozzle rows</th></tr>");
                foreach (var kv in s.ExportedByRevitFile.OrderByDescending(k => k.Value))
                    sb.AppendLine($"<tr><td>{H(kv.Key)}</td><td>{kv.Value}</td></tr>");
                sb.AppendLine("</table>");
            }

            // File scan table
            sb.AppendLine("<h2>CAD File Scan</h2>");
            sb.AppendLine("<table><tr><th>#</th><th>File</th><th>Status</th><th>Nozzles</th><th>NewPipes</th><th>Std/Total Blocks</th><th>Message</th></tr>");
            int i = 1;
            foreach (MLinkCadFileStat f in s.Files ?? new List<MLinkCadFileStat>())
            {
                string cls = f.HasError ? "err" : (f.IsTarget ? "ok" : "skip");
                string status = f.HasError ? "ERROR" : (f.IsTarget ? "OK" : "SKIP");
                sb.AppendLine($"<tr class=\"{cls}\">" +
                    $"<td>{i++}</td>" +
                    $"<td>{H(f.FileName)}</td>" +
                    $"<td>{status}</td>" +
                    $"<td>{f.ExtractedNozzles}</td>" +
                    $"<td>{f.ExtractedNewPipes}</td>" +
                    $"<td>{f.StandardBlocks}/{f.TotalNozzleBlocks}</td>" +
                    $"<td>{H(f.Message)}</td>" +
                    "</tr>");
            }
            sb.AppendLine("</table>");

            sb.AppendLine("<p class=\"note\">본 리포트는 CAD Export 배치 통계용입니다. Revit Design Assurance / FRM Spec Gate KPI와 분리됩니다.</p>");
            sb.AppendLine("</body></html>");
            return sb.ToString();
        }

        private static void AppendCountTable(StringBuilder sb, Dictionary<string, int> map)
        {
            if (map == null || map.Count == 0)
            {
                sb.AppendLine("<p class=\"meta\">(없음)</p>");
                return;
            }

            sb.AppendLine("<table><tr><th>Key</th><th>Count</th></tr>");
            foreach (var kv in map.OrderByDescending(k => k.Value))
                sb.AppendLine($"<tr><td>{H(kv.Key)}</td><td>{kv.Value}</td></tr>");
            sb.AppendLine("</table>");
        }

        private static string H(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;");
        }
    }
}
