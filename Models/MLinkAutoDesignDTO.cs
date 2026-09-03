using System;
using System.Collections.Generic;

namespace JExporter
{
    /// <summary>2D 좌표점 (mm). Export Pos는 FRM 프레임(원점 정렬 후) 기준.</summary>
    public class MLinkPointDTO
    {
        public double X { get; set; }
        public double Y { get; set; }
    }

    /// <summary>
    /// CAD→Revit Action 구분.
    /// Insert = 물리 객체 신규 생성, BdiMetaUpdate = 기존 객체 속성만 갱신.
    /// </summary>
    public static class MLinkActionTypes
    {
        public const string Insert = "Insert";
        public const string BdiMetaUpdate = "BdiMetaUpdate";
        public const string PropertyUpdate = "PropertyUpdate";
    }

    /// <summary>
    /// M-Link 표준 설계 데이터 전송 객체(DTO).
    /// AutoCAD "Nozzle Info" 블록에서 추출한 설비/노즐 정보 + FRM 대조 컬럼.
    /// </summary>
    public class MLinkAutoDesignDTO
    {
        public string LateralNumber { get; set; }
        public string BDI { get; set; }
        public string Utility { get; set; }
        public double Size { get; set; }

        /// <summary>Export/Revit용 좌표 — FRM 원점 프레임으로 정렬된 CAD 좌표(mm).</summary>
        public double PosX { get; set; }
        public double PosY { get; set; }

        public string NozzleNumber { get; set; }
        public string SourceFileName { get; set; }

        /// <summary>
        /// Insert | BdiMetaUpdate | PropertyUpdate.
        /// Revit은 이 값으로 Clone/좌표계산 여부를 분기한다.
        /// </summary>
        public string ActionType { get; set; }

        /// <summary>예: BDI,SIZE,UT / NOZZLE_ADDED / PIPELINE_ADDED / WARNING (POS 제외)</summary>
        public string ChangeKind { get; set; }

        /// <summary>CadFrmMapper 계열 결과명 (BDI_UPDATED, LINKED_BDI_CHANGE …)</summary>
        public string MappingResult { get; set; }

        /// <summary>FRM OPTIME (As-Of)</summary>
        public string AsOf { get; set; }

        /// <summary>전(FRM) → 후(AFC) 상세. 예: BDI: ABC → XYZ | UT: CDA → GN2</summary>
        public string ChangeDetail { get; set; }

        /// <summary>경고 행(Preview 표시용). JSON Export / Revit Apply 대상에서 제외.</summary>
        public bool IsWarning { get; set; }

        public string WarningCode { get; set; }

        // —— Preview 대조용 FRM 스냅샷 ——
        public string FrmBdi { get; set; }
        public string FrmUtility { get; set; }
        public string FrmSize { get; set; }
        public double? FrmPosX { get; set; }
        public double? FrmPosY { get; set; }
        public string FrmLink { get; set; }

        /// <summary>FRM objectinstancelog.bimid — Revit Element Id.</summary>
        public string FrmRevitElementId { get; set; }

        /// <summary>FRM configurationlog.name — 대상 Revit 중앙파일(BIM Group)명.</summary>
        public string FrmBimGroupName { get; set; }

        /// <summary>FRM Connection Tag (EQP ID).</summary>
        public string FrmConnectionTag { get; set; }

        /// <summary>
        /// Revit Element Id (FRM bimID).
        /// ActionType=BdiMetaUpdate 일 때만 Export — Revit이 Id로 바로 BDI Update.
        /// </summary>
        public int? ExistingElementId { get; set; }

        /// <summary>원본 CAD 도면 좌표(정렬 전). Preview/감사용.</summary>
        public double CadRawPosX { get; set; }
        public double CadRawPosY { get; set; }

        /// <summary>DWG 전체 경로 (Excel/Preview용, JSON 미포함).</summary>
        [Newtonsoft.Json.JsonIgnore]
        public string SourceFilePath { get; set; }

        /// <summary>CAD 파일 Created/Modified/Accessed 중 가장 빠른 시각 (JSON 미포함).</summary>
        [Newtonsoft.Json.JsonIgnore]
        public DateTime? CadFileEarliestLocal { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public Dictionary<string, string> SourceAttributes { get; set; } = new Dictionary<string, string>();
    }

    /// <summary>
    /// 증설 배관(New Pipe) — PIPE_START 마커 + MLINK_NEW_PIPE 폴리라인 경로.
    /// </summary>
    public class MLinkPipeDTO
    {
        public string LateralNumber { get; set; }
        public string Utility { get; set; }
        public double Size { get; set; }
        public List<MLinkPointDTO> Vertices { get; set; } = new List<MLinkPointDTO>();
        public List<MLinkAutoDesignDTO> ChildNozzles { get; set; } = new List<MLinkAutoDesignDTO>();

        public string ActionType { get; set; }
        public string ChangeKind { get; set; }
        public string MappingResult { get; set; }
        public string ChangeDetail { get; set; }
    }

    /// <summary>레거시 경고 DTO — Standalone IsWarning 행으로 흡수. JSON에는 요약용으로만 유지.</summary>
    public class MLinkExportWarning
    {
        public string Code { get; set; }
        public string LateralNumber { get; set; }
        public string NozzleNumber { get; set; }
        public string Message { get; set; }
        public string SourceFileName { get; set; }
    }

    /// <summary>CAD→FRM 원점 정렬 메타.</summary>
    public class MLinkOriginAlignment
    {
        public double OffsetX { get; set; }
        public double OffsetY { get; set; }
        public int SampleCount { get; set; }
        public string AnchorKey { get; set; }
        public string Method { get; set; }
        public string Note { get; set; }
    }

    /// <summary>JSON Export 최상위 루트. 헤더 필드가 파일 상단에 오도록 선언 순서 유지.</summary>
    public class MLinkDesignPayload
    {
        /// <summary>Intent 스키마 버전.</summary>
        public int SchemaVersion { get; set; } = 2;

        /// <summary>Full | ChangedOnly</summary>
        public string IntentMode { get; set; } = MLinkIntentModes.Full;

        public string Project { get; set; }

        /// <summary>신규 물리 객체 생성 필요 건수 (노즐 Insert + 증설 배관).</summary>
        public int InsertCount { get; set; }

        /// <summary>기존 객체 BDI/속성 메타만 갱신 건수 (Clone/좌표계산 불필요).</summary>
        public int BdiMetaUpdateCount { get; set; }

        /// <summary>BDI 외 UT/SIZE 등 속성만 갱신 건수.</summary>
        public int PropertyUpdateCount { get; set; }

        public MLinkOriginAlignment OriginAlignment { get; set; }

        public List<MLinkPipeDTO> NewPipes { get; set; } = new List<MLinkPipeDTO>();
        public List<MLinkAutoDesignDTO> StandaloneNozzles { get; set; } = new List<MLinkAutoDesignDTO>();
        public List<MLinkExportWarning> Warnings { get; set; } = new List<MLinkExportWarning>();

        /// <summary>헤더 건수 재집계 — Export 직전 호출.</summary>
        public void RecalcActionCounts()
        {
            int inserts = 0;
            int bdiMeta = 0;
            int prop = 0;

            void CountNozzle(MLinkAutoDesignDTO n)
            {
                if (n == null || n.IsWarning) return;
                string a = (n.ActionType ?? string.Empty).Trim();
                if (string.Equals(a, MLinkActionTypes.Insert, System.StringComparison.OrdinalIgnoreCase))
                    inserts++;
                else if (string.Equals(a, MLinkActionTypes.BdiMetaUpdate, System.StringComparison.OrdinalIgnoreCase))
                    bdiMeta++;
                else if (string.Equals(a, MLinkActionTypes.PropertyUpdate, System.StringComparison.OrdinalIgnoreCase))
                    prop++;
                else if (!string.IsNullOrWhiteSpace(n.ChangeKind) &&
                         n.ChangeKind.IndexOf("ADDED", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    inserts++;
                else if (!string.IsNullOrWhiteSpace(n.ChangeKind) &&
                         n.ChangeKind.IndexOf("BDI", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    bdiMeta++;
                else if (!string.IsNullOrWhiteSpace(n.ChangeKind))
                    prop++;
            }

            foreach (MLinkAutoDesignDTO n in StandaloneNozzles ?? new List<MLinkAutoDesignDTO>())
                CountNozzle(n);

            foreach (MLinkPipeDTO p in NewPipes ?? new List<MLinkPipeDTO>())
            {
                if (p == null) continue;
                if (string.Equals(p.ActionType, MLinkActionTypes.Insert, System.StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(p.ChangeKind) &&
                     p.ChangeKind.IndexOf("PIPELINE_ADDED", System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    inserts++; // 배관 1건
                }

                foreach (MLinkAutoDesignDTO c in p.ChildNozzles ?? new List<MLinkAutoDesignDTO>())
                    CountNozzle(c);
            }

            InsertCount = inserts;
            BdiMetaUpdateCount = bdiMeta;
            PropertyUpdateCount = prop;
        }
    }

    public static class MLinkIntentModes
    {
        public const string Full = "Full";
        public const string ChangedOnly = "ChangedOnly";
    }
}
