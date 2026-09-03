using System;

namespace JExporter
{
    public static class ProjectLineResolver
    {
        /// <summary>
        /// 명령줄 라인 코드(X1 / PH1 / PH2, 대소문자 무시)를 내부 프로젝트 코드로 변환한다.
        /// PH1 → X2, PH2 → X2-2, X1 → X1
        /// </summary>
        public static bool TryParse(string lineCode, out string project, out string errorMessage)
        {
            project = null;
            errorMessage = null;

            if (string.IsNullOrWhiteSpace(lineCode))
            {
                errorMessage = "프로젝트 라인 코드가 없습니다. 사용법: ExtractNozzleToExcel X1|PH1|PH2";
                return false;
            }

            switch (lineCode.Trim().ToUpperInvariant())
            {
                case "X1":
                    project = "X1";
                    return true;
                case "PH1":
                    project = "X2";
                    return true;
                case "PH2":
                    project = "X2-2";
                    return true;
                default:
                    errorMessage = $"유효하지 않은 라인 코드 '{lineCode}'. X1 / PH1 / PH2 중 하나를 입력하세요.";
                    return false;
            }
        }
    }
}
