using System.Collections.Generic;

namespace JExporter
{
    /// <summary>
    /// M-Link DWG 스캔 결과.
    /// </summary>
    public class MLinkScanResult
    {
        /// <summary>표준 Nozzle Info 블록이 1개 이상 추출되었는지 여부.</summary>
        public bool IsTarget { get; set; }

        /// <summary>비대상 판정 사유 (IsTarget=false 일 때).</summary>
        public string SkipReason { get; set; }

        /// <summary>스캔한 DWG 전체 경로.</summary>
        public string SourceFilePath { get; set; }

        /// <summary>스캔한 DWG 파일명(확장자 제외).</summary>
        public string SourceFileName { get; set; }

        /// <summary>추출된 Standalone 노즐 DTO (PIPE_START 제외).</summary>
        public List<MLinkAutoDesignDTO> Nozzles { get; set; } = new List<MLinkAutoDesignDTO>();

        /// <summary>증설 배관 DTO.</summary>
        public List<MLinkPipeDTO> NewPipes { get; set; } = new List<MLinkPipeDTO>();

        /// <summary>Export 최상위 Payload.</summary>
        public MLinkDesignPayload DesignPayload { get; set; }

        /// <summary>Model Space 에서 발견한 Nozzle Info 블록 총 개수(비표준 포함).</summary>
        public int TotalNozzleBlockCount { get; set; }

        /// <summary>표준 규격을 충족하여 DTO로 변환된 블록 개수.</summary>
        public int StandardBlockCount { get; set; }
    }
}
