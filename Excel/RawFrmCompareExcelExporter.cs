using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

using OfficeOpenXml;


namespace JExporter
{
    /// <summary>
    /// CAD↔FRM raw 대조 결과 Excel — 도면 폴더에 raw_frm_compare_result_{날짜}.xlsx 저장.
    /// </summary>
    public class RawFrmCompareExcelExporter
    {
        public string Export(
            string dwgDirectory,
            string dwgFileName,
            string project,
            IList<RawFrmCompareRow> rows,
            MLinkOriginAlignment origin,
            bool includeDwgNameInFileName = false)
        {
            if (rows == null || rows.Count == 0)
                return null;

            string dir = string.IsNullOrWhiteSpace(dwgDirectory)
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : dwgDirectory;
            Directory.CreateDirectory(dir);

            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string baseName = Path.GetFileNameWithoutExtension(dwgFileName ?? string.Empty);
            string fileName = includeDwgNameInFileName && !string.IsNullOrWhiteSpace(baseName)
                ? $"raw_frm_compare_result_{baseName}_{stamp}.xlsx"
                : $"raw_frm_compare_result_{stamp}.xlsx";
            string path = Path.Combine(dir, fileName);

            try
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                using (var pkg = new ExcelPackage())
                {
                    WriteSummary(pkg, project, dwgFileName, rows, origin);
                    WriteDetail(pkg, rows);
                    WriteOrigin(pkg, origin);
                    WriteFrmUnmatched(pkg, rows);
                    pkg.SaveAs(new FileInfo(path));
                }

                Logger.Info("[RawFrmCompare] Excel 저장 — {Path}, Rows={Count}", path, rows.Count);
                return path;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "[RawFrmCompare] Excel 저장 실패 — {Dir}", dir);
                return null;
            }
        }

        private static void WriteSummary(
            ExcelPackage pkg,
            string project,
            string dwgFileName,
            IList<RawFrmCompareRow> rows,
            MLinkOriginAlignment origin)
        {
            var ws = pkg.Workbook.Worksheets.Add("Summary");
            ws.Cells[1, 1].Value = "CAD ↔ FRM Raw Compare";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 14;

            ws.Cells[3, 1].Value = "Project";
            ws.Cells[3, 2].Value = project ?? "-";
            ws.Cells[4, 1].Value = "DWG";
            ws.Cells[4, 2].Value = dwgFileName ?? "-";
            ws.Cells[5, 1].Value = "Generated";
            ws.Cells[5, 2].Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            ws.Cells[6, 1].Value = "Total CAD rows";
            ws.Cells[6, 2].Value = rows.Count;
            ws.Cells[7, 1].Value = "FRM matched (LN+NO)";
            ws.Cells[7, 2].Value = rows.Count(r => r.FrmMatched);
            ws.Cells[8, 1].Value = "BDI match";
            ws.Cells[8, 2].Value = rows.Count(r => r.FrmMatched && r.BdiMatch);
            ws.Cells[9, 1].Value = "BDI mismatch";
            ws.Cells[9, 2].Value = rows.Count(r => r.FrmMatched && !r.BdiMatch);
            ws.Cells[10, 1].Value = "Origin method";
            ws.Cells[10, 2].Value = origin?.Method ?? "-";
            ws.Cells[11, 1].Value = "Origin offset (X,Y)";
            ws.Cells[11, 2].Value = origin == null
                ? "-"
                : $"({origin.OffsetX:F2}, {origin.OffsetY:F2})";

            ws.Cells[13, 1].Value = "By CompareResult";
            ws.Cells[13, 1].Style.Font.Bold = true;
            int rowIndex = 14;
            foreach (var g in rows.GroupBy(x => x.CompareResult ?? "(empty)").OrderByDescending(x => x.Count()))
            {
                ws.Cells[rowIndex, 1].Value = g.Key;
                ws.Cells[rowIndex, 2].Value = g.Count();
                rowIndex++;
            }

            ws.Cells.AutoFitColumns();
        }

        private static void WriteDetail(ExcelPackage pkg, IList<RawFrmCompareRow> rows)
        {
            var ws = pkg.Workbook.Worksheets.Add("CAD_FRM");
            string[] headers =
            {
                "Project", "SourceFile", "SourcePath",
                "MatchKey", "CompareResult", "MappingResult", "ChangeDetail", "WarningCode",
                "CadLnRaw", "CadLn", "CadNoRaw", "CadNo",
                "CadCodeRaw", "CadBdi", "CadUt", "CadSize", "CadPosX", "CadPosY",
                "FrmMatched", "FrmLnExists", "FrmLn", "FrmNo",
                "FrmBdi", "FrmUt", "FrmSize", "FrmPosX", "FrmPosY",
                "FrmRevitElementId", "FrmBimGroupName", "FrmConnectionTag", "FrmLink", "FrmAsOf",
                "BdiMatch", "UtMatch", "SizeMatch"
            };

            ExcelFormattingHelper.WriteHeaderRow(ws, 1, headers);
            int rowIndex = 2;
            foreach (RawFrmCompareRow r in rows.OrderBy(x => x.CadLn, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(x => x.CadNo, StringComparer.OrdinalIgnoreCase))
            {
                int c = 1;
                ws.Cells[rowIndex, c++].Value = r.Project;
                ws.Cells[rowIndex, c++].Value = r.SourceFileName;
                ws.Cells[rowIndex, c++].Value = r.SourceFilePath;
                ws.Cells[rowIndex, c++].Value = r.MatchKey;
                ws.Cells[rowIndex, c++].Value = r.CompareResult;
                ws.Cells[rowIndex, c++].Value = r.MappingResult;
                ws.Cells[rowIndex, c++].Value = r.ChangeDetail;
                ws.Cells[rowIndex, c++].Value = r.WarningCode;
                ws.Cells[rowIndex, c++].Value = r.CadLnRaw;
                ws.Cells[rowIndex, c++].Value = r.CadLn;
                ws.Cells[rowIndex, c++].Value = r.CadNoRaw;
                ws.Cells[rowIndex, c++].Value = r.CadNo;
                ws.Cells[rowIndex, c++].Value = r.CadCodeRaw;
                ws.Cells[rowIndex, c++].Value = r.CadBdi;
                ws.Cells[rowIndex, c++].Value = r.CadUt;
                ws.Cells[rowIndex, c++].Value = r.CadSize;
                ws.Cells[rowIndex, c++].Value = r.CadPosX;
                ws.Cells[rowIndex, c++].Value = r.CadPosY;
                ws.Cells[rowIndex, c++].Value = r.FrmMatched ? "Y" : "N";
                ws.Cells[rowIndex, c++].Value = r.FrmLnExists ? "Y" : "N";
                ws.Cells[rowIndex, c++].Value = r.FrmLn;
                ws.Cells[rowIndex, c++].Value = r.FrmNo;
                ws.Cells[rowIndex, c++].Value = r.FrmBdi;
                ws.Cells[rowIndex, c++].Value = r.FrmUt;
                ws.Cells[rowIndex, c++].Value = r.FrmSize;
                ws.Cells[rowIndex, c++].Value = r.FrmPosX;
                ws.Cells[rowIndex, c++].Value = r.FrmPosY;
                ws.Cells[rowIndex, c++].Value = r.FrmRevitElementId;
                ws.Cells[rowIndex, c++].Value = r.FrmBimGroupName;
                ws.Cells[rowIndex, c++].Value = r.FrmConnectionTag;
                ws.Cells[rowIndex, c++].Value = r.FrmLink;
                ws.Cells[rowIndex, c++].Value = r.FrmAsOf;
                ws.Cells[rowIndex, c++].Value = r.BdiMatch ? "O" : "X";
                ws.Cells[rowIndex, c++].Value = r.UtMatch ? "O" : "X";
                ws.Cells[rowIndex, c++].Value = r.SizeMatch ? "O" : "X";
                rowIndex++;
            }

            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, headers.Length, Math.Max(1, rowIndex - 1), Color.LightSteelBlue);
        }

        private static void WriteOrigin(ExcelPackage pkg, MLinkOriginAlignment origin)
        {
            var ws = pkg.Workbook.Worksheets.Add("Origin");
            string[] headers = { "Field", "Value" };
            ExcelFormattingHelper.WriteHeaderRow(ws, 1, headers);

            if (origin == null)
            {
                ws.Cells[2, 1].Value = "Note";
                ws.Cells[2, 2].Value = "Origin alignment not computed";
                ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, 2, 2);
                return;
            }

            ws.Cells[2, 1].Value = "Method";
            ws.Cells[2, 2].Value = origin.Method;
            ws.Cells[3, 1].Value = "OffsetX";
            ws.Cells[3, 2].Value = origin.OffsetX;
            ws.Cells[4, 1].Value = "OffsetY";
            ws.Cells[4, 2].Value = origin.OffsetY;
            ws.Cells[5, 1].Value = "SampleCount";
            ws.Cells[5, 2].Value = origin.SampleCount;
            ws.Cells[6, 1].Value = "AnchorKey";
            ws.Cells[6, 2].Value = origin.AnchorKey;
            ws.Cells[7, 1].Value = "Note";
            ws.Cells[7, 2].Value = origin.Note;

            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, 2, 7);
        }

        private static void WriteFrmUnmatched(ExcelPackage pkg, IList<RawFrmCompareRow> rows)
        {
            var ws = pkg.Workbook.Worksheets.Add("Mismatch_Hints");
            string[] headers =
            {
                "Hint", "MatchKey", "CadLn", "CadNo", "CadBdi", "FrmBdi", "CompareResult", "ChangeDetail"
            };
            ExcelFormattingHelper.WriteHeaderRow(ws, 1, headers);

            int rowIndex = 2;
            foreach (RawFrmCompareRow r in rows
                         .Where(x => !x.FrmMatched || !x.BdiMatch)
                         .OrderBy(x => x.CompareResult, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(x => x.MatchKey, StringComparer.OrdinalIgnoreCase))
            {
                string hint;
                if (!r.FrmLnExists)
                    hint = "FRM에 Lateral 없음";
                else if (!r.FrmMatched)
                    hint = "LN+NO 키 miss — NO/LN 표기 확인";
                else if (!r.BdiMatch)
                    hint = "LN+NO hit, BDI 불일치";
                else
                    hint = "-";

                ws.Cells[rowIndex, 1].Value = hint;
                ws.Cells[rowIndex, 2].Value = r.MatchKey;
                ws.Cells[rowIndex, 3].Value = r.CadLn;
                ws.Cells[rowIndex, 4].Value = r.CadNo;
                ws.Cells[rowIndex, 5].Value = r.CadBdi;
                ws.Cells[rowIndex, 6].Value = r.FrmBdi;
                ws.Cells[rowIndex, 7].Value = r.CompareResult;
                ws.Cells[rowIndex, 8].Value = r.ChangeDetail;
                rowIndex++;
            }

            ExcelFormattingHelper.ApplyInspectionTableStyle(ws, 1, headers.Length, Math.Max(1, rowIndex - 1), Color.MistyRose);
        }
    }
}
