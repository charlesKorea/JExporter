using System;
using System.Collections.Generic;
using System.Linq;

namespace JExporter
{
    /// <summary>다중 CAD Export 통계 (HTML 리포트용).</summary>
    public class MLinkExportBatchStats
    {
        public string Project { get; set; }
        public string IntentMode { get; set; }
        public string JsonPath { get; set; }
        public string ExportDirectory { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
        public MLinkOriginAlignment OriginAlignment { get; set; }

        public List<MLinkCadFileStat> Files { get; set; } = new List<MLinkCadFileStat>();

        public int TotalFiles => Files.Count;
        public int TargetFiles => Files.Count(f => f.IsTarget);
        public int SkippedFiles => Files.Count(f => !f.IsTarget && !f.HasError);
        public int ErrorFiles => Files.Count(f => f.HasError);

        public int ExportedStandalone { get; set; }
        public int ExportedWarnings { get; set; }
        public int ExportedNewPipes { get; set; }

        public Dictionary<string, int> ChangeKindCounts { get; set; } =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, int> MappingResultCounts { get; set; } =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>파일별 Export 기여 (SourceFileName 기준).</summary>
        public Dictionary<string, int> ExportedByFile { get; set; } =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>대상 Revit 파일(BIM Group Name)별 Export 노즐 건수.</summary>
        public Dictionary<string, int> ExportedByRevitFile { get; set; } =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    }

    public class MLinkCadFileStat
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public bool IsTarget { get; set; }
        public bool HasError { get; set; }
        public string Message { get; set; }
        public int ExtractedNozzles { get; set; }
        public int ExtractedNewPipes { get; set; }
        public int StandardBlocks { get; set; }
        public int TotalNozzleBlocks { get; set; }

        public DateTime? CreatedUtc { get; set; }
        public DateTime? ModifiedUtc { get; set; }
        public DateTime? AccessedUtc { get; set; }

        /// <summary>Created/Modified/Accessed 중 가장 빠른 로컬 시각.</summary>
        public DateTime? EarliestLocal
        {
            get
            {
                DateTime? best = null;
                void Consider(DateTime? utc)
                {
                    if (!utc.HasValue) return;
                    DateTime local = utc.Value.ToLocalTime();
                    if (!best.HasValue || local < best.Value)
                        best = local;
                }
                Consider(CreatedUtc);
                Consider(ModifiedUtc);
                Consider(AccessedUtc);
                return best;
            }
        }

        public int InvalidBlocks => Math.Max(0, TotalNozzleBlocks - StandardBlocks);
    }
}
