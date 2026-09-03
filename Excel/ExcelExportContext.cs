using System;
using System.Collections.Generic;

namespace JExporter
{
    public class ExcelExportContext
    {
        public string Project { get; set; }
        public string Floor { get; set; }
        public string TodaySuffix { get; set; } = DateTime.Now.ToString("yyyyMMdd_HHmm");
        public List<TargetEQPInfo> Targets { get; set; }
        public List<FRM_OBJECT_LAYOUT_POC_DATA> EqpPocs { get; set; }
        public List<FRM_OBJCET_CODE_DATA> EqpCodes { get; set; }
        public List<JBAMM_NOZ_RAW_DATA> JbammNozzles { get; set; }
        public List<MODELING_RESULT_DATA> ModelingResults { get; set; }
    }
}
