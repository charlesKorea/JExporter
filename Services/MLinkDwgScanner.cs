using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;


namespace JExporter
{
    /// <summary>
    /// M-Link 전용 DWG 스캐너.
    /// Active Document 또는 폴더 내 DWG 파일을 스캔한다.
    /// </summary>
    public class MLinkDwgScanner
    {
        private readonly CadBlockExtractor _cadBlockExtractor = new CadBlockExtractor();
        private readonly MLinkPipeExtractor _pipeExtractor = new MLinkPipeExtractor();

        public MLinkScanResult ScanActiveDocument(Document document)
        {
            var result = new MLinkScanResult();

            if (document == null)
            {
                result.IsTarget = false;
                result.SkipReason = "Active Document가 null 입니다.";
                Logger.Warning("[M-Link Scan] {Reason}", result.SkipReason);
                return result;
            }

            Database db = document.Database;
            string filePath = db.Filename;
            result.SourceFilePath = filePath;

            if (string.IsNullOrWhiteSpace(filePath))
            {
                result.IsTarget = false;
                result.SkipReason = "저장되지 않은 도면입니다. DWG를 저장한 후 다시 시도하세요.";
                Logger.Warning("[M-Link Scan] {Reason}", result.SkipReason);
                return result;
            }

            result.SourceFileName = Path.GetFileNameWithoutExtension(filePath);
            Logger.Info("[M-Link Scan] Step 1 — 대상 도면 확인: {FilePath}", filePath);

            var file = new FileResult
            {
                FileName = result.SourceFileName,
                FilePath = filePath
            };

            try
            {
                Logger.Info("[M-Link Scan] Step 2 — Model Space 블록 추출 시작 (Active Document DB 직접 접근)");
                using (document.LockDocument())
                {
                    _cadBlockExtractor.Extract(db, file);
                }
            }
            catch (Exception ex)
            {
                result.IsTarget = false;
                result.SkipReason = $"도면 스캔 중 오류: {ex.Message}";
                Logger.Error(ex, "[M-Link Scan] Step 2 실패 — {FilePath}", filePath);
                return result;
            }

            return FinalizeScan(result, db, file);
        }

        /// <summary>폴더 배치용 — ReadDwgFile로 개별 DWG 스캔.</summary>
        public MLinkScanResult ScanDwgFile(string filePath)
        {
            var result = new MLinkScanResult
            {
                SourceFilePath = filePath,
                SourceFileName = Path.GetFileNameWithoutExtension(filePath)
            };

            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                result.IsTarget = false;
                result.SkipReason = "DWG 파일이 없습니다.";
                return result;
            }

            var file = new FileResult
            {
                FileName = result.SourceFileName,
                FilePath = filePath
            };

            try
            {
                using (Database db = new Database(false, true))
                {
                    db.ReadDwgFile(filePath, FileShare.Read, false, null);
                    _cadBlockExtractor.Extract(db, file);
                    return FinalizeScan(result, db, file);
                }
            }
            catch (Exception ex)
            {
                result.IsTarget = false;
                result.SkipReason = $"도면 스캔 중 오류: {ex.Message}";
                Logger.Error(ex, "[M-Link Scan] ScanDwgFile 실패 — {FilePath}", filePath);
                return result;
            }
        }

        private MLinkScanResult FinalizeScan(MLinkScanResult result, Database db, FileResult file)
        {
            result.TotalNozzleBlockCount = file.MLinkTotalNozzleBlockCount;
            result.StandardBlockCount = file.MLinkStandardBlockCount;

            var standalone = file.MLinkNozzleList ?? new List<MLinkAutoDesignDTO>();
            var pipeStarts = file.MLinkPipeStartList ?? new List<MLinkAutoDesignDTO>();

            result.Nozzles.AddRange(standalone);
            result.NewPipes = _pipeExtractor.Extract(db, pipeStarts, standalone);

            // Full 스캔 payload: NewPipes Child ↔ Standalone 중복 제거
            result.DesignPayload = MLinkPayloadSeparator.BuildFullPayload(standalone, result.NewPipes);

            bool hasStandalone = result.DesignPayload.StandaloneNozzles.Count > 0;
            bool hasPipes = result.DesignPayload.NewPipes.Count > 0;
            bool hasPipeMarkers = pipeStarts.Count > 0;

            if (hasStandalone || hasPipes || hasPipeMarkers)
            {
                result.IsTarget = true;
                Logger.Info(
                    "[M-Link Scan] Step 3 — 대상 도면 OK — Standalone={Standalone}, NewPipes={Pipes}, PIPE_START={Markers}, 표준블록={Standard}/{Total}",
                    result.DesignPayload.StandaloneNozzles.Count,
                    result.DesignPayload.NewPipes.Count,
                    pipeStarts.Count,
                    result.StandardBlockCount,
                    result.TotalNozzleBlockCount);
            }
            else
            {
                result.IsTarget = false;
                if (result.TotalNozzleBlockCount == 0)
                {
                    result.SkipReason =
                        $"표준 '{MLinkNozzleBlockValidator.StandardBlockName}' 블록이 없습니다. " +
                        "해당 CAD 파일은 M-Link 비대상으로 판정됩니다.";
                }
                else
                {
                    result.SkipReason =
                        $"Nozzle Info 블록 {result.TotalNozzleBlockCount}개 발견되었으나 " +
                        "표준 규격(필수 속성 CODE, NO)을 충족하는 블록이 없습니다.";
                }

                Logger.Warning(
                    "[M-Link Scan] Step 3 — 비대상 도면 판정: {Reason} (파일={FileName})",
                    result.SkipReason,
                    result.SourceFileName);
            }

            return result;
        }
    }

    /// <summary>
    /// NewPipes에 속한 Lateral의 노즐은 ChildNozzles에만 두고 StandaloneNozzles에서 제외.
    /// </summary>
    public static class MLinkPayloadSeparator
    {
        public static MLinkDesignPayload BuildFullPayload(
            IList<MLinkAutoDesignDTO> standaloneAll,
            IList<MLinkPipeDTO> pipes)
        {
            standaloneAll = standaloneAll ?? new List<MLinkAutoDesignDTO>();
            pipes = pipes ?? new List<MLinkPipeDTO>();

            var pipeLn = new HashSet<string>(
                pipes.Where(p => p != null && !string.IsNullOrWhiteSpace(p.LateralNumber))
                    .Select(p => p.LateralNumber.Trim()),
                StringComparer.OrdinalIgnoreCase);

            foreach (MLinkPipeDTO pipe in pipes)
            {
                if (pipe == null) continue;
                pipe.ChildNozzles = standaloneAll
                    .Where(n => n != null &&
                                string.Equals(n.LateralNumber, pipe.LateralNumber, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(n => ParseNo(n.NozzleNumber))
                    .ToList();
            }

            var standalone = standaloneAll
                .Where(n => n != null &&
                            !pipeLn.Contains(n.LateralNumber ?? string.Empty))
                .OrderBy(n => n.LateralNumber, StringComparer.OrdinalIgnoreCase)
                .ThenBy(n => ParseNo(n.NozzleNumber))
                .ToList();

            return new MLinkDesignPayload
            {
                IntentMode = MLinkIntentModes.Full,
                NewPipes = pipes.ToList(),
                StandaloneNozzles = standalone
            };
        }

        public static MLinkDesignPayload MergeScans(IEnumerable<MLinkScanResult> scans)
        {
            var allStandalone = new List<MLinkAutoDesignDTO>();
            var allPipes = new List<MLinkPipeDTO>();

            foreach (MLinkScanResult scan in scans ?? Enumerable.Empty<MLinkScanResult>())
            {
                if (scan?.DesignPayload == null || !scan.IsTarget)
                    continue;

                // Merge 시에는 원본 전체 노즐이 필요 — scanner가 이미 분리했을 수 있으므로
                // Nozzles(분리 전) + NewPipes로 재구성
                if (scan.Nozzles != null && scan.Nozzles.Count > 0)
                    allStandalone.AddRange(scan.Nozzles);
                else if (scan.DesignPayload.StandaloneNozzles != null)
                    allStandalone.AddRange(scan.DesignPayload.StandaloneNozzles);

                if (scan.NewPipes != null)
                    allPipes.AddRange(scan.NewPipes);
            }

            return BuildFullPayload(allStandalone, allPipes);
        }

        private static int ParseNo(string no)
        {
            if (int.TryParse((no ?? string.Empty).Trim(), out int n))
                return n;
            return int.MaxValue;
        }
    }
}
