using System.Collections.Generic;

using Autodesk.AutoCAD.DatabaseServices;

namespace JExporter
{
    public enum MAPPING_RESULT : int
    {
        NO_UPDATED = 1,
        BDI_UPDATED,
        NOZZLE_ADDED,
        PIPELINE_ADDED,
        BDI_UPDATE_ERROR,
        BDI_LENGTH_ERROR,
        NOT_MATCHED,
        UT_MISMATCHED,
    }

    public class AFCnFRMMapInfo
    {
        public BlockReference blockReference;
        public string textOnCAD;
        public AFCBlockNozzleInfo cad;
        public FRMDBNozzleInfo frm;
        public MAPPING_RESULT mappedResult;
        public string checkResult;
        public bool isTarget;
        public string CADFileName;

        public AFCnFRMMapInfo(BlockReference blockReference, string text, AFCBlockNozzleInfo cad, FRMDBNozzleInfo fnd, MAPPING_RESULT result, string checkResult, bool isTarget, string CADFileName)
        {
            this.blockReference = blockReference;
            this.textOnCAD = text;
            this.cad = cad;
            this.frm = fnd;
            this.mappedResult = result;
            this.checkResult = checkResult;
            this.isTarget = isTarget;
            this.CADFileName = CADFileName;
        }
    }

    public class AFCBlockNozzleInfo
    {
        public double PositionX { get; set; }
        public double PositionY { get; set; }
        public double PositionZ { get; set; }
        public Dictionary<string, string> Attributes { get; set; }
        public string NO { get; set; }
        public string UT { get; set; }
        public string AFC_BDI { get; set; }
        public string FRM_BDI { get; set; }
        public string LN { get; set; }
        public string Size { get; set; }
        public string SizeInch { get; set; }
        public BlockReference blockReference { get; set; }

        /// <summary>원본 DWG BlockReference Handle — Feedback 재오픈 시 조회용.</summary>
        public long BlockHandle { get; set; }
    }

    public class FRMDBNozzleInfo
    {
        public string PROJECT;
        public string LATERALNUMBER;
        public string NOZZLE_NUM;
        public string NOZZLE_TYPE;
        public string NOZZLE_TAG;
        /// <summary>Revit Element Id (objectinstancelog.bimid / W5D COMPONENT_BIMID).</summary>
        public string COMPONENT_BIMID;
        public string IDX;
        public string BIMDESIGNINFO;
        /// <summary>Connection Tag = EQP ID (CONNECTIONPOINTINSTANCELOG.TAG / W5D CONNECTIONTAG).</summary>
        public string CONNECTIONTAG;
        public string LINK;
        public string OPTIME;
        public double X;
        public double Y;
        public double Z;
        public string SIZE;
        public string UT;
        public string UT_GROUP_NAME;

        /// <summary>
        /// FRM configurationlog.name — 표준화된 Revit 파일명(BIM Group).
        /// AFC CAD가 반영될 대상 Revit 중앙파일 맵핑 키.
        /// </summary>
        public string BIM_GROUP_NAME;

        public FRMDBNozzleInfo()
        {
            this.PROJECT = "";
            this.LATERALNUMBER = "";
            this.NOZZLE_NUM = "";
            this.NOZZLE_TYPE = "";
            this.NOZZLE_TAG = "";
            this.COMPONENT_BIMID = "";
            this.IDX = "";
            this.BIMDESIGNINFO = "";
            this.CONNECTIONTAG = "";
            this.LINK = "";
            this.OPTIME = "";
            this.X = 0;
            this.Y = 0;
            this.Z = 0;
            this.SIZE = "";
            this.UT = "";
            this.UT_GROUP_NAME = "";
            this.BIM_GROUP_NAME = "";
        }
    }

    /// <summary>LN+NO → Revit bimID / BIM Group Name 역룩업 행.</summary>
    public class FrmBimGroupMapRow
    {
        public string LATERALNUMBER { get; set; }
        public string NOZZLE_NUM { get; set; }
        public string BIMID { get; set; }
        public string BIM_GROUP_NAME { get; set; }
        public string CONNECTIONTAG { get; set; }
    }

    public class FRMDBConnectorInfo
    {
        public string COMPONENT_BIMID;
        public System.Guid CONNECTOR_GUID;
        public string INSTANCE_NAME;
        public string BDI;
        public string NO;
    }
}
