using System.Collections.Generic;

namespace JExporter
{
    public class FileResult
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string Utility { get; set; }
        public string QueryUT { get; set; }
        public string Project { get; set; }
        public List<AFCBlockNozzleInfo> CADBlockList { get; set; }
        public List<MLinkAutoDesignDTO> MLinkNozzleList { get; set; }
        /// <summary>NO=PIPE_START ���� ��� ��Ŀ (StandaloneNozzles ����).</summary>
        public List<MLinkAutoDesignDTO> MLinkPipeStartList { get; set; }
        public int MLinkTotalNozzleBlockCount { get; set; }
        public int MLinkStandardBlockCount { get; set; }
        public List<FRMDBNozzleInfo> FRMNozzleList { get; set; }
        public List<AFCnFRMMapInfo> MapInfoList { get; set; }
        public List<FRM_OBJECT_LAYOUT_POC_DATA> FRMPOCList { get; set; }
    }
}
