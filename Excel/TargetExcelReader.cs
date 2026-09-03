using System.Collections.Generic;
using System.IO;
using System.Reflection;

using OfficeOpenXml;


namespace JExporter
{
    public class TargetExcelReader
    {
        public List<TargetEQPInfo> Read()
        {
            var refDataList = new List<TargetEQPInfo>();

            // 1. 프로그램 실행 폴더 경로에서 target.xlsx 파일 찾기
            string dllDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            Logger.Info($"[Target] 실행 어셈블리 디렉터리: '{dllDirectory}'");

            if (string.IsNullOrEmpty(dllDirectory))
            {
                Logger.Warning("[Target] 실행 어셈블리 경로(Location)가 비어 있어 target.xlsx 위치를 확인할 수 없습니다.");
                return refDataList;
            }

            string filePath = Path.Combine(dllDirectory, "target.xlsx");
            Logger.Info($"[Target] target.xlsx 경로: {filePath}");

            // 2. Excel 파일 존재 확인
            if (!File.Exists(filePath))
            {
                Logger.Warning($"[Target] target.xlsx 파일을 찾을 수 없습니다: {filePath}");
                return refDataList;
            }

            // 3. EPPlus로 Excel 파일 읽기
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial; // 무료 버전 사용 시
            FileInfo excelFile = new FileInfo(filePath);

            using (var package = new ExcelPackage(excelFile))
            {
                int sheetCount = package.Workbook?.Worksheets?.Count ?? 0;
                Logger.Info($"[Target] 워크시트 수: {sheetCount}");

                if (sheetCount == 0)
                {
                    Logger.Warning("[Target] target.xlsx 안에 워크시트가 없습니다.");
                    return refDataList;
                }

                ExcelWorksheet worksheet = package.Workbook.Worksheets[0]; // 첫 번째 시트 선택
                if (worksheet == null)
                {
                    Logger.Warning("[Target] 첫 번째 워크시트를 가져오지 못했습니다(null).");
                    return refDataList;
                }

                // Dimension은 시트가 비어 있으면 null → NRE 원인이므로 명시적으로 방어
                if (worksheet.Dimension == null)
                {
                    Logger.Warning($"[Target] 워크시트 '{worksheet.Name}'에 데이터 영역(Dimension)이 없습니다. (빈 시트로 판단)");
                    return refDataList;
                }

                // 4. 헤더를 제외한 2번째 행부터 데이터 읽기
                int startRow = 2; // 헤더가 1행에 있다고 가정
                int endRow = worksheet.Dimension.End.Row;
                Logger.Info($"[Target] 시트 '{worksheet.Name}' 데이터 행 범위: {startRow}~{endRow}");

                for (int row = startRow; row <= endRow; row++)
                {
                    int index = 1;
                    refDataList.Add(new TargetEQPInfo
                    {
                        Type = worksheet.Cells[row, index++].Text?.Trim(),
                        ConstructionCode = worksheet.Cells[row, index++].Text?.Trim(),
                        Project = worksheet.Cells[row, index++].Text?.Trim(),
                        Bay = worksheet.Cells[row, index++].Text?.Trim(),
                        EQPID = worksheet.Cells[row, index++].Text?.Trim(),
                        WorkType = worksheet.Cells[row, index++].Text?.Trim(),
                        Investment = worksheet.Cells[row, index++].Text?.Trim(),
                        LayInDate = worksheet.Cells[row, index++].Text?.Trim(),
                        Sequence = worksheet.Cells[row, index++].Text?.Trim(),
                    });
                }
            }

            Logger.Info($"[Target] target.xlsx 로드 완료: {refDataList.Count} EA");
            return refDataList;
        }
    }
}