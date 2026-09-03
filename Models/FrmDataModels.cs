using System;

namespace JExporter
{
    public class FRM_OBJCET_CODE_DATA
    {
        public string PROJECT { get; set; }
        public string SUBDIV1_NAME { get; set; }
        public string SUBDIV2_NAME { get; set; }
        public string TAG { get; set; }
        public string CONSTRUCTIONCODE { get; set; }
    }

    public class FRM_OBJECT_LAYOUT_POC_DATA
    {
        public string PROJECT { get; set; }
        public string OBJECT_NAME { get; set; }
        public string SUBDIV1_NAME { get; set; }
        public string SUBDIV2_NAME { get; set; }
        public Guid CONNECTOR_GUID { get; set; }
        public string TAG { get; set; }
        public string CONSTRUCTIONCODE { get; set; }
        public double INSTANCE_PX { get; set; }
        public double INSTANCE_PY { get; set; }
        public double INSTANCE_PZ { get; set; }
        public string POC_NAME { get; set; }
        public string UT_GROUP { get; set; }
        public string UT { get; set; }
        public string CODE { get; set; }
        public int POC_TYPE { get; set; }
        public string POC_SIZE { get; set; }
        public string POC_SIZE_TWO { get; set; }
        public string POC_UNIT { get; set; }
        public string POC_INSTANCE_TAG { get; set; }
        public string POC_INSTANCE_REFERENCETAG { get; set; }
        public double POC_INSTANCE_PX { get; set; }
        public double POC_INSTANCE_PY { get; set; }
        public double POC_INSTANCE_PZ { get; set; }
        public string POC_TAG { get; set; }
        public string TOOL_TAG { get; set; }
        public string FLOOR { get; set; }
        public string USEYN { get; set; }
    }
}
