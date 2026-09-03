using System;
using System.Collections.Generic;
using System.Drawing;

using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace JExporter
{
    public static class ExcelFormattingHelper
    {
        public static void MergeAdjacentCells(ExcelWorksheet worksheet, int columnIndex)
        {
            int startRow = 2;
            int endRow = worksheet.Dimension.End.Row;

            string previousValue = worksheet.Cells[startRow, columnIndex].Text;
            int mergeStartRow = startRow;

            for (int row = startRow + 1; row <= endRow + 1; row++)
            {
                string currentValue = row <= endRow ? worksheet.Cells[row, columnIndex].Text : null;

                if (currentValue != previousValue)
                {
                    if (row - 1 > mergeStartRow)
                    {
                        worksheet.Cells[mergeStartRow, columnIndex, row - 1, columnIndex].Merge = true;
                    }

                    mergeStartRow = row;
                    previousValue = currentValue;
                }
            }
        }

        public static void MergeAndFormatBasedOnColumn2(ExcelWorksheet worksheet)
        {
            int startRow = 2;
            int endRow = worksheet.Dimension.End.Row;
            int colCount = worksheet.Dimension.End.Column;

            string prevCol2Value = worksheet.Cells[startRow, 2].Text;
            int mergeStartRow = startRow;
            bool useLightGray = true;

            for (int row = startRow + 1; row <= endRow + 1; row++)
            {
                string currentCol2Value = row <= endRow ? worksheet.Cells[row, 2].Text : null;

                if (currentCol2Value != prevCol2Value || row > endRow)
                {
                    if (mergeStartRow < row - 1)
                    {
                        worksheet.Cells[mergeStartRow, 1, row - 1, 1].Merge = true;
                        worksheet.Cells[mergeStartRow, 1, row - 1, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    }

                    for (int r = mergeStartRow; r <= row - 1; r++)
                    {
                        for (int c = 1; c <= colCount; c++)
                        {
                            var cell = worksheet.Cells[r, c];
                            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cell.Style.Fill.BackgroundColor.SetColor(useLightGray ?
                                Color.LightGray : Color.White);
                            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                        }
                    }

                    useLightGray = !useLightGray;
                    prevCol2Value = currentCol2Value;
                    mergeStartRow = row;
                }
            }

            for (int row = startRow; row <= endRow; row++)
            {
                worksheet.Cells[row, 2].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                worksheet.Cells[row, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
            }
        }

        public static void MergeAllColumnsBasedOnColumn2(ExcelWorksheet worksheet)
        {
            int startRow = 2;
            int endRow = worksheet.Dimension.End.Row;
            int lastCol = worksheet.Dimension.End.Column;

            string prevCol2Value = worksheet.Cells[startRow, 2].Text;
            int mergeStartRow = startRow;
            bool useLightGray = true;

            for (int row = startRow + 1; row <= endRow + 1; row++)
            {
                string currentCol2Value = row <= endRow ? worksheet.Cells[row, 2].Text : null;

                if (currentCol2Value != prevCol2Value || row > endRow)
                {
                    for (int col = 1; col <= lastCol; col++)
                    {
                        if (mergeStartRow < row - 1)
                        {
                            worksheet.Cells[mergeStartRow, col, row - 1, col].Merge = true;
                            worksheet.Cells[mergeStartRow, col, row - 1, col].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            worksheet.Cells[mergeStartRow, col, row - 1, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                        }
                    }

                    for (int r = mergeStartRow; r <= row - 1; r++)
                    {
                        for (int c = 1; c <= lastCol; c++)
                        {
                            worksheet.Cells[r, c].Style.Fill.PatternType = ExcelFillStyle.Solid;
                            worksheet.Cells[r, c].Style.Fill.BackgroundColor.SetColor(
                                useLightGray ? Color.LightGray : Color.White
                            );
                        }
                    }

                    useLightGray = !useLightGray;
                    prevCol2Value = currentCol2Value;
                    mergeStartRow = row;
                }
            }
        }

        public static void MergeExcelCells1(ExcelWorksheet worksheet)
        {
            int rowCount = worksheet.Dimension.End.Row;
            int colCount = worksheet.Dimension.End.Column;

            for (int col = 3; col <= colCount; col++)
            {
                int startRow = 2;
                while (startRow <= rowCount)
                {
                    int endRow = startRow;
                    string baseValue = worksheet.Cells[startRow, col].Text;
                    string baseKey = worksheet.Cells[startRow, 2].Text;

                    for (int i = startRow + 1; i <= rowCount; i++)
                    {
                        string currentValue = worksheet.Cells[i, col].Text;
                        string currentKey = worksheet.Cells[i, 2].Text;

                        if (currentKey != baseKey || currentValue != baseValue)
                            break;

                        endRow = i;
                    }

                    if (endRow > startRow)
                    {
                        worksheet.Cells[startRow, col, endRow, col].Merge = true;
                        var cell = worksheet.Cells[startRow, col];
                        cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                        cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    }

                    startRow = endRow + 1;
                }
            }
        }

        public static void MergeExcelCellsWithGrouping(ExcelWorksheet worksheet)
        {
            int rowCount = worksheet.Dimension.End.Row;
            int colCount = worksheet.Dimension.End.Column;

            int currentRow = 2;
            bool useGray = false;

            while (currentRow <= rowCount)
            {
                int groupStartRow = currentRow;
                string currentKey = worksheet.Cells[currentRow, 2].Text;

                while (currentRow + 1 <= rowCount && worksheet.Cells[currentRow + 1, 2].Text == currentKey)
                {
                    currentRow++;
                }

                int groupEndRow = currentRow;

                var groupColor = useGray ? ColorTranslator.FromHtml("#F2F2F2") : Color.White;
                useGray = !useGray;

                for (int r = groupStartRow; r <= groupEndRow; r++)
                {
                    for (int c = 1; c <= worksheet.Dimension.End.Column; c++)
                    {
                        worksheet.Cells[r, c].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        worksheet.Cells[r, c].Style.Fill.BackgroundColor.SetColor(groupColor);
                    }
                }

                for (int col = 2; col <= colCount; col++)
                {
                    if ((col >= 15) && (col <= 31)) continue;
                    if (col == 22) continue;

                    int mergeStart = groupStartRow;

                    while (mergeStart <= groupEndRow)
                    {
                        int mergeEnd = mergeStart;
                        string baseValue = worksheet.Cells[mergeStart, col].Text;

                        for (int i = mergeStart + 1; i <= groupEndRow; i++)
                        {
                            if (worksheet.Cells[i, col].Text != baseValue)
                                break;

                            mergeEnd = i;
                        }

                        if (mergeEnd > mergeStart)
                        {
                            worksheet.Cells[mergeStart, col, mergeEnd, col].Merge = true;
                            var cell = worksheet.Cells[mergeStart, col];
                            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        }

                        mergeStart = mergeEnd + 1;
                    }
                }

                currentRow = groupEndRow + 1;
            }
        }

        public static void SetBoarderLineTable(ExcelWorksheet ws, string range)
        {
            ws.Cells[range].Style.Border.Top.Style = ExcelBorderStyle.Thin;
            ws.Cells[range].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            ws.Cells[range].Style.Border.Left.Style = ExcelBorderStyle.Thin;
            ws.Cells[range].Style.Border.Right.Style = ExcelBorderStyle.Thin;
        }

        public static void SetBoldAndSetBackColor(ExcelWorksheet ws, string range, Color color)
        {
            ws.Cells[range].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[range].Style.Fill.BackgroundColor.SetColor(color);
            ws.Cells[range].Style.Font.Bold = true;
        }

        public static void HighlightNGValues(ExcelWorksheet worksheet, int[] targetColumns)
        {
            foreach (int col in targetColumns)
            {
                int rowCount = worksheet.Dimension?.Rows ?? 0;

                for (int row = 2; row <= rowCount; row++)
                {
                    var cell = worksheet.Cells[row, col];
                    var cellValue = cell.GetValue<string>()?.Trim();

                    if (!string.Equals(cellValue, "-", StringComparison.OrdinalIgnoreCase))
                    {
                        cell.Style.Font.Color.SetColor(Color.Red);
                    }
                }
            }
        }

        public static void HideColumns(ExcelWorksheet worksheet, int[] columnsToHide)
        {
            foreach (int col in columnsToHide)
            {
                worksheet.Column(col).Hidden = true;
            }
        }

        /// <summary>
        /// JSearchMK 검수 Excel 스타일 정렬 — 헤더(Coral+Bold), 첫 행 고정, AutoFit, 테두리.
        /// </summary>
        public static void ApplyInspectionTableStyle(
            ExcelWorksheet ws,
            int headerRow,
            int lastCol,
            int lastDataRow,
            Color? headerColor = null)
        {
            if (ws == null || lastCol < 1)
                return;

            Color hdr = headerColor ?? Color.Coral;
            int endRow = Math.Max(headerRow, lastDataRow);

            using (var header = ws.Cells[headerRow, 1, headerRow, lastCol])
            {
                header.Style.Font.Bold = true;
                header.Style.Font.Size = 11;
                header.Style.Font.Name = "Microsoft YaHei";
                header.Style.Fill.PatternType = ExcelFillStyle.Solid;
                header.Style.Fill.BackgroundColor.SetColor(hdr);
                header.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                header.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            }

            if (endRow >= headerRow)
            {
                using (var table = ws.Cells[headerRow, 1, endRow, lastCol])
                {
                    table.Style.Font.Name = "Microsoft YaHei";
                    table.Style.Font.Size = 10;
                    table.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    table.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    table.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    table.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                    table.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                }

                try { ws.Cells[headerRow, 1, endRow, lastCol].AutoFitColumns(8, 48); }
                catch { /* ignore autofit races */ }
            }

            ws.View.FreezePanes(headerRow + 1, 1);
            ws.Row(headerRow).Height = 22;
        }

        public static void WriteHeaderRow(ExcelWorksheet ws, int row, IList<string> headers)
        {
            if (ws == null || headers == null) return;
            for (int i = 0; i < headers.Count; i++)
                ws.Cells[row, i + 1].Value = headers[i];
        }
    }
}
