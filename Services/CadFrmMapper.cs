using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;


namespace JExporter
{
    public class CadFrmMapper
    {
        public void Map(FileResult file, IList<TargetEQPInfo> targets)
        {
            Stopwatch sw = Stopwatch.StartNew();

            List<AFCnFRMMapInfo> mappingList = new List<AFCnFRMMapInfo>();
            int nUpdatedBDI = 0;

            string filename = file.FileName;

            foreach (var block in file.CADBlockList)
            {
                bool isTarget = targets.Any(t => ConstructionCodeMatcher.MatchesBlock(block, t.ConstructionCode));

                if (!StringHelper.IsStringContains(file.Utility, block.UT) && !StringHelper.IsStringContains(block.UT, file.Utility))
                {
                    mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "Error", block, new FRMDBNozzleInfo(), MAPPING_RESULT.UT_MISMATCHED, "CAD Wrong", isTarget, filename));
                }
                else if (!StringHelper.IsStringContains(block.LN, "main") && !file.FRMNozzleList.Any(fn => fn.LATERALNUMBER.Equals(block.LN)))
                {
                    mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "증설배관", block, new FRMDBNozzleInfo(), MAPPING_RESULT.PIPELINE_ADDED, "Correct", isTarget, filename));
                }
                else if (BdiCompareRules.IsCadBdiLengthError(block.AFC_BDI))
                {
                    // BDI length error — CAD BDI 길이 6 이상일 때만
                    mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "Error", block, new FRMDBNozzleInfo(), MAPPING_RESULT.BDI_LENGTH_ERROR, "CAD Wrong(BDI Length)", isTarget, filename));
                }
                else if (!string.IsNullOrEmpty(block.NO) && block.NO != "-" && block.NO.Length != 3)
                {
                    // NO 자리수 — '-' 는 spare 취급으로 length error 제외
                    mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "Error", block, new FRMDBNozzleInfo(), MAPPING_RESULT.BDI_LENGTH_ERROR, "CAD Wrong(NO)", isTarget, filename));
                }
                else
                {
                    if (!file.FRMNozzleList.Any(n => n.LATERALNUMBER.Equals(block.LN) && n.NOZZLE_NUM.Equals(block.NO)))
                    {
                        if (!StringHelper.IsStringContains(block.LN, "main") && !string.IsNullOrEmpty(block.NO) && block.NO != "-" && block.NO.Length == 3)
                        {
                            mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "증설노즐", block, new FRMDBNozzleInfo(), MAPPING_RESULT.NOZZLE_ADDED, "Correct", isTarget, filename));
                        }
                    }
                    else
                    {
                        var matchedFRMNozzle = file.FRMNozzleList.Find(fn => fn.LATERALNUMBER.Equals(block.LN) && fn.NOZZLE_NUM.Equals(block.NO));
                        if (matchedFRMNozzle != null)
                        {
                            if (string.IsNullOrEmpty(file.Project)) file.Project = matchedFRMNozzle.PROJECT;

                            // FRM 특수 BDI(fsb/airgun/particle/v/v) + CAD empty/'-' → 대조 제외
                            if (BdiCompareRules.IsFrmSpecialBdiExempt(matchedFRMNozzle.BIMDESIGNINFO, block.AFC_BDI))
                            {
                                mappingList.Add(new AFCnFRMMapInfo(
                                    block.blockReference, "-", block, matchedFRMNozzle,
                                    MAPPING_RESULT.NO_UPDATED, "Correct(FRM Special BDI)", isTarget, filename));
                            }
                            else if (matchedFRMNozzle.BIMDESIGNINFO != block.AFC_BDI)
                            {
                                nUpdatedBDI++;

                                var updatedTextInfo = $"[CODE변경]<{nUpdatedBDI}> 5D ID:({matchedFRMNozzle.COMPONENT_BIMID})\\P[5D] {matchedFRMNozzle.BIMDESIGNINFO} => [AFC] {block.AFC_BDI}\\P(LINK:{matchedFRMNozzle.LINK}/{matchedFRMNozzle.CONNECTIONTAG})\\PBY {matchedFRMNozzle.OPTIME}";

                                if (matchedFRMNozzle.LINK == "Y")
                                {
                                    if (StringHelper.IsStringContains(block.AFC_BDI, "SPARE"))
                                        mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "Error", block, matchedFRMNozzle, MAPPING_RESULT.BDI_UPDATE_ERROR, "CAD Wrong(Spare)", isTarget, filename));
                                    else if (StringHelper.IsStringContains(matchedFRMNozzle.BIMDESIGNINFO, "spare"))
                                        mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "Error", block, matchedFRMNozzle, MAPPING_RESULT.BDI_UPDATE_ERROR, "5D Wrong", isTarget, filename));
                                    else if (!StringHelper.IsStringContains(block.AFC_BDI, matchedFRMNozzle.BIMDESIGNINFO) && !StringHelper.IsStringContains(matchedFRMNozzle.BIMDESIGNINFO, block.AFC_BDI))
                                        mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "Error", block, matchedFRMNozzle, MAPPING_RESULT.BDI_UPDATE_ERROR, "CAD Wrong(BDI)", isTarget, filename));
                                    else
                                        mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "Link", block, matchedFRMNozzle, MAPPING_RESULT.NO_UPDATED, "Linked", isTarget, filename));
                                }
                                else
                                {
                                    mappingList.Add(new AFCnFRMMapInfo(block.blockReference, updatedTextInfo, block, matchedFRMNozzle, MAPPING_RESULT.BDI_UPDATED, "Correct", isTarget, filename));
                                }
                            }
                            else
                            {
                                mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "-", block, matchedFRMNozzle, MAPPING_RESULT.NO_UPDATED, "Correct", isTarget, filename));
                            }
                        }
                        else
                        {
                            mappingList.Add(new AFCnFRMMapInfo(block.blockReference, "Error", block, new FRMDBNozzleInfo(), MAPPING_RESULT.NOT_MATCHED, "Match Wrong", isTarget, filename));
                        }
                    }
                }
            }

            file.MapInfoList = mappingList;

            int targetCount = file.MapInfoList.Count(m => m.isTarget);
            Logger.Info(
                $"==== [3] 대조 완료 within {sw.Elapsed.Milliseconds} msec — " +
                $"Map={file.MapInfoList.Count} EA, isTarget={targetCount} EA, " +
                $"Error={file.MapInfoList.Count(a => StringHelper.IsStringContains(a.checkResult, "Wrong"))} EA, File={filename}");
        }
    }
}
