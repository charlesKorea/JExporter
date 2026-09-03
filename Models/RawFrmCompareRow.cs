using System;

namespace JExporter
{
    /// <summary>CAD↔FRM raw 대조 1행 — Excel 감사/디버깅용.</summary>
    public class RawFrmCompareRow
    {
        public string Project { get; set; }
        public string SourceFileName { get; set; }
        public string SourceFilePath { get; set; }

        public string CadLnRaw { get; set; }
        public string CadLn { get; set; }
        public string CadNoRaw { get; set; }
        public string CadNo { get; set; }
        public string MatchKey { get; set; }

        public string CadBdi { get; set; }
        public string CadCodeRaw { get; set; }
        public string CadUt { get; set; }
        public double CadSize { get; set; }
        public double CadPosX { get; set; }
        public double CadPosY { get; set; }

        public bool FrmMatched { get; set; }
        public bool FrmLnExists { get; set; }
        public string FrmLn { get; set; }
        public string FrmNo { get; set; }
        public string FrmBdi { get; set; }
        public string FrmUt { get; set; }
        public string FrmSize { get; set; }
        public double? FrmPosX { get; set; }
        public double? FrmPosY { get; set; }
        public string FrmRevitElementId { get; set; }
        public string FrmBimGroupName { get; set; }
        public string FrmConnectionTag { get; set; }
        public string FrmLink { get; set; }
        public string FrmAsOf { get; set; }

        public bool BdiMatch { get; set; }
        public bool UtMatch { get; set; }
        public bool SizeMatch { get; set; }
        public string CompareResult { get; set; }
        public string MappingResult { get; set; }
        public string ChangeDetail { get; set; }
        public string WarningCode { get; set; }
    }
}
