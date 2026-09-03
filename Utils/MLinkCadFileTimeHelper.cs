using System;
using System.Globalization;
using System.IO;

namespace JExporter
{
    /// <summary>CAD 파일 시각 / FRM OPTIME 표시·Gap 계산.</summary>
    public static class MLinkCadFileTimeHelper
    {
        public const string DisplayFormat = "yyyy/MM/dd HH:mm:ss";

        public static void FillFileTimes(MLinkCadFileStat stat)
        {
            if (stat == null || string.IsNullOrWhiteSpace(stat.FilePath) || !File.Exists(stat.FilePath))
                return;

            try
            {
                var fi = new FileInfo(stat.FilePath);
                stat.CreatedUtc = fi.CreationTimeUtc;
                stat.ModifiedUtc = fi.LastWriteTimeUtc;
                stat.AccessedUtc = fi.LastAccessTimeUtc;
            }
            catch
            {
                // ignore IO
            }
        }

        public static string FormatLocal(DateTime? local)
            => local.HasValue ? local.Value.ToString(DisplayFormat, CultureInfo.InvariantCulture) : string.Empty;

        public static string FormatUtcAsLocal(DateTime? utc)
            => utc.HasValue ? FormatLocal(utc.Value.ToLocalTime()) : string.Empty;

        /// <summary>FRM OPTIME / AsOf 문자열 → 로컬 DateTime.</summary>
        public static bool TryParseFrmOptime(string raw, out DateTime local)
        {
            local = default;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            string t = raw.Trim();
            string[] formats =
            {
                "yyyy/MM/dd HH:mm:ss",
                "yyyy-MM-dd HH:mm:ss",
                "yyyy/MM/dd HH:mm",
                "yyyy-MM-dd HH:mm",
                "yyyy/MM/dd",
                "yyyy-MM-dd",
                "yyyyMMddHHmmss",
                "yyyyMMdd",
                "MM/dd/yyyy HH:mm:ss",
                "MM/dd/yyyy"
            };

            if (DateTime.TryParseExact(t, formats, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces, out local))
                return true;

            if (DateTime.TryParse(t, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces, out local))
                return true;

            if (DateTime.TryParse(t, CultureInfo.CurrentCulture,
                    DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces, out local))
                return true;

            return false;
        }

        public static string FormatFrmOptime(string raw)
        {
            if (TryParseFrmOptime(raw, out DateTime dt))
                return dt.ToString(DisplayFormat, CultureInfo.InvariantCulture);
            return raw ?? string.Empty;
        }

        /// <summary>CAD earliest − FRM OPTIME (일, 정수). 파싱 실패 시 null.</summary>
        public static int? GapDays(DateTime? cadEarliestLocal, string frmOptimeRaw)
        {
            if (!cadEarliestLocal.HasValue || !TryParseFrmOptime(frmOptimeRaw, out DateTime frm))
                return null;
            return (int)Math.Round((cadEarliestLocal.Value.Date - frm.Date).TotalDays);
        }
    }
}
