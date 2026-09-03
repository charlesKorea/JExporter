using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;

using Dapper;


namespace JExporter
{
    public class FrmDatabaseService : IDisposable
    {
        private SqlConnection _connection;

        public bool Open()
        {
            _connection?.Dispose();
            _connection = new SqlConnection(DatabaseSettings.FrmConnectionString);
            _connection.Open();
            return _connection.State == ConnectionState.Open;
        }

        public void LoadNozzleData(FileResult file)
        {
            if (_connection == null || _connection.State != ConnectionState.Open)
                throw new InvalidOperationException("FRM database connection is not open.");

            Stopwatch sw = Stopwatch.StartNew();

            file.Utility = file.CADBlockList
                .GroupBy(cad => cad.UT)
                .OrderByDescending(group => group.Count())
                .FirstOrDefault()?
                .Key;

            var blockUT = file.Utility;
            var conditionForUT = BuildUtilityCondition(blockUT);

            // W5D 좌표축: PX→X(평면 X), PZ→Y(평면 Y), PY→Z(표고)
            string nozzleQuery = BuildW5dNozzleSelect(conditionForUT, projectFilter: null);

            file.FRMNozzleList = _connection.Query<FRMDBNozzleInfo>(nozzleQuery).ToList();

            // LN+NO → bimID / BIM Group Name / ConnectionTag 보강
            EnrichWithBimGroupMapping(file.FRMNozzleList, ResolveProjectForEnrich(file));

            Logger.Info(
                $"==== [2] FRM W5D_NOZZLEDATA 데이터 UT:{blockUT} {file.FRMNozzleList.Count}EA " +
                $"within {sw.ElapsedMilliseconds} msec 추출 완료 " +
                $"(BIM Group 매핑 {file.FRMNozzleList.Count(n => !string.IsNullOrWhiteSpace(n.BIM_GROUP_NAME))} EA) ====");
        }

        /// <summary>
        /// M-Link ChangedOnly용 — 프로젝트 노즐 전체 1회 로드 (UT 필터 없음).
        /// BIMDESIGNINFO는 끝 4자(_NNN)를 제거한 설비코드로 반환 (기존 Excel 경로와 동일).
        /// LN+NO 기준으로 Revit Element Id(bimID) 및 BIM Group Name(Revit 파일명)을 보강한다.
        /// </summary>
        public List<FRMDBNozzleInfo> LoadNozzlesForProject(string project)
        {
            if (_connection == null || _connection.State != ConnectionState.Open)
                throw new InvalidOperationException("FRM database connection is not open.");

            if (string.IsNullOrWhiteSpace(project))
                throw new ArgumentException("project is required", nameof(project));

            Stopwatch sw = Stopwatch.StartNew();

            string safeProject = project.Replace("'", "''");
            string nozzleQuery = BuildW5dNozzleSelect(
                conditionForUT: null,
                projectFilter: $"N.PROJECT = '{safeProject}'");

            List<FRMDBNozzleInfo> list = _connection.Query<FRMDBNozzleInfo>(nozzleQuery, commandTimeout: 120).ToList();
            EnrichWithBimGroupMapping(list, project);

            int mapped = list.Count(n => !string.IsNullOrWhiteSpace(n.BIM_GROUP_NAME));
            Logger.Info(
                "[M-Link FRM] 프로젝트 전체 노즐 로드 — Project={Project}, Count={Count}, " +
                "BimGroupMapped={Mapped}, {Ms} msec",
                project,
                list.Count,
                mapped,
                sw.ElapsedMilliseconds);
            return list;
        }

        public List<FRM_OBJCET_CODE_DATA> GetEquipmentCodes(string project)
        {
            if (_connection == null || _connection.State != ConnectionState.Open)
                throw new InvalidOperationException("FRM database connection is not open.");

            Stopwatch sw = Stopwatch.StartNew();

            var query = $@"
                        select project_id PROJECT,
                            subdivision1_nm SUBDIV1_NAME,
                            subdivision2_nm SUBDIV2_NAME,
                            equipment_cd TAG,
                            construction_cd CONSTRUCTIONCODE
                        from WEBDB.WEBDEV5D.EQUIPMENTCODE
                        where project_id = '{project}'
                            and subdivision1_nm not in ('ENVIRONMENT', '7-FACILITY')
                            and equipment_cd is not null
                            and equipment_cd <> ''
                            and construction_cd is not null
                            and construction_cd <> ''
                        ";

            Logger.Info(query);

            var objCodes = _connection.Query<FRM_OBJCET_CODE_DATA>(query, commandTimeout: 600).ToList();

            Logger.Info($"[FRMDB][OBJECT CODE정보] {project} - {objCodes.Count} EA within {sw.ElapsedMilliseconds} msec");

            return objCodes;
        }

        public List<FRM_OBJECT_LAYOUT_POC_DATA> GetObjectPocData(string project)
        {
            if (_connection == null || _connection.State != ConnectionState.Open)
                throw new InvalidOperationException("FRM database connection is not open.");

            Stopwatch sw = Stopwatch.StartNew();

            var projectKey = project.Replace("-", "_");
            var tablePath = $"{projectKey}.dbo.";

            var query = $@"
                        select 
                            '{projectKey}' PROJECT, M.CONSTRUCTIONCODE CONSTRUCTIONCODE, M.TAG TAG, C.NAME SUBDIV1_NAME, D.NAME SUBDIV2_NAME, A.NAME AS OBJECT_NAME,
                            cast(round(M.PX*1000, 0) as BIGINT) INSTANCE_PX,  
                            cast(round(M.PZ*1000, 0) as BIGINT) INSTANCE_PY,  
                            cast(round(M.PY*1000, 0) as BIGINT) INSTANCE_PZ,  
                            B.NAME AS POC_NAME,
                            UG.NAME AS UT_GROUP,
                            F.NAME AS UT,
                            case when B.TYPE = 0 then convert(varchar(10), round(B.EXTENTONE * 1000, 0))
                                 when B.TYPE = 1 then convert(varchar(10), round(B.EXTENTONE * 1000, 0)) + '/' + convert(varchar(10), round(B.EXTENTTWO * 1000, 0)) END as POC_SIZE,
                            cast(round(N.PX*1000, 0) as bigint) as POC_INSTANCE_PX,
                            cast(round(N.PZ*1000, 0) as bigint) as POC_INSTANCE_PY,
                            cast(round(N.PY*1000, 0) as bigint) as POC_INSTANCE_PZ,
                            N.INSTANCEID as CONNECTOR_GUID,
                            case when N.OUTLET IS NULL then 'N' else 'Y' END USEYN,
                            (select AF.NAME from {tablePath}ZONELOG AF (NOLOCK) where AF.OPERATIONTYPE != 2 and AF.ZONEID = (select BB.PARENTZONEID from {tablePath}ZONELOG BB where BB.OPERATIONTYPE != 2 and BB.ZONEID = M.ZONEID)) FLOOR
                        from (select * from {tablePath}OBJECTINSTANCELOG (NOLOCK) where 1=1 ) M
                            inner join {tablePath}CONNECTIONPOINTINSTANCELOG N (NOLOCK) on M.INSTANCEID = N.OWNERID
                            inner join {tablePath}OBJECTLOG A (NOLOCK) on M.OBJECTID = A.OBJECTID
                            inner join {tablePath}CONNECTIONPOINTLOG B (NOLOCK) on N.POCID = B.POINTID
                            left outer join {tablePath}CompositeObjectItemLog H (NOLOCK) on H.ITEMID = N.COMPOSITEITEMID
                            left outer join (select subdivid, name from {tablePath}subdivisionlog (nolock) where operationtype != 2) C on A.subdivision1 = C.subdivid
                            left outer join (select subdivid, name from {tablePath}subdivisionlog (nolock) where operationtype != 2) D on A.subdivision2 = D.subdivid
                            left outer join (select utilityid, name, groupid, optime from {tablePath}utilitylog (nolock) where operationtype != 2) F on B.utilityid = f.utilityid
                            left outer join (select name, groupid from {tablePath}utilitygrouplog (nolock) where operationtype != 2) UG on B.utilityid = F.utilityid and ug.groupid = F.groupid
                            left outer join (select instanceid, floor, bay from webdb.webdev5d.w5d_zone_instance (nolock) where project_id = '{projectKey}' ) Z on M.instanceid = Z.instanceid
                        where
                            M.operationtype != 2 and A.operationtype != 2 and B.operationtype != 2 and N.operationtype != 2
                            and C.NAME not in ('5-ELECTRICAL', 'BIM', 'ENVIRONMENT', '기타')
                            and UG.NAME not in ('ST-S5D-기타', 'ST-S5D-ELECTRICAL', 'ST-S5D-VAC', 'ST-S5D-EXHAUST', 'ST-S5D-UPW')
                            and UG.NAME not like 'ST-S5D-TOXIC%'   
                            and UG.NAME not like 'ST-S5D-Chemical%'  
                            and F.NAME is not null  
                            and F.NAME not like '%COOLANT%'
                            and F.NAME <> 'LPR'
                            and F.NAME <> 'LTR'
                            order by CONSTRUCTIONCODE, TAG, SUBDIV1_NAME, SUBDIV2_NAME, UT                            
                        ";

            Logger.Info(query);

            var objLayoutPocData = _connection.Query<FRM_OBJECT_LAYOUT_POC_DATA>(query, commandTimeout: 600).ToList();

            Logger.Info($"[FRMDB][OBJECT 제원정보] {project} - {objLayoutPocData.Count} EA within {sw.ElapsedMilliseconds} msec");

            return objLayoutPocData;
        }

        public void Dispose()
        {
            _connection?.Dispose();
            _connection = null;
        }

        /// <summary>
        /// jBAM GetFRMBIMGroupData 노즐 쿼리의 역방향:
        /// LN + NozzleNo(BDI 끝 3자리) → objectinstancelog.bimid(Revit Element Id)
        /// → configurationlog.name(BIM Group = Revit 파일명).
        /// </summary>
        public void EnrichWithBimGroupMapping(IList<FRMDBNozzleInfo> nozzles, string project)
        {
            if (nozzles == null || nozzles.Count == 0)
                return;

            // 프로젝트별 묶음 — LoadNozzleData는 다프로젝트 혼재 가능
            var byProject = nozzles
                .Where(n => n != null)
                .GroupBy(n =>
                {
                    string p = !string.IsNullOrWhiteSpace(project) ? project : n.PROJECT;
                    return (p ?? string.Empty).Trim();
                }, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var group in byProject)
            {
                if (string.IsNullOrWhiteSpace(group.Key))
                    continue;

                try
                {
                    ApplyBimGroupMap(group.ToList(), group.Key);
                }
                catch (Exception ex)
                {
                    Logger.Warning(
                        ex,
                        "[FRM] BIM Group 맵핑 실패 — Project={Project}. W5D bimID/C.Tag만 유지합니다.",
                        group.Key);
                }
            }
        }

        private void ApplyBimGroupMap(List<FRMDBNozzleInfo> nozzles, string project)
        {
            string tablePath = FrmProjectCatalogResolver.ResolveTablePath(project);
            if (string.IsNullOrEmpty(tablePath))
            {
                Logger.Warning("[FRM] BIM Group 맵핑 스킵 — 카탈로그 해석 실패 Project={Project}", project);
                return;
            }

            Stopwatch sw = Stopwatch.StartNew();
            string mapQuery = BuildBimGroupMapQuery(tablePath, project);
            List<FrmBimGroupMapRow> rows;
            try
            {
                rows = _connection.Query<FrmBimGroupMapRow>(mapQuery, commandTimeout: 180).ToList();
            }
            catch (Exception ex)
            {
                // 하이픈 카탈로그 재시도 (jBAM Initial Catalog = P4-1 등)
                string altCatalog = project.Trim();
                if (!string.Equals(altCatalog.Replace("-", "_"), altCatalog, StringComparison.Ordinal) &&
                    !string.Equals(FrmProjectCatalogResolver.ResolveCatalog(project), altCatalog, StringComparison.OrdinalIgnoreCase))
                {
                    string altPath = altCatalog + ".dbo.";
                    Logger.Info("[FRM] BIM Group 맵핑 재시도 — Catalog={Catalog}", altCatalog);
                    rows = _connection.Query<FrmBimGroupMapRow>(BuildBimGroupMapQuery(altPath, project), commandTimeout: 180).ToList();
                }
                else
                {
                    throw new InvalidOperationException(
                        $"BIM Group map query failed for {tablePath}: {ex.Message}", ex);
                }
            }

            // LN|NO → 첫 유효 행 (capa 제외된 configuration 우선 이미 쿼리에서 처리)
            var byLnNo = new Dictionary<string, FrmBimGroupMapRow>(StringComparer.OrdinalIgnoreCase);
            var byBimId = new Dictionary<string, FrmBimGroupMapRow>(StringComparer.OrdinalIgnoreCase);

            foreach (FrmBimGroupMapRow row in rows)
            {
                if (row == null) continue;

                string no = NormalizeNozzleNumber(row.NOZZLE_NUM);
                string ln = (row.LATERALNUMBER ?? string.Empty).Trim();
                if (ln.Length > 0 && no.Length > 0)
                {
                    string key = MakeLnNoKey(ln, no);
                    if (!byLnNo.ContainsKey(key))
                        byLnNo[key] = row;
                }

                string bimId = (row.BIMID ?? string.Empty).Trim();
                if (bimId.Length > 0 && !byBimId.ContainsKey(bimId))
                    byBimId[bimId] = row;
            }

            int hitLnNo = 0;
            int hitBimId = 0;
            foreach (FRMDBNozzleInfo n in nozzles)
            {
                if (n == null) continue;

                FrmBimGroupMapRow hit = null;
                string lnKey = MakeLnNoKey(
                    (n.LATERALNUMBER ?? string.Empty).Trim(),
                    NormalizeNozzleNumber(n.NOZZLE_NUM));

                if (byLnNo.TryGetValue(lnKey, out hit))
                    hitLnNo++;
                else if (!string.IsNullOrWhiteSpace(n.COMPONENT_BIMID) &&
                         byBimId.TryGetValue(n.COMPONENT_BIMID.Trim(), out hit))
                    hitBimId++;

                if (hit == null)
                    continue;

                if (!string.IsNullOrWhiteSpace(hit.BIMID))
                    n.COMPONENT_BIMID = hit.BIMID.Trim();

                if (!string.IsNullOrWhiteSpace(hit.BIM_GROUP_NAME))
                    n.BIM_GROUP_NAME = hit.BIM_GROUP_NAME.Trim();

                // W5D CONNECTIONTAG가 비어 있으면 CPI.TAG(EQP ID)로 보강
                if (string.IsNullOrWhiteSpace(n.CONNECTIONTAG) || n.CONNECTIONTAG == "-")
                {
                    if (!string.IsNullOrWhiteSpace(hit.CONNECTIONTAG))
                        n.CONNECTIONTAG = hit.CONNECTIONTAG.Trim();
                }
            }

            Logger.Info(
                "[FRM] BIM Group 맵핑 완료 — Project={Project}, MapRows={Rows}, " +
                "HitByLnNo={LnNo}, HitByBimId={BimId}, {Ms} msec",
                project,
                rows.Count,
                hitLnNo,
                hitBimId,
                sw.ElapsedMilliseconds);
        }

        /// <summary>
        /// jBAM GetFRMBIMGroupData 커넥터 쿼리 구조를 역으로 사용:
        /// configuration ← configurationitem ← objectinstance(nozzle) ← connectionpoint ← CPI.
        /// </summary>
        private static string BuildBimGroupMapQuery(string tablePath, string project)
        {
            string confNameFilter = BuildBimGroupNameFilter(project);
            return $@"
SELECT
    LTRIM(RTRIM(ISNULL(o.lateralnumber, ''))) AS LATERALNUMBER,
    CASE
        WHEN ISNUMERIC(RIGHT(LTRIM(RTRIM(ISNULL(cpi.bimdesigninfo, ''))), 3)) = 1
            THEN RIGHT(LTRIM(RTRIM(cpi.bimdesigninfo)), 3)
        ELSE NULL
    END AS NOZZLE_NUM,
    CASE
        WHEN o.bimid IS NULL OR LTRIM(RTRIM(CAST(o.bimid AS NVARCHAR(64)))) = '' THEN
            CASE
                WHEN CHARINDEX('(', ISNULL(o.idx, '')) > 1 THEN
                    LTRIM(RTRIM(LEFT(o.idx, CHARINDEX('(', o.idx) - 1)))
                ELSE
                    LTRIM(RTRIM(ISNULL(o.idx, '')))
            END
        ELSE LTRIM(RTRIM(CAST(o.bimid AS NVARCHAR(64))))
    END AS BIMID,
    LTRIM(RTRIM(conf.name)) AS BIM_GROUP_NAME,
    LTRIM(RTRIM(cpi.referencetag)) AS CONNECTIONTAG
FROM {tablePath}objectinstancelog o WITH (NOLOCK)
INNER JOIN {tablePath}configurationitemlog cfi WITH (NOLOCK)
    ON o.instanceid = cfi.objectid
    AND cfi.operationtype < 2
INNER JOIN {tablePath}configurationlog conf WITH (NOLOCK)
    ON cfi.configurationid = conf.configurationid
    AND conf.operationtype < 2
    {confNameFilter}
    AND conf.name NOT LIKE '%capa%'
INNER JOIN {tablePath}objectlog ol WITH (NOLOCK)
    ON o.OBJECTID = ol.OBJECTID
    AND ol.operationtype < 2
INNER JOIN {tablePath}connectionpointlog cp WITH (NOLOCK)
    ON o.OBJECTID = cp.OBJECTID
    AND cp.operationtype < 2
    AND cp.INFORMATION = 'nozzle'
LEFT JOIN {tablePath}CONNECTIONPOINTINSTANCELOG cpi WITH (NOLOCK)
    ON o.instanceid = cpi.ownerid
    AND cp.POINTID = cpi.POCID
    AND cpi.OPERATIONTYPE < 2
    AND ISNULL(cpi.referencetag, '') <> ''
WHERE o.operationtype < 2
  AND o.name LIKE '%nozzle%'
";
        }

        private static string BuildBimGroupNameFilter(string project)
        {
            string p = (project ?? string.Empty).Trim();
            if (string.Equals(p, "X1", StringComparison.OrdinalIgnoreCase))
                return "AND conf.name LIKE '%M-PJT%'";

            if (string.Equals(p, "X2", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p, "X2-2", StringComparison.OrdinalIgnoreCase))
                return "AND conf.name LIKE '%XX%'";

            return string.Empty;
        }

        private static string BuildW5dNozzleSelect(string conditionForUT, string projectFilter)
        {
            var where = new List<string>
            {
                "NOZZLE_TYPE = 0",
                "N.OPERATIONTYPE != 2",
                "BIMDESIGNINFO != ''"
            };
            if (!string.IsNullOrWhiteSpace(conditionForUT))
                where.Add($"({conditionForUT})");
            if (!string.IsNullOrWhiteSpace(projectFilter))
                where.Add(projectFilter);

            string whereSql = string.Join(" AND ", where);

            return $@"
SELECT N.PROJECT, N.LATERALNUMBER, NOZZLE_NUM, NOZZLE_TYPE, NOZZLE_TAG,
    CASE
        WHEN COMPONENT_BIMID IS NOT NULL THEN CAST(COMPONENT_BIMID AS VARCHAR)
        ELSE CASE
                WHEN CHARINDEX('(', IDX) > 0
                    THEN SUBSTRING(IDX, CHARINDEX('(', IDX) + 1, CHARINDEX(')', IDX) - CHARINDEX('(', IDX) - 1)
                ELSE IDX
             END
    END AS COMPONENT_BIMID,
    IDX,
    CASE WHEN BIMDESIGNINFO IS NOT NULL AND LEN(BIMDESIGNINFO) >= 4
         THEN LEFT(BIMDESIGNINFO, LEN(BIMDESIGNINFO) - 4)
         ELSE BIMDESIGNINFO END AS BIMDESIGNINFO,
    CONNECTIONTAG,
    CASE ISNULL(CONVERT(VARCHAR(MAX), OUTLET), '') WHEN '' THEN 'N' ELSE 'Y' END AS LINK,
    N.OPTIME,
    PX AS X,
    PZ AS Y,
    PY AS Z,
    EXTENTONE SIZE,
    P.UTILITYGROUP AS UT_GROUP_NAME,
    P.UTILITY AS UT,
    CAST(NULL AS NVARCHAR(256)) AS BIM_GROUP_NAME
FROM WEBDEV5D.W5D_NOZZLEDATA N
LEFT OUTER JOIN WEBDB.WEBDEV5D.W5D_PIPEDATA P
    ON P.LATERALNUMBER = N.LATERALNUMBER
    AND N.NOZZLE_TAG LIKE '%' + P.UTILITY + '\_%' ESCAPE '\'
    AND N.OPERATIONTYPE != 2
    AND P.PROJECT = N.PROJECT
WHERE {whereSql}
ORDER BY N.LATERALNUMBER, NOZZLE_NUM";
        }

        private static string ResolveProjectForEnrich(FileResult file)
        {
            if (file == null) return null;
            if (!string.IsNullOrWhiteSpace(file.Project))
                return file.Project.Trim();

            return file.FRMNozzleList?
                .Where(n => n != null && !string.IsNullOrWhiteSpace(n.PROJECT))
                .GroupBy(n => n.PROJECT.Trim(), StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefault();
        }

        private static string MakeLnNoKey(string ln, string no) => $"{ln}|{no}";

        private static string NormalizeNozzleNumber(string no)
        {
            if (string.IsNullOrWhiteSpace(no)) return string.Empty;
            string t = no.Trim();
            if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= 0 && n <= 999)
                return n.ToString("D3", CultureInfo.InvariantCulture);
            return t;
        }

        private static string BuildUtilityCondition(string blockUT)
        {
            string conditionForUT = $"UTILITY = '{blockUT}'";
            if (blockUT == "LPS") conditionForUT = $"UTILITY = 'LPS' or UTILITY = 'LPR'";
            else if (blockUT == "LTR" || blockUT == "LTS") conditionForUT = $"UTILITY = 'LTR' or UTILITY = 'LTS'";
            else if (StringHelper.IsStringContains(blockUT, "GN2")) conditionForUT = $"UTILITY like 'GN2%'";
            else if (StringHelper.IsStringContains(blockUT, "NFW")) conditionForUT = $"UTILITY like 'NFW%'";
            else if (StringHelper.IsStringContains(blockUT, "FWW")) conditionForUT = $"UTILITY like 'FWW%'";

            return conditionForUT;
        }
    }
}
