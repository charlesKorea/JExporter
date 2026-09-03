using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

using OfficeOpenXml;


namespace JExporter
{
    /// <summary>
    /// 벤더사 전용 Feedback Excel — FRM 상이/오류 + DWG Feedback 배치 결과.
    /// (출도검토 종합 Excel과 분리)
    /// </summary>
    public class VendorFeedbackExcelExporter
    {
        public string Export(string directory, string project, IList<VendorFeedbackRow> rows)
        {
            if (rows == null || rows.Count == 0)
                return null;

            string dir = string.IsNullOrWhiteSpace(directory)
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : directory;
            Directory.CreateDirectory(dir);

            string path = Path.Combine(
                dir,
                $"SDS_Vendor_Feedback_{project ?? "PRJ"}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

            try
            {
                using (var pkg = new ExcelPackage())
                {
                    WriteSummary(pkg, project, rows);
                    WriteDetail(pkg, rows);
                    WriteErrorsOnly(pkg, rows);
                    pkg.SaveAs(new FileInfo(path));
                }

                Logger.Info("[VendorFeedback] Excel 저장 — {Path}, Rows={Count}", path, rows.Count);
                return path;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "[VendorFeedback] Excel 저장 실패");
                return null;
            }
        }

        private static void WriteSummary(ExcelPackage pkg, string project, IList<VendorFeedbackRow> rows)
        {
            var ws = pkg.Workbook.Worksheets.Add("Summary");
            ws.Cells[1, 1].Value = "SDS Vendor Feedback — Summary";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 14;

            ws.Cells[3, 1].Value = "Project";
            ws.Cells[3, 2].Value = project ?? "-";
            ws.Cells[4, 1].Value = "Generated";
            ws.Cells[4, 2].Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            ws.Cells[5, 1].Value = "Total rows";
            ws.Cells[5, 2].Value = rows.Count;
            ws.Cells[6, 1].Value = "Placed on DWG";
            ws.Cells[6, 2].Value = rows.Count(row => string.Equals(row.FeedbackStatus, "PLACED", StringComparison.OrdinalIgnoreCase));
            ws.Cells[7, 1].Value = "Skipped";
            ws.Cells[7, 2].Value = rows.Count(row => string.Equals(row.FeedbackStatus, "SKIP", StringComparison.OrdinalIgnoreCase));

            ws.Cells[9, 1].Value = "By MappingResult";
            ws.Cells[9, 1].Style.Font.Bold = true;
            int rowIndex = 10;
            foreach (var g in rows.GroupBy(x => x.MappingResult ?? "(empty)").OrderByDescending(x => x.Count()))
            {
                ws.Cells[rowIndex, 1].Value = g.Key;
                ws.Cells[rowIndex, 2].Value = g.Count();
                rowIndex++;
            }

            ws.Cells[3, 1, 7, 1].Style.Font.Bold = true;
            ws.Column(1).Width = 28;
            ws.Column(2).Width = 40;
        }

        private static void WriteDetail(ExcelPackage pkg, IList<VendorFeedbackRow> rows)
        {
            var ws = pkg.Workbook.Worksheets.Add("Feedback");
            string[] headers =
            {
                "CAD File", "Lateral", "NO", "FRM BDI", "CAD BDI", "UT",
                "MappingResult", "CheckResult",
                "Revit ID", "Revit File (BIM Group)", "FRM C.Tag",
                "Feedback Status", "Feedback Detail", "Feedback DWG"
            };
            ExcelFormattingHelper.WriteHeaderRow(ws, 1, headers);

            int rowIndex = 2;
            foreach (VendorFeedbackRow row in rows)
            {
                ws.Cells[rowIndex, 1].Value = row.CadFileName;
                ws.Cells[rowIndex, 2].Value = row.LateralNumber;
                ws.Cells[rowIndex, 3].Value = row.NozzleNumber;
                ws.Cells[rowIndex, 4].Value = row.FrmBdi;
                ws.Cells[rowIndex, 5].Value = row.CadBdi;
                ws.Cells[rowIndex, 6].Value = row.Utility;
                ws.Cells[rowIndex, 7].Value = row.MappingResult;
                ws.Cells[rowIndex, 8].Value = row.CheckResult;
                ws.Cells[rowIndex, 9].Value = row.RevitElementId;
                ws.Cells[rowIndex, 10].Value = row.BimGroupName;
                ws.Cells[rowIndex, 11].Value = row.ConnectionTag;
                ws.Cells[rowIndex, 12].Value = row.FeedbackStatus;
                ws.Cells[rowIndex, 13].Value = row.FeedbackDetail;
                ws.Cells[rowIndex, 14].Value = row.FeedbackDwgPath;
                rowIndex++;
            }

            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, headers.Length, Math.Max(1, rowIndex - 1), Color.Goldenrod);
        }

        private static void WriteErrorsOnly(ExcelPackage pkg, IList<VendorFeedbackRow> rows)
        {
            var errors = rows
                .Where(row => !string.IsNullOrEmpty(row.CheckResult) &&
                              row.CheckResult.IndexOf("Wrong", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();

            var ws = pkg.Workbook.Worksheets.Add("Errors");
            string[] headers =
            {
                "CAD File", "Lateral", "NO", "FRM BDI", "CAD BDI", "UT",
                "MappingResult", "CheckResult", "FRM C.Tag", "Feedback Status", "Detail"
            };
            ExcelFormattingHelper.WriteHeaderRow(ws, 1, headers);

            int rowIndex = 2;
            foreach (VendorFeedbackRow row in errors)
            {
                ws.Cells[rowIndex, 1].Value = row.CadFileName;
                ws.Cells[rowIndex, 2].Value = row.LateralNumber;
                ws.Cells[rowIndex, 3].Value = row.NozzleNumber;
                ws.Cells[rowIndex, 4].Value = row.FrmBdi;
                ws.Cells[rowIndex, 5].Value = row.CadBdi;
                ws.Cells[rowIndex, 6].Value = row.Utility;
                ws.Cells[rowIndex, 7].Value = row.MappingResult;
                ws.Cells[rowIndex, 8].Value = row.CheckResult;
                ws.Cells[rowIndex, 9].Value = row.ConnectionTag;
                ws.Cells[rowIndex, 10].Value = row.FeedbackStatus;
                ws.Cells[rowIndex, 11].Value = row.FeedbackDetail;
                rowIndex++;
            }

            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, headers.Length, Math.Max(1, rowIndex - 1), Color.LightCoral);
        }
    }
}
