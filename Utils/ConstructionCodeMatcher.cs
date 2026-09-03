using System;

namespace JExporter
{
    /// <summary>건설코드(AFC FRM_BDI ↔ target.xlsx ConstructionCode) 유연 매칭.</summary>
    public static class ConstructionCodeMatcher
    {
        public static string Normalize(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return string.Empty;

            return MLinkParsingHelper.StripAfterParenthesis(code.Trim());
        }

        public static bool Matches(string cadCode, string targetConstructionCode)
        {
            if (string.IsNullOrWhiteSpace(cadCode) || string.IsNullOrWhiteSpace(targetConstructionCode))
                return false;

            string cleanCad = Normalize(cadCode);
            string cleanTarget = Normalize(targetConstructionCode);

            if (string.Equals(cleanCad, cleanTarget, StringComparison.OrdinalIgnoreCase))
                return true;

            if (cleanCad.IndexOf(cleanTarget, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if (cleanTarget.IndexOf(cleanCad, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if (StringHelper.IsStringContains(cadCode, targetConstructionCode)
                || StringHelper.IsStringContains(targetConstructionCode, cadCode))
                return true;

            return false;
        }

        public static bool MatchesBlock(AFCBlockNozzleInfo block, string targetConstructionCode)
        {
            if (block == null || string.IsNullOrWhiteSpace(targetConstructionCode))
                return false;

            return Matches(block.FRM_BDI, targetConstructionCode)
                || Matches(block.AFC_BDI, targetConstructionCode);
        }
    }
}
