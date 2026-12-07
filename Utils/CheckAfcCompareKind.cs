namespace JExporter
{
    /// <summary>FRM 대조 결과를 일치/불일치/오류 등으로 분류.</summary>
    public static class CheckAfcCompareKind
    {
        public const string Match = "match";
        public const string Mismatch = "mismatch";
        public const string Error = "error";
        public const string Added = "added";
        public const string Other = "other";

        public static string Classify(AFCnFRMMapInfo map)
        {
            if (map == null)
                return Other;

            switch (map.mappedResult)
            {
                case MAPPING_RESULT.BDI_UPDATE_ERROR:
                case MAPPING_RESULT.NOT_MATCHED:
                case MAPPING_RESULT.UT_MISMATCHED:
                case MAPPING_RESULT.BDI_LENGTH_ERROR:
                    return Error;
                case MAPPING_RESULT.BDI_UPDATED:
                    return Mismatch;
                case MAPPING_RESULT.NOZZLE_ADDED:
                case MAPPING_RESULT.PIPELINE_ADDED:
                    return Added;
                case MAPPING_RESULT.NO_UPDATED:
                    if (!string.IsNullOrEmpty(map.checkResult) &&
                        map.checkResult.IndexOf("Wrong", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return Error;
                    return Match;
                default:
                    if (!string.IsNullOrEmpty(map.checkResult) &&
                        map.checkResult.IndexOf("Wrong", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return Error;
                    if (!string.IsNullOrEmpty(map.checkResult) &&
                        map.checkResult.IndexOf("Correct", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return Match;
                    return Other;
            }
        }

        public static string LabelKo(string kind)
        {
            switch (kind)
            {
                case Match: return "일치";
                case Mismatch: return "불일치";
                case Error: return "오류";
                case Added: return "증설";
                default: return "기타";
            }
        }

        public static string LabelZh(string kind)
        {
            switch (kind)
            {
                case Match: return "一致";
                case Mismatch: return "不一致";
                case Error: return "错误";
                case Added: return "增设";
                default: return "其他";
            }
        }
    }
}