using System;
using System.Collections.Generic;

namespace JExporter
{
    /// <summary>CheckAFCData HTML 리포트 루트.</summary>
    public sealed class CheckAfcHtmlReport
    {
        public string Project { get; set; }
        public DateTime GeneratedAt { get; set; }
        public IList<CheckAfcHtmlFileSection> Files { get; set; } = new List<CheckAfcHtmlFileSection>();
    }

    public sealed class CheckAfcHtmlFileSection
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public bool Skipped { get; set; }
        public string SkipMessage { get; set; }
        public IList<CheckAfcCompareRowDto> Rows { get; set; } = new List<CheckAfcCompareRowDto>();
    }

    public sealed class CheckAfcCompareRowDto
    {
        public string CadFile { get; set; }
        public string Lateral { get; set; }
        public string Nozzle { get; set; }
        public string CadBdi { get; set; }
        public string FrmBdi { get; set; }
        public string Utility { get; set; }
        public string MappingResult { get; set; }
        public string CheckResult { get; set; }
        /// <summary>match | mismatch | error | added</summary>
        public string Kind { get; set; }
        public string KindLabelKo { get; set; }
        public string KindLabelZh { get; set; }
        public double PosX { get; set; }
        public double PosY { get; set; }
        public bool IsTarget { get; set; }
        public string CadNote { get; set; }
    }
}