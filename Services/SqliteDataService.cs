using System.Collections.Generic;
using System.Data;


namespace JExporter
{
    public class SqliteDataService
    {
        public List<JBAMM_NOZ_RAW_DATA> GetJBAMMData(string projectLine)
        {
            var results = new List<JBAMM_NOZ_RAW_DATA>();

            string pjt = "X1";
            if (projectLine == "X2") pjt = "X21";
            else if (projectLine == "X2-2") pjt = "X22";

            var sqlite = new SQLite();
            var sql = $@"select * 
                            from {pjt}DiffRawData 
                            where name like '%nozzle%' 
                            and state <> 'DEL'
                            and s5did != 0";
            var dt = sqlite.SelectWithFullCommandText(sql).Tables[0];
            Logger.Info(sql);

            if (dt != null && dt.Rows.Count > 0)
            {
                foreach (DataRow dr in dt.Rows)
                {
                    if (dr == null) continue;

                    var raw = new JBAMM_NOZ_RAW_DATA();

                    int i = 0;
                    raw.fileKey = dr[i++].ToString();
                    raw.id = dr[i++].ToString();
                    raw.name = dr[i++].ToString();
                    raw.state = dr[i++].ToString();
                    raw.s5did = dr[i++].ToString();
                    raw.changed = dr[i++].ToString();
                    raw.verifyResult = dr[i++].ToString();
                    raw.UdpateTime = dr[i++].ToString();

                    results.Add(raw);
                }
            }

            Logger.Info($"=== GetJBAMMData COUNT: {results.Count} EA");
            return results;
        }

        public List<MODELING_RESULT_DATA> GetHUResultData(string projectLine)
        {
            var results = new List<MODELING_RESULT_DATA>();

            var sqlite = new SQLite(DatabaseSettings.ModelingDbPath);

            string pjt = "X1";
            if (projectLine == "X2") pjt = "PH1";
            else if (projectLine == "X2-2") pjt = "PH2";

            var sql = $@"select HUorFU, EQPID, DataUpdatedDate, LastRequestDate, LastInspectDate
                            from HUResult
                            where PJT = '{pjt}'";
            var dt = sqlite.SelectWithFullCommandText(sql).Tables[0];
            Logger.Info(sql);

            if (dt != null && dt.Rows.Count > 0)
            {
                foreach (DataRow dr in dt.Rows)
                {
                    if (dr == null) continue;

                    var raw = new MODELING_RESULT_DATA();

                    int i = 0;
                    raw.HUorFU = dr[i++].ToString();
                    raw.EQPID = dr[i++].ToString();
                    raw.DataUpdatedDate = dr[i++].ToString();
                    raw.LastRequestDate = dr[i++].ToString();
                    raw.LastInspectDate = dr[i++].ToString();

                    results.Add(raw);
                }
            }

            Logger.Info($"=== GetHUResultData COUNT: {results.Count} EA");
            return results;
        }
    }
}
