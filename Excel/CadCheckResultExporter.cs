using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

using OfficeOpenXml;
using OfficeOpenXml.Style;


namespace JExporter
{
    public class CadCheckResultExporter
    {
        public void Export(ExcelExportContext context, List<FileResult> fileList)
        {
            // EPPlus 설정 (라이선스 지정 필요)
            ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

            //엑셀 저장할 파일 위치
            string filePath = Path.Combine(Path.GetDirectoryName(fileList[0].FilePath), $"{context.Project}_{context.Floor}_SDS CAD Check Result {fileList.Count()} EA_{context.TodaySuffix}.xlsx");

            int nHeaderRow = 1;
            int nColumn = 1;
            int nCurRowIndex = 2;

            Stopwatch sw = new Stopwatch();
            sw.Start();

            using (var package = new ExcelPackage())
            {
                //Detail Data
                int maxCol = 0, maxRow = 0;

                #region Summary

                //Summary
                var ws = package.Workbook.Worksheets.Add("统计(통계)");

                ws.Cells[nHeaderRow, nColumn++].Value = "图纸文件名(도면명)";
                ws.Cells[nHeaderRow, nColumn++].Value = "Nozzle数量(노즐수)";
                ws.Cells[nHeaderRow, nColumn++].Value = "和5D不一致数(5D불일치수)";
                ws.Cells[nHeaderRow, nColumn++].Value = "增设Nozzle数量(증설된노즐수)";
                ws.Cells[nHeaderRow, nColumn++].Value = "增设管道数量(증설된배관수)";
                ws.Cells[nHeaderRow, nColumn].Value = "Error数量(오류수)";
                //ws.Cells[nHeaderRow, nColumn++].Value = "出图对象Nozzle数量(출도대상노즐수)";
                //ws.Cells[nHeaderRow, nColumn].Value = "出图对象Nozzle数量(Error)(출도대상NG수)";
                //ws.Cells[nHeaderRow, nColumn++].Value = "Changed(%)";
                //ws.Cells[nHeaderRow, nColumn++].Value = "Errors(%)";
                maxCol = nColumn;

                // 데이터 삽입
                int nCurRow = 2;
                foreach (var file in fileList)
                {
                    nColumn = 1;
                    int nTotalNozzles = file.MapInfoList.Count(c => c.cad != null);
                    int nBDIUpdates = file.MapInfoList.Count(c => c.mappedResult == MAPPING_RESULT.BDI_UPDATED);
                    int nNozzleAddeds = file.MapInfoList.Count(c => c.mappedResult == MAPPING_RESULT.NOZZLE_ADDED) + file.MapInfoList.Count(c => c.mappedResult == MAPPING_RESULT.PIPELINE_ADDED);
                    int nPipeAddeds = file.MapInfoList.Where(c => c.mappedResult == MAPPING_RESULT.PIPELINE_ADDED).Select(c => c.cad.LN).Distinct().Count();
                    int nErrors = file.MapInfoList.Count(c => c.mappedResult == MAPPING_RESULT.BDI_UPDATE_ERROR ||
                                                                c.mappedResult == MAPPING_RESULT.BDI_LENGTH_ERROR ||
                                                                c.mappedResult == MAPPING_RESULT.NOT_MATCHED ||
                                                                c.mappedResult == MAPPING_RESULT.UT_MISMATCHED);
                    int nTargetNozzles = file.MapInfoList.Count(c => c.isTarget == true);
                    int nTargetNozzleNGs = file.MapInfoList.Where(c => c.isTarget == true).
                                                            Count(a => a.mappedResult == MAPPING_RESULT.BDI_UPDATE_ERROR ||
                                                                        a.mappedResult == MAPPING_RESULT.BDI_LENGTH_ERROR ||
                                                                        a.mappedResult == MAPPING_RESULT.NOT_MATCHED ||
                                                                        a.mappedResult == MAPPING_RESULT.UT_MISMATCHED);
                    ws.Cells[nCurRow, nColumn++].Value = file.FileName;
                    ws.Cells[nCurRow, nColumn++].Value = nTotalNozzles;
                    ws.Cells[nCurRow, nColumn++].Value = nBDIUpdates;
                    ws.Cells[nCurRow, nColumn++].Value = nNozzleAddeds;
                    ws.Cells[nCurRow, nColumn++].Value = nPipeAddeds;
                    ws.Cells[nCurRow, nColumn++].Value = nErrors;
                    //ws.Cells[nCurRow, nColumn++].Value = nTargetNozzles;
                    //ws.Cells[nCurRow, nColumn++].Value = nTargetNozzleNGs;
                    //ws.Cells[nCurRow, nColumn++].Value = GetIntPercentage(nTotalNozzles, nBDIUpdates + nNozzleAddeds);
                    //ws.Cells[nCurRow, nColumn].Value = GetIntPercentage(nTotalNozzles, nErrors);
                    nCurRow++;
                }
                //ws.Cells[$"{util.CadEditorHelper.DecToAlphabet(nCol)}{nRow}"].Formula = $"=SUM({util.CadEditorHelper.DecToAlphabet(nCol - 5)}{nRow}:{util.CadEditorHelper.DecToAlphabet(nCol - 1)}{nRow})";


                //종합:통계
                nColumn = 2;
                ws.Cells[nCurRow, nColumn - 1].Formula = $"=COUNTA(A2:A{nCurRow - 1})"; nColumn++;
                ws.Cells[nCurRow, nColumn - 1].Formula = $"=SUM(B2:B{nCurRow - 1})"; nColumn++;
                ws.Cells[nCurRow, nColumn - 1].Formula = $"=SUM(C2:C{nCurRow - 1})"; nColumn++;
                ws.Cells[nCurRow, nColumn - 1].Formula = $"=SUM(D2:D{nCurRow - 1})"; nColumn++;
                ws.Cells[nCurRow, nColumn - 1].Formula = $"=SUM(E2:E{nCurRow - 1})"; nColumn++;
                ws.Cells[nCurRow, nColumn - 1].Formula = $"=SUM(F2:F{nCurRow - 1})"; nColumn++;
                //ws.Cells[nCurRow, nColumn - 1].Formula = $"=SUM(G2:G{nCurRow - 1})"; nColumn++;
                //ws.Cells[nCurRow, nColumn - 1].Formula = $"=SUM(H2:H{nCurRow - 1})";

                nColumn = 3;
                var nTotalRow = nCurRow + 1;
                ws.Cells[nTotalRow, nColumn].Formula = $"={CadEditorHelper.DecToAlphabet(nColumn - 1)}{nCurRow}/{CadEditorHelper.DecToAlphabet(nColumn - 2)}{nCurRow}"; //C
                ws.Cells[nTotalRow, nColumn].Style.Numberformat.Format = "0.0%"; //전체 노즐 대비 5D 불일치 %
                ws.Cells[nTotalRow, nColumn + 1].Formula = $"={CadEditorHelper.DecToAlphabet(nColumn)}{nCurRow}/{CadEditorHelper.DecToAlphabet(nColumn - 2)}{nCurRow}"; //D
                ws.Cells[nTotalRow, nColumn + 1].Style.Numberformat.Format = "0.0%";
                ws.Cells[nTotalRow, nColumn + 2].Formula = $"={CadEditorHelper.DecToAlphabet(nColumn + 1)}{nCurRow}/{CadEditorHelper.DecToAlphabet(nColumn - 2)}{nCurRow}"; //E
                ws.Cells[nTotalRow, nColumn + 2].Style.Numberformat.Format = "0.0%";
                ws.Cells[nTotalRow, nColumn + 3].Formula = $"={CadEditorHelper.DecToAlphabet(nColumn + 2)}{nCurRow}/{CadEditorHelper.DecToAlphabet(nColumn - 2)}{nCurRow}"; //F
                ws.Cells[nTotalRow, nColumn + 3].Style.Numberformat.Format = "0.0%";
                //ws.Cells[nTotalRow, nColumn + 4].Formula = $"={CadEditorHelper.DecToAlphabet(nColumn + 3)}{nCurRow}/{CadEditorHelper.DecToAlphabet(nColumn - 2)}{nCurRow}"; //G
                //ws.Cells[nTotalRow, nColumn + 4].Style.Numberformat.Format = "0.0%";
                //ws.Cells[nTotalRow, nColumn + 5].Formula = $"={CadEditorHelper.DecToAlphabet(nColumn + 4)}{nCurRow}/{CadEditorHelper.DecToAlphabet(nColumn + 3)}{nCurRow}"; //H
                //ws.Cells[nTotalRow, nColumn + 5].Style.Numberformat.Format = "0.0%";

                ws.View.FreezePanes(2, 1);
                maxRow = nCurRow;
                using (var range = ws.Cells[$"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}{maxRow + 1}"]) //row 10까지만 정렬 시간 save
                {
                    range.Style.Font.Name = "Microsoft YaHei";
                    range.AutoFitColumns();
                }

                ExcelFormattingHelper.SetBoarderLineTable(ws, $"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}{maxRow + 1}");
                ExcelFormattingHelper.SetBoldAndSetBackColor(ws, $"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}1", System.Drawing.Color.LightSkyBlue);

                Logger.Info($"[Excel] Summary Sheet 쓰기 완료! within {sw.Elapsed.Milliseconds} msec");
                sw.Restart();

                #endregion
                #region 설계사 요청대로 정리한 Sheet
                ws = package.Workbook.Worksheets.Add("출도검토(出图检讨)");

                maxCol = 0; maxRow = 0;
                nColumn = 1;
                // 헤더 작성
                ws.Cells[nHeaderRow, nColumn++].Value = "Floor";
                ws.Cells[nHeaderRow, nColumn++].Value = "Code(计划)";
                ws.Cells[nHeaderRow, nColumn++].Value = "EQP ID(计划)";
                ws.Cells[nHeaderRow, nColumn++].Value = "WK(计划)";
                ws.Cells[nHeaderRow, nColumn++].Value = "Type"; //5
                ws.Cells[nHeaderRow, nColumn++].Value = "Invest";
                ws.Cells[nHeaderRow, nColumn++].Value = $"Object Data(5D) at {context.Floor}";
                ws.Cells[nHeaderRow, nColumn++].Value = "UT(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "UT Group(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "POC(5D)"; //10
                ws.Cells[nHeaderRow, nColumn++].Value = "POC LINK(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "SLPM(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "Nozzle(AFC)";
                ws.Cells[nHeaderRow, nColumn++].Value = "SLPM(AFC)";
                ws.Cells[nHeaderRow, nColumn++].Value = "AFC Error";//15
                ws.Cells[nHeaderRow, nColumn++].Value = "AFC FileName";
                ws.Cells[nHeaderRow, nColumn++].Value = "L.Number(AFC)";
                ws.Cells[nHeaderRow, nColumn++].Value = "Nozzle No(AFC)";
                ws.Cells[nHeaderRow, nColumn++].Value = "Size(AFC)";
                ws.Cells[nHeaderRow, nColumn++].Value = "Code(AFC)";//20
                ws.Cells[nHeaderRow, nColumn++].Value = "BDI(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "Link(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "C.Tag(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "拆除(철거)";
                ws.Cells[nHeaderRow, nColumn++].Value = "Data Error";//25
                ws.Cells[nHeaderRow, nColumn++].Value = "Reason";
                ws.Cells[nHeaderRow, nColumn++].Value = "5D反映对象";
                ws.Cells[nHeaderRow, nColumn++].Value = "5D反映日期";
                ws.Cells[nHeaderRow, nColumn++].Value = "5D反映ID";
                ws.Cells[nHeaderRow, nColumn++].Value = "BIM ID"; //30
                ws.Cells[nHeaderRow, nColumn++].Value = "BIM Filename";
                ws.Cells[nHeaderRow, nColumn++].Value = "H/U验收委托日期";
                ws.Cells[nHeaderRow, nColumn++].Value = "H/U验收完成日期";
                ws.Cells[nHeaderRow, nColumn++].Value = "后反应验收委托日期";
                ws.Cells[nHeaderRow, nColumn++].Value = "后反应验收完成日期"; //35
                ws.Cells[nHeaderRow, nColumn].Value = "多余指定";

                maxCol = nColumn;

                Logger.Info(
                    $"[출도검토] === 시트 데이터 파이프라인 시작 === Project={context.Project}, Floor={context.Floor}, " +
                    $"Targets={context.Targets?.Count ?? 0}, EqpPocs={context.EqpPocs?.Count ?? 0}, fileList={fileList.Count}");

                // Step1: AFC DWG 중 출도대상(isTarget) 노즐이 있는 파일만
                var targetList = fileList.Where(f => f.MapInfoList.Any(m => m.isTarget == true)).ToList();
                Logger.Info(
                    $"[출도검토][Step1] 출도대상 CAD 파일 — 전체={fileList.Count} EA, isTarget 포함={targetList.Count} EA");

                if (targetList.Count == 0 && fileList.Count > 0)
                {
                    int totalMaps = fileList.Sum(f => f.MapInfoList?.Count ?? 0);
                    Logger.Warning(
                        $"[출도검토][Step1] isTarget=true MapInfo 0건 — CadFrmMapper 매칭 실패 가능. " +
                        $"전체 MapInfo={totalMaps} EA. target.xlsx ConstructionCode ↔ CAD AFC_BDI/FRM_BDI 확인.");
                }

                var mappList = new List<AFCnFRMMapInfo>();
                var pocList = new List<FRM_OBJECT_LAYOUT_POC_DATA>();
                var deleteCodelist = new List<string>();
                var nozList = new List<FRMDBNozzleInfo>();

                foreach (var file in targetList)
                {
                    int fileTargetCount = file.MapInfoList.Count(m => m.isTarget);
                    mappList.AddRange(file.MapInfoList.Where(m => m.isTarget == true).ToList());
                    nozList.AddRange(file.FRMNozzleList);
                    Logger.Info(
                        $"[출도검토][Step2] 파일={file.FileName}, isTarget Map={fileTargetCount} EA, FRM노즐={file.FRMNozzleList?.Count ?? 0} EA");
                }

                Logger.Info($"[출도검토][Step2] mappList 합계={mappList.Count} EA");
                if (mappList.Count > 0)
                {
                    var bdiSample = mappList
                        .Where(m => m.cad != null)
                        .Select(m => $"AFC={m.cad.AFC_BDI}|FRM={m.cad.FRM_BDI}")
                        .Distinct()
                        .Take(15);
                    Logger.Info($"[출도검토][Step2] CAD BDI 샘플(15): {string.Join("; ", bdiSample)}");
                }

                pocList = context.EqpPocs.Where(poc => context.Targets.Any(t =>
                    ConstructionCodeMatcher.Matches(poc.CONSTRUCTIONCODE, t.ConstructionCode))).ToList();
                deleteCodelist = context.EqpCodes.Where(code => StringHelper.IsStringContains(code.CONSTRUCTIONCODE, "delete")).Select(n => n.TAG).Distinct().ToList();

                Logger.Info(
                    $"[출도검토][Step3] POC 필터 — EqpPocs={context.EqpPocs?.Count ?? 0} → pocList={pocList.Count} EA");

                var afcDataStartColumnIndex = 0;
                var afcDataStartRowIndex = 0;

                var codeDataStartColumnIndex = 0;
                var codeDataStartRowIndex = 0;

                //var huRelatedStartColumnIndex = 0;

                var list = context.Targets.Where(f => FloorResolver.IsSameProject(context.Project, f.Project)).OrderBy(t => t.Sequence).ToList();

                int skipProjectMismatch = context.Targets.Count - list.Count;
                int skipNoAfcMatch = 0;
                int skipNo5dPoc = 0;
                int rowsWritten = 0;

                Logger.Info(
                    $"[출도검토][Step4] target.xlsx 프로젝트 필터 — " +
                    $"전체 Targets={context.Targets.Count}, IsSameProject({context.Project})={list.Count}, 제외={skipProjectMismatch}");

                if (list.Count == 0 && context.Targets.Count > 0)
                {
                    var projectSample = context.Targets
                        .Select(t => t.Project)
                        .Where(p => !string.IsNullOrWhiteSpace(p))
                        .Distinct()
                        .Take(10);
                    Logger.Warning(
                        $"[출도검토][Step4] 프로젝트 매칭 0건 — 명령 Project='{context.Project}', " +
                        $"target.xlsx Project 샘플: {string.Join(", ", projectSample)}");
                }

                nCurRowIndex = 2;
                foreach (var target in list)
                {
                    string cleanTargetCode = ConstructionCodeMatcher.Normalize(target.ConstructionCode);

                    // AFC에 없는 코드는 제외 (셀 쓰기 전에 선행 검사)
                    if (!mappList.Any(m => m.cad != null && ConstructionCodeMatcher.MatchesBlock(m.cad, target.ConstructionCode)))
                    {
                        skipNoAfcMatch++;
                        Logger.Warning(
                            $"[출도검토][Skip:AFC] ConstructionCode={target.ConstructionCode} (norm={cleanTargetCode}) — " +
                            $"mappList에 일치 BDI 없음 (mappList={mappList.Count})");
                        continue;
                    }

                    //index 초기화
                    nColumn = 1;

                    codeDataStartColumnIndex = nColumn;
                    codeDataStartRowIndex = nCurRowIndex;

                    double pocSLPM = -1, nozSLPM = -1;

                    var cadFloor = context.Floor;
                    ws.Cells[nCurRowIndex, nColumn++].Value = cadFloor; //"Floor(AFC)";
                    ws.Cells[nCurRowIndex, nColumn++].Value = target.ConstructionCode; //"Code(AFC)";
                    ws.Cells[nCurRowIndex, nColumn++].Value = target.EQPID; //"EQP ID";
                    ws.Cells[nCurRowIndex, nColumn++].Value = target.Sequence; //"WK";
                    ws.Cells[nCurRowIndex, nColumn++].Value = target.WorkType; //"Type";
                    ws.Cells[nCurRowIndex, nColumn++].Value = target.Investment; //"Invest";

                    //Logger.Info($"======[New Excel] CODE 데이터 쓰기 시작 대상: {target.ConstructionCode}");

                    //같은 코드와 층을 가진 poc 데이터 묶음
                    var codeFloorMatchedPocs = pocList.Where(p => !StringHelper.IsStringContains(p.CONSTRUCTIONCODE, "delete")
                                                && !string.IsNullOrEmpty(p.UT)
                                                && ConstructionCodeMatcher.Matches(p.CONSTRUCTIONCODE, target.ConstructionCode)
                                                && FloorResolver.IsFloorInContext(cadFloor, p.FLOOR)
                                                && !StringHelper.IsStringContains(p.POC_NAME, "3rd")
                                                && !StringHelper.IsStringContains(p.POC_NAME, "Maker")
                                                && !StringHelper.IsStringContains(p.POC_NAME, "미사용")
                                                && !StringHelper.IsStringContains(p.POC_NAME, "未使用"))
                                                .ToList();

                    var eqpInfo = string.Empty;
                    if (codeFloorMatchedPocs.Count == 0)
                    {
                        skipNo5dPoc++;
                        var afcFile = mappList
                            .Where(m => m.cad != null && ConstructionCodeMatcher.MatchesBlock(m.cad, target.ConstructionCode))
                            .Select(m => m.CADFileName)
                            .FirstOrDefault();
                        Logger.Warning(
                            $"[출도검토][Skip:5D] ConstructionCode={target.ConstructionCode}, Floor={cadFloor} — " +
                            $"5D POC+Floor 매칭 0건 (pocList={pocList.Count})");
                        ws.Cells[nCurRowIndex, nColumn++].Value = $"NO DATA IN 5D ({context.Floor}) BUT IN AFC! {afcFile}";
                        nCurRowIndex++;
                        continue;
                    }
                    else
                    {
                        bool isFirst = true;
                        foreach (var name in codeFloorMatchedPocs.Select(s => s.OBJECT_NAME).Distinct().ToList())
                        {
                            var eqpData = codeFloorMatchedPocs.Find(c => c.OBJECT_NAME.Equals(name));
                            if (isFirst)
                            {
                                eqpInfo = $"{name}_{eqpData.SUBDIV1_NAME}_{eqpData.SUBDIV2_NAME}";
                                isFirst = false;
                            }
                            else
                                eqpInfo += $"\r\n{name}_{eqpData.SUBDIV1_NAME}_{eqpData.SUBDIV2_NAME}";
                        }

                        ws.Cells[nCurRowIndex, nColumn++].Value = eqpInfo; //"Object Data(5D)";
                    }

                    int afcMatchCount = mappList.Count(m => m.cad != null && ConstructionCodeMatcher.MatchesBlock(m.cad, target.ConstructionCode));
                    Logger.Info(
                        $"[출도검토][Write] Code={target.ConstructionCode}, POC={codeFloorMatchedPocs.Count}, AFC노즐={afcMatchCount}, " +
                        $"Floor={cadFloor}, EQPID={target.EQPID}");

                    //설비 POC UT별 분기
                    var utDataStartColumnIndex = nColumn;
                    var utDataStartRowIndex = nCurRowIndex;
                    //Logger.Info($"[New Excel] UT 데이터 쓰기 시작 전 index 점검: @Cells[{utDataStartRowIndex},{utDataStartColumnIndex}]");
                    foreach (var utName in codeFloorMatchedPocs.OrderBy(p => p.UT_GROUP).Select(poc => poc.UT).Distinct().ToList())
                    {
                        //Logger.Info($"[New Excel] UT 데이터 쓰기 시작 대상: {utName} @Cells[{nCurRowIndex},{nColumn}]");

                        nColumn = utDataStartColumnIndex;
                        ws.Cells[nCurRowIndex, nColumn++].Value = utName; //"UT(5D)";
                        ws.Cells[nCurRowIndex, nColumn++].Value = codeFloorMatchedPocs.FirstOrDefault(poc => poc.UT.Equals(utName)).UT_GROUP; //"UT Group(5D)";

                        var utMatchedPocs = codeFloorMatchedPocs.Where(c => MappingHelper.IsMappingUT(utName, c.UT)).ToList();
                        var poc_summary = utMatchedPocs
                            .GroupBy(p => p.POC_NAME)
                            .Select(g => new
                            {
                                Name = g.Key,
                                Count = g.Count()
                            })
                            .OrderBy(x => x.Name);
                        ws.Cells[nCurRowIndex, nColumn++].Value = string.Join(",\r\n", poc_summary.Select(x => $"{x.Name} x {x.Count}")); //"POC(5D)";
                        var poc_summary2 = utMatchedPocs
                            .GroupBy(p => p.USEYN)
                            .Select(g => new
                            {
                                USEYN = g.Key,
                                Count = g.Count()
                            })
                            .OrderBy(x => x.USEYN);
                        ws.Cells[nCurRowIndex, nColumn++].Value = string.Join(",\r\n", poc_summary2.Select(x => $"{x.USEYN} x {x.Count}"));  //"POC USE(5D)";

                        //slpm
                        pocSLPM = utMatchedPocs.Sum(a => SlpmCalculator.GetSLPMFromPOC(a.UT, a.POC_SIZE));
                        ws.Cells[nCurRowIndex, nColumn++].Value = pocSLPM; //SLPM

                        var sameUTcadDatas = mappList.Where(m =>
                            m.cad != null
                            && MappingHelper.IsMappingUT(m.cad.UT, utName)
                            && ConstructionCodeMatcher.MatchesBlock(m.cad, target.ConstructionCode)).ToList();
                        //Logger.Info($"[New Excel] CAD 내 동일 UT 노즐 수: {utName} {sameUTcadDatas.Count} EA  @Cells[{nCurRowIndex},{nColumn}]");
                        if (sameUTcadDatas != null && sameUTcadDatas.Count > 0)
                        {
                            var afc_summary = sameUTcadDatas
                                .GroupBy(n => new { n.cad.SizeInch, n.cad.UT })
                                .Select(g => new
                                {
                                    Key = g.Key,
                                    Count = g.Count()
                                })
                                .OrderBy(x => x.Key.SizeInch)
                                .ThenBy(x => x.Key.UT);

                            ws.Cells[nCurRowIndex, nColumn++].Value = string.Join(",\r\n", afc_summary.Select(x => $"{x.Key.SizeInch}_{x.Key.UT} x {x.Count}"));//"Nozzle(AFC)";

                            //Logger.Info($"[New Excel] Nozzle AFC 카운트 {utName} {ws.Cells[nCurRowIndex, nColumn - 1].Value.ToString()}  @Cells[{nCurRowIndex},{nColumn}]");

                            //slpm + flow error 판단
                            nozSLPM = sameUTcadDatas.Sum(n => SlpmCalculator.GetSLPMFromPOC(n.cad.UT, n.cad.Size));
                            ws.Cells[nCurRowIndex, nColumn++].Value = $"{utName}:{nozSLPM}"; //SLPM(AFC)

                            //Logger.Info($"[Excel] SLMP 오류 판단! {map.cad.UT} 설비요구값:{pocSLPM} vs 지정노즐깂:{nozSLPM}");
                            var flowError = "-";
                            if ((pocSLPM - (nozSLPM * 1.2)) > 0) flowError = "유량流量NG";
                            ws.Cells[nCurRowIndex, nColumn++].Value = flowError; //"AFC Error";

                            //열, 행 병합 전에 미리 index 저장
                            afcDataStartColumnIndex = nColumn;
                            afcDataStartRowIndex = nCurRowIndex;
                            foreach (var afcdata in sameUTcadDatas.OrderBy(c => c.cad.UT).ThenBy(c => c.cad.UT).ThenBy(c => c.cad.LN).ThenBy(c => c.cad.NO).ToList())
                            {
                                nColumn = afcDataStartColumnIndex;
                                ws.Cells[nCurRowIndex, nColumn++].Value = $"{afcdata.CADFileName}"; //AFC 파일이름
                                ws.Cells[nCurRowIndex, nColumn++].Value = $"{afcdata.cad.LN}"; //"Lateral(AFC)";
                                ws.Cells[nCurRowIndex, nColumn++].Value = $"{afcdata.cad.NO}"; //"Nozzle No(AFC)";
                                ws.Cells[nCurRowIndex, nColumn++].Value = $"{afcdata.cad.Size}"; //"Size(AFC)";
                                ws.Cells[nCurRowIndex, nColumn++].Value = $"{afcdata.cad.AFC_BDI}"; //"Size(AFC)";

                                //Logger.Info($"[New Excel] AFC 데이터 기록 {utName} {afcdata.cad.LN} {afcdata.cad.NO} {afcdata.cad.Size} @Cells[{nCurRowIndex},{nColumn}]");                                

                                //nozList : 출도설비 대상이 BDI로 있는 frm 노즐 데이터 종합
                                var frm_nozzle = nozList
                                    .Where(n => (StringHelper.IsStringContains(afcdata.cad.LN, n.LATERALNUMBER) || StringHelper.IsStringContains(n.LATERALNUMBER, afcdata.cad.LN)))
                                    .FirstOrDefault(n => n.NOZZLE_NUM == afcdata.cad.NO);

                                //증설의 경우 데이터가 없을 수 있음
                                if (frm_nozzle != null && frm_nozzle != default(FRMDBNozzleInfo))
                                {
                                    var isDeletedCodeInNozzleCTag = deleteCodelist.Any(code => StringHelper.IsStringContains(code, frm_nozzle.CONNECTIONTAG));
                                    var delEqpText = isDeletedCodeInNozzleCTag ? "拆除" : "非拆除";
                                    if (string.IsNullOrEmpty(frm_nozzle.CONNECTIONTAG) || frm_nozzle.CONNECTIONTAG == "-") delEqpText = "-";

                                    ws.Cells[nCurRowIndex, nColumn++].Value = $"{frm_nozzle.BIMDESIGNINFO}";    //"BDI(5D)";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = $"{frm_nozzle.LINK}";             //"Link(5D)";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = $"{frm_nozzle.CONNECTIONTAG}";    //"C.Tag(5D)";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = delEqpText;

                                    //노즐에 입력된 BDI가 철거설비 delete 표기가 있는 경우 data 체크에서 제외한다 (데이터 오류가 있어도 무시한다)
                                    if (!isDeletedCodeInNozzleCTag && MappingHelper.GetDataErrorReason(afcdata, frm_nozzle, target, out string reason))
                                    {
                                        ws.Cells[nCurRowIndex, nColumn++].Value = "NG"; //"Data Error";
                                        ws.Cells[nCurRowIndex, nColumn++].Value = reason; //"Reason";

                                        var afcError = ws.Cells[afcDataStartRowIndex, 15].Value.ToString();
                                        if (StringHelper.IsStringContains(reason, "C.TAG NG!") && !StringHelper.IsStringContains(afcError, "지정指定NG")) //중복제거
                                        {
                                            if (afcError == "-")
                                                ws.Cells[afcDataStartRowIndex, 15].Value = $"지정指定NG";
                                            else
                                                ws.Cells[afcDataStartRowIndex, 15].Value += $"\r\n지정指定NG";
                                        }
                                    }
                                    else
                                    {
                                        ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"Data Error";
                                        ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"Reason";
                                    }

                                    var isUpdate = false;
                                    if (!StringHelper.IsStringContains(afcdata.cad.FRM_BDI, frm_nozzle.BIMDESIGNINFO)) isUpdate = true;
                                    ws.Cells[nCurRowIndex, nColumn++].Value = isUpdate ? "O" : "-"; //"5D Update";

                                    //5D반영 관련 데이터 취합
                                    //JBAMM에서 5D 데이터를 가져온다 매핑키는 nozzle
                                    var jbamData = context.JbammNozzles.FirstOrDefault(j => j.s5did == frm_nozzle.COMPONENT_BIMID || j.id == frm_nozzle.COMPONENT_BIMID);
                                    if (jbamData != null && jbamData != default(JBAMM_NOZ_RAW_DATA))
                                    {
                                        ws.Cells[nCurRowIndex, nColumn++].Value = jbamData.UdpateTime;    // "5D反映日期";
                                        ws.Cells[nCurRowIndex, nColumn++].Value = jbamData.s5did;         // "5D反映ID";
                                        ws.Cells[nCurRowIndex, nColumn++].Value = jbamData.id;            // "BIM ID";
                                        ws.Cells[nCurRowIndex, nColumn++].Value = jbamData.fileKey;       // "BIM Filename";
                                    }
                                    else
                                    {
                                        //없는 경우 frm에서 끌어온 데이터 활용
                                        ws.Cells[nCurRowIndex, nColumn++].Value = frm_nozzle.OPTIME; // "5D反映日期";
                                        ws.Cells[nCurRowIndex, nColumn++].Value = frm_nozzle.IDX; // "5D反映ID";
                                        ws.Cells[nCurRowIndex, nColumn++].Value = frm_nozzle.COMPONENT_BIMID; // "BIM ID";
                                        ws.Cells[nCurRowIndex, nColumn++].Value =
                                            string.IsNullOrWhiteSpace(frm_nozzle.BIM_GROUP_NAME)
                                                ? "-"
                                                : frm_nozzle.BIM_GROUP_NAME; // "BIM Filename";
                                    }
                                }
                                else
                                {
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "증설(增设)";//"BDI(5D)";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "-";  //"Link(5D)";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "-";  //"C.Tag(5D)";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "-";  //철거
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "-";  //"Data Error";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "";   //"Reason";
                                    ws.Cells[nCurRowIndex, nColumn].Value = "O";    //"5D Update";
                                    //5D반영 관련 데이터 취합
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "-"; // "5D反映日期";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "-"; // "5D反映ID";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "-"; // "BIM ID";
                                    ws.Cells[nCurRowIndex, nColumn++].Value = "-"; // "BIM Filename";
                                }

                                if (nCurRowIndex < afcDataStartRowIndex + sameUTcadDatas.Count - 1)
                                {
                                    //Logger.Info($"[New Excel] nozzle 기록까지 완료 후 행 증가 {utName} @Cells[{nCurRowIndex}->{nCurRowIndex+1},{nColumn}]");
                                    nCurRowIndex++; //다음 cad 데이터로
                                }

                            }//foreach (var afcdata in sameUTcadDatas)                            

                            //afc-frm 상세 데이터 row에 한줄씩 다 쓴 뒤 그 앞쪽 데이터는 병합이 필요하다
                            //ut(5D) ~ Flow Error 까지 6개 열
                            //Logger.Info($"[New Excel] afc data 기록 완료 후 병합 진행 {utName} from [{afcDataStartRowIndex},{utDataStartColumnIndex}] ~ [{nCurRowIndex},{afcDataStartColumnIndex}]");
                            if (afcDataStartRowIndex <= nCurRowIndex)
                            {
                                //25.04.23 유방방 요구로 병합 전에 데이터를 쓴다.
                                var firstRowValues = ws.Cells[afcDataStartRowIndex, utDataStartColumnIndex, afcDataStartRowIndex, afcDataStartColumnIndex]
                                                     .Select(c => c.Value)
                                                     .ToArray();
                                for (int row = afcDataStartRowIndex; row <= nCurRowIndex; row++)
                                    for (int col = utDataStartColumnIndex; col <= afcDataStartColumnIndex; col++)
                                        ws.Cells[row, col].Value = firstRowValues[col - utDataStartColumnIndex];

                                //for (int colIndex = utDataStartColumnIndex; colIndex < afcDataStartColumnIndex; colIndex++)
                                //{
                                //    //예외처리
                                //    if (afcDataStartRowIndex > nCurRowIndex)
                                //    {
                                //        Logger.Info($"!!!!! 엑셀 셀 병합 오류 시작 row :{afcDataStartRowIndex} end row: {nCurRowIndex} why? ");
                                //        break;
                                //    }
                                //    else
                                //    {
                                //        ws.Cells[afcDataStartRowIndex, colIndex, nCurRowIndex, colIndex].Merge = true;
                                //        var cell = ws.Cells[utDataStartRowIndex, colIndex];
                                //        cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                                //        cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                                //    }
                                //}
                            }
                        }
                        else //poc - afc 매핑이 없어 누락된 ut case
                        {
                            //Logger.Info($"[New Excel] 현재 로드된 AFC에 없는 UT 처리: {utName} @Cells[{nCurRowIndex},{nColumn}]");

                            ws.Cells[nCurRowIndex, 15].Value = "누락遗落NG"; //"AFC Error";
                        }

                        //Logger.Info($"[New Excel] UT 처리 완료 후 행 증가 {utName} @Cells[{nCurRowIndex}->{nCurRowIndex + 1},{nColumn}]");
                        nCurRowIndex++; //다음 ut로

                    }//foreach (var utName in codeFloorMatchedPocs.Select(poc => poc.UT).Distinct().ToList()) 

                    var huRelatedStartColumnIndex = 32;
                    nColumn = huRelatedStartColumnIndex;
                    var huRelatedEndColumnIndex = huRelatedStartColumnIndex + 4;
                    //Logger.Info($"hu 결과 쓰는 곳 : @Cells 시작 컬럼:{huRelatedStartColumnIndex} ~ end 컬럼:{huRelatedEndColumnIndex}");
                    var huResult = context.ModelingResults.FirstOrDefault(h => (h.EQPID == target.EQPID) && (h.HUorFU == "훅업"));
                    if (huResult != null && huResult != default(MODELING_RESULT_DATA))
                    {
                        //훅업 DB에서 데이터 추출
                        ws.Cells[codeDataStartRowIndex, nColumn++].Value = huResult.LastRequestDate;
                        ws.Cells[codeDataStartRowIndex, nColumn++].Value = huResult.LastInspectDate;
                    }
                    else
                    {
                        ws.Cells[codeDataStartRowIndex, nColumn++].Value = "-";
                        ws.Cells[codeDataStartRowIndex, nColumn++].Value = "-";
                    }
                    var fuResult = context.ModelingResults.FirstOrDefault(h => (h.EQPID == target.EQPID) && (h.HUorFU == "후반영"));
                    if (fuResult != null && fuResult != default(MODELING_RESULT_DATA))
                    {
                        //훅업 DB에서 데이터 추출
                        ws.Cells[codeDataStartRowIndex, nColumn++].Value = fuResult.LastRequestDate;
                        ws.Cells[codeDataStartRowIndex, nColumn++].Value = fuResult.LastInspectDate;
                    }
                    else
                    {
                        ws.Cells[codeDataStartRowIndex, nColumn++].Value = "-";
                        ws.Cells[codeDataStartRowIndex, nColumn++].Value = "-";
                    }
                    ws.Cells[codeDataStartRowIndex, nColumn].Value = "-";

                    //code ~ objectdata까지
                    //Logger.Info($"====== [New Excel] code 기록 완료 후 병합 진행 {target.ConstructionCode} from [{codeDataStartRowIndex},{codeDataStartColumnIndex}] ~ [{nCurRowIndex - 1},{utDataStartColumnIndex}]");
                    if (codeDataStartRowIndex <= nCurRowIndex - 1)
                    {
                        //Logger.Info($"code ~ objectdata까지 {codeDataStartRowIndex} <= {nCurRowIndex - 1}");

                        //25.04.23 유방방 요구로 병합 전에 데이터를 쓴다.
                        var firstRowValues = ws.Cells[codeDataStartRowIndex, codeDataStartColumnIndex, codeDataStartRowIndex, utDataStartColumnIndex - 1]
                                             .Select(c => c.Value)
                                             .ToArray();

                        //for (int i = 0; i < firstRowValues.Length; i++)
                        //    Logger.Info($"  firstRowValues{i}:{firstRowValues[i]}");

                        for (int row = codeDataStartRowIndex; row <= nCurRowIndex - 1; row++)
                        {
                            //Logger.Info($"  ROW 범위체크 {codeDataStartRowIndex} <= {nCurRowIndex - 1} : {row}");
                            for (int col = codeDataStartColumnIndex; col < utDataStartColumnIndex; col++)
                            {
                                //Logger.Info($"  COL 범위체크 {codeDataStartColumnIndex} <= {utDataStartColumnIndex} : {col} <<< {firstRowValues[col - codeDataStartColumnIndex]}");
                                ws.Cells[row, col].Value = firstRowValues[col - codeDataStartColumnIndex];
                            }
                        }

                        //for (int colIndex = codeDataStartColumnIndex; colIndex < utDataStartColumnIndex; colIndex++)
                        //{
                        //    //예외처리
                        //    if (codeDataStartRowIndex > nCurRowIndex - 1)
                        //    {
                        //        Logger.Info($"!!!!! 엑셀 셀 병합 오류 시작 row :{codeDataStartRowIndex} end row: {nCurRowIndex - 1} why? ");
                        //        break;
                        //    }
                        //    else
                        //    {
                        //        ws.Cells[codeDataStartRowIndex, colIndex, nCurRowIndex - 1, colIndex].Merge = true;
                        //        var cell = ws.Cells[codeDataStartRowIndex, colIndex];
                        //        cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                        //        cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        //    }
                        //}
                    }

                    //훅업 쪽 결과 데이터 병합
                    //Logger.Info($"====== [New Excel] 훅업 기록 완료 후 병합 진행 {target.ConstructionCode} from [{codeDataStartRowIndex},{huRelatedStartColumnIndex}] ~ [{nCurRowIndex - 1},{huRelatedEndColumnIndex}]");
                    if (codeDataStartRowIndex <= nCurRowIndex - 1)
                    {
                        //Logger.Info($"훅업 쪽 결과 데이터 병합 {codeDataStartRowIndex} <= {nCurRowIndex - 1}");

                        //25.04.23 유방방 요구로 병합 전에 데이터를 쓴다.
                        var firstRowValues = ws.Cells[codeDataStartRowIndex, huRelatedStartColumnIndex, codeDataStartRowIndex, huRelatedEndColumnIndex]
                                             .Select(c => c.Value)
                                             .ToArray();

                        //for (int i = 0; i < firstRowValues.Length; i++)
                        //    Logger.Info($"  firstRowValues{i}:{firstRowValues[i]}");

                        for (int row = codeDataStartRowIndex; row <= nCurRowIndex - 1; row++)
                        {
                            //Logger.Info($"  ROW 범위체크 {codeDataStartRowIndex} <= {nCurRowIndex - 1} : {row}");
                            for (int col = huRelatedStartColumnIndex; col <= huRelatedEndColumnIndex; col++)
                            {
                                //Logger.Info($"  COL 범위체크 {huRelatedStartColumnIndex} <= {huRelatedEndColumnIndex} : {col} <<< {firstRowValues[col - huRelatedStartColumnIndex]}");
                                ws.Cells[row, col].Value = firstRowValues[col - huRelatedStartColumnIndex];
                            }
                        }

                        //for (int colIndex = huRelatedStartColumnIndex; colIndex < huRelatedEndColumnIndex; colIndex++)
                        //{
                        //    //예외처리
                        //    if (codeDataStartColumnIndex > nCurRowIndex - 1)
                        //    {
                        //        Logger.Info($"!!!!! 엑셀 셀 병합 오류 시작 row :{codeDataStartColumnIndex} end row: {nCurRowIndex - 1} why? ");
                        //        break;
                        //    }
                        //    else
                        //    {
                        //        ws.Cells[codeDataStartRowIndex, colIndex, nCurRowIndex - 1, colIndex].Merge = true;
                        //        var cell = ws.Cells[codeDataStartRowIndex, colIndex];
                        //        cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                        //        cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        //    }
                        //}
                    }
                }

                maxRow = nCurRowIndex - 1;
                rowsWritten = Math.Max(0, maxRow - 1);
                Logger.Info(
                    $"[출도검토] === 시트 완료 === 데이터행 maxRow={maxRow}, rowsWritten={rowsWritten}, " +
                    $"Skip[AFC없음]={skipNoAfcMatch}, Skip[5D POC없음]={skipNo5dPoc}, " +
                    $"Skip[프로젝트불일치]={skipProjectMismatch}");

                if (maxRow < 2)
                {
                    Logger.Warning(
                        "[출도검토] 데이터 행 0건 — LogMK에서 [출도검토] 태그로 Step1~4 및 Skip 사유를 확인하세요. " +
                        "흔한 원인: isTarget=0, IsSameProject 불일치, AFC BDI↔ConstructionCode 불일치, Floor↔5D POC 층 불일치.");
                }

                var _range = $"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}{maxRow}";
                ExcelFormattingHelper.SetBoarderLineTable(ws, _range);
                ExcelFormattingHelper.SetBoldAndSetBackColor(ws, $"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}1", System.Drawing.Color.LightSkyBlue);

                ExcelFormattingHelper.MergeExcelCellsWithGrouping(ws);

                ws.Column(7).Style.WrapText = true; // 오브젝트이름 엔터키 적용
                ws.Column(10).Style.WrapText = true; // poc (5D) 열에 엔터키 적용
                ws.Column(13).Style.WrapText = true; // "Nozzle(AFC)"; 열에 엔터키 적용
                ws.Column(15).Style.WrapText = true; // "AFC ERROR"; 열에 엔터키 적용

                ws.View.FreezePanes(2, 1);
                using (var range = ws.Cells[_range])
                {
                    range.Style.Font.Size = 10;
                    range.Style.Font.Name = "Microsoft YaHei";
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                    range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                    range.AutoFitColumns();
                }

                ws.Column(2).Width = 12; //"Code(5D)";
                ws.Column(3).Width = 12; //"EQP ID(5D)";
                ws.Column(6).Width = 15; //"Invest";
                ws.Column(7).Width = 85; //Object Data(5D)
                ws.Column(9).Width = 22; //UT Group
                ws.Column(10).Width = 20; // poc (5D) 열에 엔터키 적용
                ws.Column(13).Width = 15; //"Nozzle No(AFC)";
                ws.Column(15).Width = 15; //"Nozzle No(AFC)";

                // 처리할 열 목록
                int[] targetColumns = { 15, 25, 26, 27 };
                ExcelFormattingHelper.HighlightNGValues(ws, targetColumns);

                // 숨길 열 목록
                int[] columnsToHide = { 12, 14, 16 };
                ExcelFormattingHelper.HideColumns(ws, columnsToHide);

#if WORK
                //보기 좋게 정렬
                mappList = mappList.OrderBy(m => m.cad.FRM_BDI).ThenBy(m => m.cad.UT).ThenBy(m => m.cad.LN).ThenBy(m => m.cad.NO).ToList();

                Logger.Info($"[Excel] Check Count 전체 mappList : {mappList.Count} EA, pocList: {pocList.Count} EA, nozList: {nozList.Count}"); //파일 단위!!!

                //MFD79C-04 DEBUG
                //var debuglist = mappList.Where(d => StringHelper.IsStringContains(d.cad.AFC_BDI, "MFD79C-04")).ToList();
                //Logger.Info($"[DEBUG FOR MFD79C-04] MFD79C-04 갯수 몇 개? {debuglist.Count} 개");
                //foreach (var d in debuglist)
                //    Logger.Info($"[DEBUG FOR MFD79C-04] detail {d.cad.AFC_BDI} {d.cad.FRM_BDI} {d.cad.LN} {d.cad.NO} {d.cad.UT}");

                try
                {
                    nCurRowIndex = 2;
                    //bool fUtMisMathedPocExist = false;
                    foreach (var map in mappList)
                    {
                        //fUtMisMathedPocExist = false;

                        //Logger.Info($"[Excel] Start AFC BDI:{map.cad.AFC_BDI}, FRM BDI:{map.cad.FRM_BDI}");

                        //index 초기화
                        nColumn = 1;

                        double pocSLPM = -1, nozSLPM = -1;

                        var cadFloor = context.Floor;
                        ws.Cells[nCurRowIndex, nColumn++].Value = cadFloor; //"Floor(AFC)";
                        ws.Cells[nCurRowIndex, nColumn++].Value = map.cad.FRM_BDI; //"Code(AFC)";

                        var targetInfo = context.Targets.Where(t => StringHelper.IsStringContains(map.cad.AFC_BDI, t.ConstructionCode)).FirstOrDefault();
                        if (targetInfo != null && targetInfo != default(TargetEQPInfo))
                        {
                            ws.Cells[nCurRowIndex, nColumn++].Value = targetInfo.EQPID; //"EQP ID";
                            ws.Cells[nCurRowIndex, nColumn++].Value = targetInfo.Sequence; //"WK";
                            ws.Cells[nCurRowIndex, nColumn++].Value = targetInfo.WorkType; //"Type";
                            ws.Cells[nCurRowIndex, nColumn++].Value = targetInfo.Investment; //"Invest";
                        }
                        else
                        {
                            targetInfo = new TargetEQPInfo();
                            targetInfo.ConstructionCode = map.cad.AFC_BDI;
                            targetInfo.EQPID = "-";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"EQP ID";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"WK";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"Type";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"Invest";
                        }

                        //같은 코드와 층을 가진 poc 데이터 묶음
                        var codeFloorMatchedPocs = pocList.Where(p => !StringHelper.IsStringContains(p.CONSTRUCTIONCODE, "delete")
                                                    && (StringHelper.IsStringContains(targetInfo.ConstructionCode, p.CONSTRUCTIONCODE) || StringHelper.IsStringContains(p.CONSTRUCTIONCODE, targetInfo.ConstructionCode))
                                                    && FloorResolver.IsSameFloor(cadFloor, p.FLOOR) 
                                                    && !StringHelper.IsStringContains(p.POC_NAME, "3rd") 
                                                    && !StringHelper.IsStringContains(p.POC_NAME, "Maker")
                                                    && !StringHelper.IsStringContains(p.POC_NAME, "미사용")
                                                    && !StringHelper.IsStringContains(p.POC_NAME, "未使用"))
                                                    .ToList();   
                        if (codeFloorMatchedPocs != null && codeFloorMatchedPocs.Count > 0)
                        {
                            //Logger.Info($"[Excel] {map.cad.AFC_BDI}-{map.cad.UT} 같은 BDI 건설코드와 같은 층을 가진 POC 묶음 : {codeFloorMatchedPocs.Count} EA");
                            var eqpInfo = string.Empty;
                            bool isFirst = true;
                            foreach (var name in codeFloorMatchedPocs.Select(s => s.OBJECT_NAME).Distinct().ToList())
                            {
                                var eqpData = codeFloorMatchedPocs.Find(c => c.OBJECT_NAME.Equals(name));
                                if (isFirst)
                                {
                                    eqpInfo += $"{name}_{eqpData.SUBDIV1_NAME}_{eqpData.SUBDIV2_NAME}";
                                    isFirst = false;
                                }
                                else
                                    eqpInfo += $"\r\n{name}_{eqpData.SUBDIV1_NAME}_{eqpData.SUBDIV2_NAME}";
                            }

                            ws.Cells[nCurRowIndex, nColumn++].Value = eqpInfo; //"Object Data(5D)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = map.cad.UT; //"UT(AFC)";

                            //debug
                            //foreach (var i in codeFloorMatchedPocs)
                            //    Logger.Info($"[debug][nfw(pre)?] {i.OBJECT_NAME} {i.POC_NAME} {i.UT}");

                            var utMatchedPocs = codeFloorMatchedPocs.Where(c => MappingHelper.IsMappingUT(map.cad.UT, c.UT)).ToList();
                            var poc_summary = utMatchedPocs
                                .GroupBy(p => p.POC_NAME)
                                .Select(g => new 
                                { 
                                    Name = g.Key, 
                                    Count = g.Count() 
                                })                                
                                .OrderBy(x => x.Name);
                            ws.Cells[nCurRowIndex, nColumn++].Value = string.Join(",\r\n", poc_summary.Select(x => $"{x.Name} x {x.Count}")); //"POC(5D)";

                            /*
                            var utMissedPocs = codeFloorMatchedPocs.Where(c => !MappingHelper.IsMappingUT(map.cad.UT, c.UT)).ToList();
                            if (utMatchedPocs != null && utMatchedPocs.Count > 0)
                            {
                                poc_summary = utMissedPocs
                                    .GroupBy(p => p.POC_NAME)
                                    .Select(g => new
                                    {
                                        Name = g.Key,
                                        Count = g.Count()
                                    })
                                    .OrderBy(x => x.Name);
                                ws.InsertRow(nCurRowIndex + 1, 1);
                                ws.Cells[nCurRowIndex + 1, nColumn - 1].Value = string.Join(",\r\n", poc_summary.Select(x => $"{x.Name} x {x.Count}")); //"POC(5D)";
                                fUtMisMathedPocExist = true;
                            }*/

                            //slpm
                            pocSLPM = utMatchedPocs.Sum(a => SlpmCalculator.GetSLPMFromPOC(a.UT, a.POC_SIZE));
                            ws.Cells[nCurRowIndex, nColumn++].Value = pocSLPM; //SLPM
                        }
                        else
                        {
                            //Logger.Info($"[Excel] {map.cad.AFC_BDI}-{map.cad.UT} 같은 BDI 건설코드와 같은 층을 가진 POC 묶음 없음!");
                            ws.Cells[nCurRowIndex, nColumn++].Value = $"No Eqp in {context.Floor}";
                            ws.Cells[nCurRowIndex, nColumn++].Value = map.cad.UT; //"UT(AFC)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-"; ; //SLPM
                        }

                        var sameUTcadDatas = mappList.Where(m => m.cad.UT.Equals(map.cad.UT) && m.cad.FRM_BDI.Equals(map.cad.FRM_BDI)).ToList();
                        if (sameUTcadDatas != null && sameUTcadDatas.Count > 0)
                        {
                            var afc_summary = sameUTcadDatas
                                .GroupBy(n => new { n.cad.SizeInch, n.cad.UT })
                                .Select(g => new
                                {
                                    Key = g.Key,
                                    Count = g.Count()
                                })
                                .OrderBy(x => x.Key.SizeInch)
                                .ThenBy(x => x.Key.UT);

                            ws.Cells[nCurRowIndex, nColumn++].Value = string.Join(",\r\n", afc_summary.Select(x => $"{x.Key.SizeInch}_{x.Key.UT} x {x.Count}")); //= $"{map.cad.UT} {sameUTcadDatas.Count} EA";//"Count(AFC)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = $"{map.cad.LN}"; //"Lateral(AFC)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = $"{map.cad.NO}"; //"Nozzle No(AFC)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = $"{map.cad.Size}"; //"Size(AFC)";

                            //slpm
                            nozSLPM = sameUTcadDatas.Sum(n => SlpmCalculator.GetSLPMFromPOC(n.cad.UT, n.cad.Size));
                            ws.Cells[nCurRowIndex, nColumn++].Value = $"{map.cad.UT}:{nozSLPM}"; //SLPM

                            //Logger.Info($"[Excel] SLMP 오류 판단! {map.cad.UT} 설비요구값:{pocSLPM} vs 지정노즐깂:{nozSLPM}");
                            var flowError = "-";
                            if ((pocSLPM - (nozSLPM * 1.2)) > 0)
                            {
                                flowError = "NG";

                                //error 데이터는 별도로 수집
                                //targetInfo + AFCnFRMMapInfo + FRM_OBJECT_LAYOUT_POC_DATA + FRMDBNozzleInfo + pocSLPM + nozSLPM

                            }
                            ws.Cells[nCurRowIndex, nColumn++].Value = flowError; //"Flow Error";
                        }
                        else
                        {
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";
                            //slpm
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //SLPM
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"Flow Error";
                        }

                        //nozList : 출도설비 대상이 BDI로 있는 frm 노즐 데이터 종합
                        var frm_nozzle = nozList
                            .Where(n => (StringHelper.IsStringContains(map.cad.LN, n.LATERALNUMBER) || StringHelper.IsStringContains(n.LATERALNUMBER, map.cad.LN)))
                            .FirstOrDefault(n => n.NOZZLE_NUM == map.cad.NO);

                        if (frm_nozzle != null && frm_nozzle != default(FRMDBNozzleInfo))
                        {
                            var isDeletedCodeInNozzleCTag = deleteCodelist.Any(code => StringHelper.IsStringContains(code, frm_nozzle.CONNECTIONTAG));

                            ws.Cells[nCurRowIndex, nColumn++].Value = $"{frm_nozzle.BIMDESIGNINFO}";    //"BDI(5D)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = $"{frm_nozzle.LINK}";             //"Link(5D)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = $"{frm_nozzle.CONNECTIONTAG}";    //"C.Tag(5D)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = isDeletedCodeInNozzleCTag ? "拆除" : "非拆除";

                            //노즐에 입력된 BDI가 철거설비 delete 표기가 있는 경우 data 체크에서 제외한다 (데이터 오류가 있어도 무시한다)
                            if (!isDeletedCodeInNozzleCTag && MappingHelper.GetDataErrorReason(map, frm_nozzle, targetInfo, out string reason))
                            {
                                ws.Cells[nCurRowIndex, nColumn++].Value = "NG"; //"Data Error";
                                ws.Cells[nCurRowIndex, nColumn++].Value = reason; //"Reason";
                            }
                            else
                            {
                                ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"Data Error";
                                ws.Cells[nCurRowIndex, nColumn++].Value = "-"; //"Reason";
                            }

                            var isUpdate = false;
                            if (!StringHelper.IsStringContains(map.cad.FRM_BDI, frm_nozzle.BIMDESIGNINFO)) isUpdate = true;
                            ws.Cells[nCurRowIndex, nColumn].Value = isUpdate ? "O" : "-"; //"5D Update";
                        }
                        else
                        {
                            ws.Cells[nCurRowIndex, nColumn++].Value = "증설(增设)";//"BDI(5D)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";  //"Link(5D)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";  //"C.Tag(5D)";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";  //철거
                            ws.Cells[nCurRowIndex, nColumn++].Value = "-";  //"Data Error";
                            ws.Cells[nCurRowIndex, nColumn++].Value = "";   //"Reason";
                            ws.Cells[nCurRowIndex, nColumn].Value = "O";    //"5D Update";
                        }

                        //row control
                        //if (fUtMisMathedPocExist)
                        //    nCurRowIndex += 2;
                        //else
                        nCurRowIndex++;
                    }

                    maxRow = nCurRowIndex - 1;
                    var _range = $"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}{maxRow}";
                    ExcelFormattingHelper.SetBoarderLineTable(ws, _range);
                    ExcelFormattingHelper.SetBoldAndSetBackColor(ws, $"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}1", System.Drawing.Color.LightSkyBlue);

                    ExcelFormattingHelper.MergeExcelCellsWithGrouping(ws); //2~7열까지만 인접값 병합 (code 값 제외)

                    ws.Column(2).Style.WrapText = true; // 오브젝트이름 엔터키 적용
                    ws.Column(7).Style.WrapText = true; // 오브젝트이름 엔터키 적용
                    ws.Column(9).Style.WrapText = true; // poc (5D) 열에 엔터키 적용
                    ws.Column(11).Style.WrapText = true; // poc (5D) 열에 엔터키 적용

                    ws.View.FreezePanes(2, 1);
                    using (var range = ws.Cells[_range]) //row 10까지만 정렬 시간 save
                    {
                        range.Style.Font.Size = 10;
                        range.Style.Font.Name = "Microsoft YaHei";
                        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                        range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                        range.AutoFitColumns();
                    }

                    ws.Column(2).Width = 25;
                    ws.Column(3).Width = 12;
                    ws.Column(7).Width = 90;
                    ws.Column(9).Width = 15;
                    ws.Column(11).Width = 15;

                    // 처리할 열 목록 (P열:16, U열:21)
                    int[] targetColumns = { 16, 21, 22, 23 };
                    ExcelFormattingHelper.HighlightNGValues(ws, targetColumns);

                    // 숨길 열 목록 (J열:10, O열:14)
                    int[] columnsToHide = { 10, 15 };
                    ExcelFormattingHelper.HideColumns(ws, columnsToHide);
                }
                catch (System.Exception e)
                {
                    Logger.Info($"[Excel] - Exception {e.Message} {e.Source} {e.StackTrace} {e.HResult}");
                }
#endif
                #endregion


                #region 철거 설비 리스트
                ws = package.Workbook.Worksheets.Add("철거계획(拆除设备)");
                maxCol = 0; maxRow = 0;
                nColumn = 1;
                // 헤더 작성
                ws.Cells[nHeaderRow, nColumn++].Value = "Project";
                ws.Cells[nHeaderRow, nColumn++].Value = "Code(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "EQP ID(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "TYPE";
                ws.Cells[nHeaderRow, nColumn].Value = "CATEGORY";
                maxCol = nColumn;

                nCurRowIndex = 2;
                foreach (var code in context.EqpCodes.Where(d => StringHelper.IsStringContains(d.CONSTRUCTIONCODE, "delete")).ToList())
                {
                    //index 초기화
                    nColumn = 1;

                    ws.Cells[nCurRowIndex, nColumn++].Value = code.PROJECT;
                    ws.Cells[nCurRowIndex, nColumn++].Value = code.CONSTRUCTIONCODE;
                    ws.Cells[nCurRowIndex, nColumn++].Value = code.TAG;
                    ws.Cells[nCurRowIndex, nColumn++].Value = code.SUBDIV1_NAME;
                    ws.Cells[nCurRowIndex, nColumn].Value = code.SUBDIV2_NAME;

                    nCurRowIndex++;
                }

                maxRow = nCurRowIndex - 1;

                ws.View.FreezePanes(2, 1);
                var rangeForDel = $"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}{maxRow}";
                ExcelFormattingHelper.SetBoarderLineTable(ws, rangeForDel);
                ExcelFormattingHelper.SetBoldAndSetBackColor(ws, $"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}1", System.Drawing.Color.LightSkyBlue);
                using (var range = ws.Cells[rangeForDel]) //row 10까지만 정렬 시간 save
                {
                    range.Style.Font.Size = 10;
                    range.Style.Font.Name = "Microsoft YaHei";
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                    range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                    range.AutoFitColumns();
                }

                #endregion

                #region 출도대상 refer
                ws = package.Workbook.Worksheets.Add("出图对象");

                maxCol = 0; maxRow = 0;
                nColumn = 1;
                // 헤더 작성
                ws.Cells[nHeaderRow, nColumn++].Value = "공정";
                ws.Cells[nHeaderRow, nColumn++].Value = "건설CODE";
                ws.Cells[nHeaderRow, nColumn++].Value = "EQPID";
                ws.Cells[nHeaderRow, nColumn++].Value = "반입일";
                ws.Cells[nHeaderRow, nColumn++].Value = "顺序";
                //ws.Cells[nHeaderRow, nColumn++].Value = "设备数量(5D)";
                ws.Cells[nHeaderRow, nColumn++].Value = "구분";
                ws.Cells[nHeaderRow, nColumn++].Value = "설비 위치";
                ws.Cells[nHeaderRow, nColumn++].Value = "BAY";
                ws.Cells[nHeaderRow, nColumn].Value = "투자";
                maxCol = nColumn;

                int nRow = 2;
                foreach (var d in context.Targets)
                {
                    nColumn = 1;

                    ws.Cells[nRow, nColumn++].Value = d.Type;
                    ws.Cells[nRow, nColumn++].Value = d.ConstructionCode;
                    ws.Cells[nRow, nColumn++].Value = d.EQPID;
                    ws.Cells[nRow, nColumn++].Value = d.LayInDate;
                    ws.Cells[nRow, nColumn++].Value = d.Sequence;
                    ws.Cells[nRow, nColumn++].Value = d.WorkType;
                    ws.Cells[nRow, nColumn++].Value = d.Project;
                    ws.Cells[nRow, nColumn++].Value = d.Bay;
                    ws.Cells[nRow++, nColumn].Value = d.Investment;
                }

                maxRow = nRow;
                ws.View.FreezePanes(2, 1);
                using (var range = ws.Cells[$"A1:{CadEditorHelper.DecToAlphabet(maxCol - 1)}{maxRow}"]) //row 10까지만 정렬 시간 save
                {
                    range.Style.Font.Name = "Microsoft YaHei";
                    range.AutoFitColumns();
                }

                Logger.Info($"[Excel] 출도대상 Data Sheet 쓰기 완료! within {sw.Elapsed.Milliseconds} msec");
                sw.Restart();
                #endregion

                // 파일 저장
                File.WriteAllBytes(filePath, package.GetAsByteArray());
                Logger.Info($"[Excel] 파일 저장 완료: {filePath}");
            }
        }
    }
}