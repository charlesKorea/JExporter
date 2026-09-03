using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace JExporter
{
    /// <summary>
    /// M-Link DTO 추출 시 사용하는 강건한 파싱·방어 유틸리티.
    /// AutoCAD API가 반환할 수 있는 NaN/Infinity, 단위 혼재 문자열을 안전하게 정규화한다.
    /// </summary>
    public static class MLinkParsingHelper
    {
        private const double RadianToDegreeFactor = 180.0 / Math.PI;

        // "50A", "25 mm", "Ø50", "-12.5" 등에서 첫 번째 숫자(소수 포함) 추출
        private static readonly Regex NumericRegex =
            new Regex(@"[-+]?\d*\.?\d+", RegexOptions.Compiled);

        // "1/2\"", "3 / 4 inch" 등 분수 인치 패턴
        private static readonly Regex FractionRegex =
            new Regex(@"(?<num>\d+)\s*/\s*(?<den>\d+)", RegexOptions.Compiled);

        /// <summary>
        /// 좌표값을 안전하게 반환한다. NaN/Infinity인 경우 fallback(기본 0.0)을 사용한다.
        /// </summary>
        public static double SafeCoordinate(double value, double fallback = 0.0)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return fallback;

            return value;
        }

        /// <summary>
        /// 라디안 회전값을 각도(Degree, 0~360)로 변환한다.
        /// NaN/Infinity는 fallback(기본 0.0)으로 방어한다.
        /// </summary>
        public static double RadianToDegree(double radians, double fallback = 0.0)
        {
            if (double.IsNaN(radians) || double.IsInfinity(radians))
                return fallback;

            double degrees = radians * RadianToDegreeFactor;

            // 0~360 정규화
            degrees %= 360.0;
            if (degrees < 0)
                degrees += 360.0;

            return degrees;
        }

        /// <summary>
        /// 단위가 혼재된 사이즈 문자열에서 숫자를 추출하여 mm 단위 double로 변환한다.
        /// 처리 우선순위:
        ///  1) 분수 인치(예: "1/2\"") → 인치 계산 후 mm 변환
        ///  2) 인치 마커가 있는 정수/소수(예: "1\"", "2 inch") → mm 변환
        ///  3) 그 외(예: "50A", "25 mm", "50") → 숫자만 추출하여 mm로 간주
        /// 실패 시 false를 반환한다.
        /// </summary>
        public static bool TryParseSizeToMm(string raw, out double millimeters)
        {
            millimeters = 0.0;

            if (string.IsNullOrWhiteSpace(raw))
                return false;

            string text = raw.Trim();
            bool hasInchMarker = text.IndexOf('"') >= 0 ||
                                 text.IndexOf('\u2033') >= 0 || // ″ (double prime)
                                 StringHelper.IsStringContains(text, "inch");

            // 1) 분수 인치
            Match fraction = FractionRegex.Match(text);
            if (fraction.Success &&
                double.TryParse(fraction.Groups["num"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double num) &&
                double.TryParse(fraction.Groups["den"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double den) &&
                den != 0)
            {
                double inchValue = num / den;
                millimeters = hasInchMarker ? LengthConverter.InchToMm(inchValue, 2) : inchValue;
                return true;
            }

            // 2) & 3) 첫 번째 숫자 추출
            Match numeric = NumericRegex.Match(text);
            if (!numeric.Success ||
                !double.TryParse(numeric.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                return false;
            }

            millimeters = hasInchMarker ? LengthConverter.InchToMm(value, 2) : value;
            return true;
        }

        /// <summary>
        /// <see cref="TryParseSizeToMm"/>의 편의 래퍼. 실패 시 fallback(기본 0.0)을 반환한다.
        /// </summary>
        public static double ParseSizeToMm(string raw, double fallback = 0.0)
        {
            return TryParseSizeToMm(raw, out double mm) ? mm : fallback;
        }

        /// <summary>
        /// CODE(BDI) / Lateral Number 등 텍스트에서 '(' 및 그 뒤 내용을 제거한다.
        /// 예: "MFT25-02(V)" → "MFT25-02"
        /// </summary>
        public static string StripAfterParenthesis(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            string text = raw.Trim();
            int parenIndex = text.IndexOf('(');
            if (parenIndex >= 0)
                text = text.Substring(0, parenIndex);

            return text.Trim();
        }

        /// <summary>
        /// CODE(BDI) 원문에서 설비 식별 태그를 정규화한다.
        /// - "-" 는 SPARE 로 간주
        /// - '(' 및 이후 문자열 제거 (예: "(V)", "(V1)" 등)
        /// </summary>
        public static string NormalizeEquipmentTag(string rawCode)
        {
            if (string.IsNullOrWhiteSpace(rawCode))
                return string.Empty;

            string code = rawCode.Trim();

            if (code == "-")
                return "SPARE";

            return StripAfterParenthesis(code);
        }

        /// <summary>Lateral Number 등 코드 문자열 정제 — '(' 이후 제거 + Trim.</summary>
        public static string SanitizeLateralOrBdiCode(string raw)
        {
            return StripAfterParenthesis(raw);
        }
    }
}
