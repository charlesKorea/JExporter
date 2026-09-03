namespace JExporter
{
    public class MODELING_RESULT_DATA
    {
        public string HUorFU { get; set; }
        public string EQPID { get; set; }
        public string DataUpdatedDate { get; set; }
        public string LastRequestDate { get; set; }
        public string LastInspectDate { get; set; }
    }

    public class JBAMM_NOZ_RAW_DATA
    {
        public string fileKey { get; set; }
        public string id { get; set; }
        public string name { get; set; }
        public string state { get; set; }
        public string s5did { get; set; }
        public string changed { get; set; }
        public string verifyResult { get; set; }
        public string UdpateTime { get; set; }
    }

    public class TargetEQPInfo
    {
        public string Type { get; set; }
        public string ConstructionCode { get; set; }
        public string EQPID { get; set; }
        public string LayInDate { get; set; }
        public string Sequence { get; set; }
        public string WorkType { get; set; }
        public string Project { get; set; }
        public string Bay { get; set; }
        public string Investment { get; set; }
    }
}
