using System;

namespace JExporter
{
    /// <summary>
    /// CAD↔FRM BDI 대조 공통 규칙 (CadFrmMapper / M-Link Diff 공유).
    /// </summary>
    public static class BdiCompareRules
    {
        /// <summary>
        /// BDI length error — CAD BDI 길이가 6 이상일 때만 판정.
        /// '-', SPARE, 짧은 코드는 의미 없는 오탐이므로 제외.
        /// </summary>
        public static bool IsCadBdiLengthError(string cadBdi)
        {
            string b = NormalizeBdi(cadBdi);
            if (IsEmptyOrDashOrSpare(b))
                return false;
            if (b.Length < 6)
                return false;

            // 6자 이상인 실코드만 과도 길이·제어문자 등 이상치 검사
            if (b.Length > 64)
                return true;
            foreach (char c in b)
            {
                if (char.IsControl(c))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// FRM BDI에 fsb / airgun / particle / v/v 포함 시 대조 제외.
        /// 단, CAD BDI가 비었거나 '-' / SPARE 인 경우에만.
        /// </summary>
        public static bool IsFrmSpecialBdiExempt(string frmBdi, string cadBdi)
        {
            if (!IsEmptyOrDashOrSpare(cadBdi))
                return false;
            if (string.IsNullOrWhiteSpace(frmBdi))
                return false;

            string f = frmBdi.Trim();
            return ContainsIgnoreCase(f, "fsb")
                   || ContainsIgnoreCase(f, "airgun")
                   || ContainsIgnoreCase(f, "particle")
                   || ContainsIgnoreCase(f, "v/v");
        }

        /// <summary>위치/밸브 표기 + (CAD empty 시) 특수 FRM BDI 면제.</summary>
        public static bool IsFrmBdiCompareExempt(string frmBdi, string cadBdi)
        {
            if (IsFrmSpecialBdiExempt(frmBdi, cadBdi))
                return true;

            if (string.IsNullOrWhiteSpace(frmBdi))
                return false;

            string f = frmBdi.Trim();
            return ContainsIgnoreCase(f, "말단")
                   || ContainsIgnoreCase(f, "중간")
                   || ContainsIgnoreCase(f, "초입")
                   || ContainsIgnoreCase(f, "valve");
        }

        public static bool IsEmptyOrDashOrSpare(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return true;
            string t = s.Trim();
            if (t == "-" || t == "—" || t == "－")
                return true;
            return t.Equals("SPARE", StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizeBdi(string s) =>
            string.IsNullOrWhiteSpace(s) ? string.Empty : s.Trim();

        private static bool ContainsIgnoreCase(string hay, string needle) =>
            !string.IsNullOrEmpty(hay) &&
            hay.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
