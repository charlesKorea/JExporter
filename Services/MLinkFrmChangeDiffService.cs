using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;


namespace JExporter
{
    /// <summary>
    /// FRM(프로젝트 전체) vs AFC Nozzle Info 대조 → ChangedOnly Intent.
    /// - 좌표: Export용 FRM 프레임 정렬만 수행 (변경 판정에서는 POS 제외)
    /// - Warning도 Standalone에 포함(IsWarning) — Preview 표시용, JSON Export 제외
    /// </summary>
    public class MLinkFrmChangeDiffService
    {
        private const double SizeToleranceMm = 0.5;
        /// <summary>원점 샘플에서 이상치 제거용 (mm).</summary>
        private const double OriginOutlierMm = 500.0;

        /// <summary>
        /// CAD 전체 노즐 × FRM raw 대조 행 생성 (변경 없음 포함). Excel 감사용.
        /// </summary>
        public IList<RawFrmCompareRow> BuildRawCompareRows(
            MLinkDesignPayload scanned,
            IList<FRMDBNozzleInfo> frmNozzles,
            string project,
            MLinkOriginAlignment origin = null)
        {
            frmNozzles = frmNozzles ?? new List<FRMDBNozzleInfo>();
            var frmByLnNo = BuildFrmIndex(frmNozzles);
            var frmLaterals = new HashSet<string>(
                frmNozzles
                    .Where(f => f != null && !string.IsNullOrWhiteSpace(f.LATERALNUMBER))
                    .Select(f => NormalizeKey(f.LATERALNUMBER)),
                StringComparer.OrdinalIgnoreCase);

            var cadNozzles = FlattenScannedNozzles(scanned);
            if (origin == null)
                origin = ComputeOriginAlignment(cadNozzles, frmByLnNo);

            double offsetX = origin?.OffsetX ?? 0;
            double offsetY = origin?.OffsetY ?? 0;

            var rows = new List<RawFrmCompareRow>();
            foreach (MLinkAutoDesignDTO cad in cadNozzles
                         .OrderBy(n => n.LateralNumber, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(n => ParseNozzleNumber(n.NozzleNumber)))
            {
                string lnKey = NormalizeKey(cad.LateralNumber);
                string noKey = NormalizeNozzleNumber(cad.NozzleNumber);
                string mapKey = MakeLnNoKey(lnKey, noKey);

                double rawX = cad.CadRawPosX;
                double rawY = cad.CadRawPosY;
                if (Math.Abs(rawX) < 1e-9 && Math.Abs(rawY) < 1e-9)
                {
                    rawX = cad.PosX - offsetX;
                    rawY = cad.PosY - offsetY;
                }

                var row = new RawFrmCompareRow
                {
                    Project = project,
                    SourceFileName = cad.SourceFileName,
                    SourceFilePath = cad.SourceFilePath,
                    CadLnRaw = GetSourceAttr(cad, "LATERAL-NO"),
                    CadLn = lnKey,
                    CadNoRaw = GetSourceAttr(cad, "NO") ?? cad.NozzleNumber,
                    CadNo = noKey,
                    MatchKey = mapKey,
                    CadCodeRaw = GetSourceAttr(cad, "CODE"),
                    CadBdi = cad.BDI,
                    CadUt = cad.Utility,
                    CadSize = cad.Size,
                    CadPosX = rawX,
                    CadPosY = rawY,
                    FrmLnExists = frmLaterals.Contains(lnKey)
                };

                if (string.IsNullOrEmpty(noKey) || noKey == "-")
                {
                    row.CompareResult = "SKIP";
                    row.ChangeDetail = "NO 공란/'-' — spare, 대조 제외";
                    rows.Add(row);
                    continue;
                }

                if (noKey.Length != 3)
                {
                    row.CompareResult = "WARNING";
                    row.WarningCode = "BDI_LENGTH_ERROR";
                    row.ChangeDetail = $"NO는 3자리여야 합니다 (현재='{cad.NozzleNumber}')";
                    rows.Add(row);
                    continue;
                }

                if (BdiCompareRules.IsCadBdiLengthError(cad.BDI))
                {
                    row.CompareResult = "WARNING";
                    row.WarningCode = "BDI_LENGTH_ERROR";
                    row.ChangeDetail = $"CAD BDI length 이상 (len={cad.BDI?.Trim().Length ?? 0}, BDI='{cad.BDI}')";
                    rows.Add(row);
                    continue;
                }

                if (!frmLaterals.Contains(lnKey))
                {
                    row.CompareResult = "PIPELINE_ADDED";
                    row.MappingResult = nameof(MAPPING_RESULT.PIPELINE_ADDED);
                    row.ChangeDetail = "FRM에 Lateral 없음";
                    rows.Add(row);
                    continue;
                }

                if (!frmByLnNo.TryGetValue(mapKey, out FRMDBNozzleInfo frm))
                {
                    row.CompareResult = "NOZZLE_ADDED";
                    row.MappingResult = nameof(MAPPING_RESULT.NOZZLE_ADDED);
                    row.ChangeDetail = "FRM에 LN+NO 없음";
                    rows.Add(row);
                    continue;
                }

                row.FrmMatched = true;
                row.FrmLn = NormalizeKey(frm.LATERALNUMBER);
                row.FrmNo = NormalizeNozzleNumber(frm.NOZZLE_NUM);
                row.FrmBdi = frm.BIMDESIGNINFO;
                row.FrmUt = frm.UT;
                row.FrmSize = frm.SIZE;
                row.FrmPosX = frm.X;
                row.FrmPosY = frm.Y;
                row.FrmRevitElementId = frm.COMPONENT_BIMID;
                row.FrmBimGroupName = frm.BIM_GROUP_NAME;
                row.FrmConnectionTag = frm.CONNECTIONTAG;
                row.FrmLink = frm.LINK;
                row.FrmAsOf = frm.OPTIME;

                bool bdiExempt = BdiCompareRules.IsFrmBdiCompareExempt(frm.BIMDESIGNINFO, cad.BDI);
                row.BdiMatch = bdiExempt || BdiEquals(cad.BDI, frm.BIMDESIGNINFO);
                row.UtMatch = StringEquals(cad.Utility, frm.UT);
                row.SizeMatch = SizeEquals(cad.Size, frm.SIZE);

                bool bdiChanged = !bdiExempt && !BdiEquals(cad.BDI, frm.BIMDESIGNINFO);
                bool utChanged = !row.UtMatch;
                bool sizeChanged = !row.SizeMatch;

                if (!bdiChanged && !utChanged && !sizeChanged)
                {
                    row.CompareResult = "MATCH";
                    row.MappingResult = nameof(MAPPING_RESULT.NO_UPDATED);
                    row.ChangeDetail = "변경 없음";
                    rows.Add(row);
                    continue;
                }

                if (bdiChanged && string.Equals(frm.LINK, "Y", StringComparison.OrdinalIgnoreCase) && !IsLinkExempt(frm))
                {
                    row.CompareResult = "WARNING";
                    row.WarningCode = "LINKED_BDI_CHANGE";
                    row.MappingResult = nameof(MAPPING_RESULT.BDI_UPDATE_ERROR);
                    row.ChangeDetail = BuildChangeDetail(frm, cad, bdiChanged, utChanged, sizeChanged)
                                       + " | LINK=Y";
                    rows.Add(row);
                    continue;
                }

                var kinds = new List<string>();
                if (bdiChanged) kinds.Add("BDI");
                if (sizeChanged) kinds.Add("SIZE");
                if (utChanged) kinds.Add("UT");

                row.CompareResult = string.Join(",", kinds);
                row.MappingResult = bdiChanged
                    ? nameof(MAPPING_RESULT.BDI_UPDATED)
                    : "FIELD_UPDATED";
                row.ChangeDetail = BuildChangeDetail(frm, cad, bdiChanged, utChanged, sizeChanged);
                rows.Add(row);
            }

            return rows;
        }

        /// <summary>CAD∩FRM 원점 정렬 메타 — raw Excel Summary/Origin 시트용.</summary>
        public MLinkOriginAlignment ComputeOriginForPayload(
            MLinkDesignPayload scanned,
            IList<FRMDBNozzleInfo> frmNozzles)
        {
            frmNozzles = frmNozzles ?? new List<FRMDBNozzleInfo>();
            return ComputeOriginAlignment(FlattenScannedNozzles(scanned), BuildFrmIndex(frmNozzles));
        }

        private static string GetSourceAttr(MLinkAutoDesignDTO cad, string key)
        {
            if (cad?.SourceAttributes == null)
                return null;
            return cad.SourceAttributes.TryGetValue(key, out string value) ? value : null;
        }

        public MLinkDesignPayload BuildChangedPayload(
            MLinkDesignPayload scanned,
            IList<FRMDBNozzleInfo> frmNozzles,
            string project)
        {
            var payload = new MLinkDesignPayload
            {
                SchemaVersion = 2,
                IntentMode = MLinkIntentModes.ChangedOnly,
                Project = project,
                NewPipes = new List<MLinkPipeDTO>(),
                StandaloneNozzles = new List<MLinkAutoDesignDTO>(),
                Warnings = new List<MLinkExportWarning>()
            };

            frmNozzles = frmNozzles ?? new List<FRMDBNozzleInfo>();
            var frmByLnNo = BuildFrmIndex(frmNozzles);
            var frmLaterals = new HashSet<string>(
                frmNozzles
                    .Where(f => f != null && !string.IsNullOrWhiteSpace(f.LATERALNUMBER))
                    .Select(f => NormalizeKey(f.LATERALNUMBER)),
                StringComparer.OrdinalIgnoreCase);

            var scannedNozzles = FlattenScannedNozzles(scanned);
            var scannedPipes = (scanned?.NewPipes ?? new List<MLinkPipeDTO>())
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.LateralNumber))
                .ToList();

            // —— Origin: matched pairs → median(FRM - CAD) ——
            MLinkOriginAlignment origin = ComputeOriginAlignment(scannedNozzles, frmByLnNo);
            payload.OriginAlignment = origin;
            Logger.Info(
                "[M-Link Diff] OriginAlignment method={Method}, samples={N}, offset=({X:F2},{Y:F2}), anchor={Anchor}",
                origin.Method, origin.SampleCount, origin.OffsetX, origin.OffsetY, origin.AnchorKey ?? "-");

            var changedStandalone = new List<MLinkAutoDesignDTO>();
            var pipelineAddedLaterals = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (MLinkAutoDesignDTO cad in scannedNozzles
                         .OrderBy(n => n.LateralNumber, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(n => ParseNozzleNumber(n.NozzleNumber)))
            {
                string lnKey = NormalizeKey(cad.LateralNumber);
                string noKey = NormalizeNozzleNumber(cad.NozzleNumber);

                cad.CadRawPosX = cad.PosX;
                cad.CadRawPosY = cad.PosY;
                // FRM 프레임으로 정렬된 CAD 좌표를 Export Pos로 사용
                cad.PosX = cad.CadRawPosX + origin.OffsetX;
                cad.PosY = cad.CadRawPosY + origin.OffsetY;

                if (string.IsNullOrEmpty(noKey) || noKey == "-")
                {
                    // NO '-' / 공란 — spare와 동일, length error 제외 (Diff 대상에서도 제외)
                    continue;
                }

                if (noKey.Length != 3)
                {
                    AttachWarningRow(cad, "BDI_LENGTH_ERROR",
                        $"NO는 3자리여야 합니다 (현재='{cad.NozzleNumber}')",
                        changedStandalone, payload.Warnings);
                    continue;
                }

                if (BdiCompareRules.IsCadBdiLengthError(cad.BDI))
                {
                    AttachWarningRow(cad, "BDI_LENGTH_ERROR",
                        $"CAD BDI length 이상 (len={cad.BDI?.Trim().Length ?? 0}, BDI='{cad.BDI}')",
                        changedStandalone, payload.Warnings);
                    continue;
                }

                if (!frmLaterals.Contains(lnKey))
                {
                    pipelineAddedLaterals.Add(lnKey);
                    cad.ChangeKind = "PIPELINE_ADDED";
                    cad.MappingResult = nameof(MAPPING_RESULT.PIPELINE_ADDED);
                    cad.ActionType = MLinkActionTypes.Insert;
                    cad.ChangeDetail = "FRM에 Lateral 없음 → AFC 증설 배관/노즐";
                    cad.IsWarning = false;
                    changedStandalone.Add(cad);
                    continue;
                }

                string mapKey = MakeLnNoKey(lnKey, noKey);
                if (!frmByLnNo.TryGetValue(mapKey, out FRMDBNozzleInfo frm))
                {
                    cad.ChangeKind = "NOZZLE_ADDED";
                    cad.MappingResult = nameof(MAPPING_RESULT.NOZZLE_ADDED);
                    cad.ActionType = MLinkActionTypes.Insert;
                    cad.ChangeDetail = "FRM에 LN+NO 없음 → AFC 증설 노즐";
                    cad.IsWarning = false;
                    changedStandalone.Add(cad);
                    continue;
                }

                FillFrmSnapshot(cad, frm);

                // 좌표(POS)는 오차가 많아 변경 판정에서 제외 — Export Pos 정렬만 유지
                // FRM BDI 면제: 말단/중간/초입/valve + (CAD empty 시) fsb/airgun/particle/v/v
                bool bdiChanged = !BdiCompareRules.IsFrmBdiCompareExempt(frm.BIMDESIGNINFO, cad.BDI)
                                  && !BdiEquals(cad.BDI, frm.BIMDESIGNINFO);
                bool utChanged = !StringEquals(cad.Utility, frm.UT);
                bool sizeChanged = !SizeEquals(cad.Size, frm.SIZE);

                bool linkBlocksBdi = string.Equals(frm.LINK, "Y", StringComparison.OrdinalIgnoreCase)
                                     && !IsLinkExempt(frm);

                if (bdiChanged && linkBlocksBdi)
                {
                    cad.ChangeKind = "WARNING";
                    cad.MappingResult = nameof(MAPPING_RESULT.BDI_UPDATE_ERROR);
                    cad.IsWarning = true;
                    cad.WarningCode = "LINKED_BDI_CHANGE";
                    cad.ChangeDetail = BuildChangeDetail(frm, cad, bdiChanged, utChanged, sizeChanged)
                                       + " | LINK=Y (사용중) — 검토 필요";
                    changedStandalone.Add(cad);
                    payload.Warnings.Add(ToWarning(cad, cad.WarningCode, cad.ChangeDetail));
                    continue;
                }

                if (!bdiChanged && !utChanged && !sizeChanged)
                    continue;

                var kinds = new List<string>();
                if (bdiChanged) kinds.Add("BDI");
                if (sizeChanged) kinds.Add("SIZE");
                if (utChanged) kinds.Add("UT");

                cad.ChangeKind = string.Join(",", kinds);
                cad.MappingResult = bdiChanged
                    ? nameof(MAPPING_RESULT.BDI_UPDATED)
                    : "FIELD_UPDATED";
                // BDI가 있으면 BdiMetaUpdate(기존 Id 속성만), 아니면 PropertyUpdate
                cad.ActionType = bdiChanged
                    ? MLinkActionTypes.BdiMetaUpdate
                    : MLinkActionTypes.PropertyUpdate;
                cad.IsWarning = false;
                cad.ChangeDetail = BuildChangeDetail(frm, cad, bdiChanged, utChanged, sizeChanged);

                // BdiMetaUpdate → Revit Element Id를 JSON ExistingElementId로 전달 (신규 Insert는 미설정)
                if (bdiChanged)
                    cad.ExistingElementId = TryParseRevitElementId(frm.COMPONENT_BIMID ?? cad.FrmRevitElementId);
                else
                    cad.ExistingElementId = null;

                changedStandalone.Add(cad);
            }

            var newPipeLn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (MLinkPipeDTO pipe in scannedPipes)
            {
                string lnKey = NormalizeKey(pipe.LateralNumber);
                bool isNewLateral = !frmLaterals.Contains(lnKey) || pipelineAddedLaterals.Contains(lnKey);
                bool hasChangedChild = changedStandalone.Any(n =>
                    !n.IsWarning &&
                    string.Equals(NormalizeKey(n.LateralNumber), lnKey, StringComparison.OrdinalIgnoreCase));

                if (!isNewLateral && !hasChangedChild)
                    continue;

                pipe.ChangeKind = isNewLateral ? "PIPELINE_ADDED" : "FIELD_UPDATED";
                pipe.MappingResult = isNewLateral
                    ? nameof(MAPPING_RESULT.PIPELINE_ADDED)
                    : "FIELD_UPDATED";
                pipe.ActionType = isNewLateral ? MLinkActionTypes.Insert : MLinkActionTypes.PropertyUpdate;
                pipe.ChangeDetail = isNewLateral ? "AFC 증설 배관" : "하위 노즐 변경 포함";

                // Warning 행도 Child에 넣어 추적 가능하되, NewPipes 우선 Lateral이면 Standalone에서 제외
                pipe.ChildNozzles = changedStandalone
                    .Where(n => string.Equals(NormalizeKey(n.LateralNumber), lnKey, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(n => ParseNozzleNumber(n.NozzleNumber))
                    .Select(CloneNozzle)
                    .ToList();

                foreach (var child in pipe.ChildNozzles)
                {
                    if (string.IsNullOrWhiteSpace(child.ChangeKind))
                        child.ChangeKind = pipe.ChangeKind;
                    if (string.IsNullOrWhiteSpace(child.ActionType))
                        child.ActionType = InferActionType(child.ChangeKind, child.MappingResult);
                }

                payload.NewPipes.Add(pipe);
                newPipeLn.Add(lnKey);
            }

            // NewPipes LN의 non-warning은 Child로만; Warning은 Standalone에도 남겨 사용자가 보게
            payload.StandaloneNozzles = changedStandalone
                .Where(n => n.IsWarning || !newPipeLn.Contains(NormalizeKey(n.LateralNumber)))
                .OrderByDescending(n => n.IsWarning)
                .ThenBy(n => n.LateralNumber, StringComparer.OrdinalIgnoreCase)
                .ThenBy(n => ParseNozzleNumber(n.NozzleNumber))
                .Select(CloneNozzle)
                .ToList();

            payload.RecalcActionCounts();

            Logger.Info(
                "[M-Link Diff] ChangedOnly — Standalone={S} (Warn={Wrow}), NewPipes={P}, WarnList={W}, FRM={F}, " +
                "Insert={I}, BdiMetaUpdate={B}, PropertyUpdate={U}",
                payload.StandaloneNozzles.Count,
                payload.StandaloneNozzles.Count(n => n.IsWarning),
                payload.NewPipes.Count,
                payload.Warnings.Count,
                frmNozzles.Count,
                payload.InsertCount,
                payload.BdiMetaUpdateCount,
                payload.PropertyUpdateCount);

            return payload;
        }

        /// <summary>
        /// CAD→FRM 원점 오프셋.
        /// Revit Autopilot TryBuildGlobalCadBimOffset 과 동일 철학:
        ///   교집합 1쌍(LN+NO) → Offset = Frm − Cad (평면).
        /// 추가 강건화: 매칭 쌍이 3개 이상이면 median으로 검증·대체(첫 앵커가 이상치면).
        /// </summary>
        private static MLinkOriginAlignment ComputeOriginAlignment(
            IList<MLinkAutoDesignDTO> cadNozzles,
            Dictionary<string, FRMDBNozzleInfo> frmByLnNo)
        {
            var pairs = new List<(string Key, double Ox, double Oy, bool BdiMatch)>();

            foreach (MLinkAutoDesignDTO cad in cadNozzles)
            {
                string key = MakeLnNoKey(
                    NormalizeKey(cad.LateralNumber),
                    NormalizeNozzleNumber(cad.NozzleNumber));
                if (!frmByLnNo.TryGetValue(key, out FRMDBNozzleInfo frm))
                    continue;

                double ox = frm.X - cad.PosX;
                double oy = frm.Y - cad.PosY;
                bool bdiOk = BdiEquals(cad.BDI, frm.BIMDESIGNINFO);
                pairs.Add((key, ox, oy, bdiOk));
            }

            if (pairs.Count == 0)
            {
                return new MLinkOriginAlignment
                {
                    Method = "None",
                    SampleCount = 0,
                    Note = "CAD∩FRM 매칭 없음 — offset 0 (CAD raw). Revit Global Offset도 앵커 없으면 스킵과 동일."
                };
            }

            // Revit과 동일: 교집합 첫 쌍 우선. BDI까지 일치하는 쌍을 더 선호.
            var preferred = pairs.FirstOrDefault(p => p.BdiMatch);
            if (preferred.Key == null)
                preferred = pairs[0];

            double firstX = preferred.Ox;
            double firstY = preferred.Oy;

            double medX = Median(pairs.Select(p => p.Ox).ToList());
            double medY = Median(pairs.Select(p => p.Oy).ToList());

            // 첫 앵커가 median에서 크게 벗어나면 median 채택 (현장 오앵커 방어)
            bool firstIsOutlier =
                Math.Abs(firstX - medX) > OriginOutlierMm ||
                Math.Abs(firstY - medY) > OriginOutlierMm;

            if (pairs.Count >= 3 && firstIsOutlier)
            {
                return new MLinkOriginAlignment
                {
                    OffsetX = medX,
                    OffsetY = medY,
                    SampleCount = pairs.Count,
                    AnchorKey = preferred.Key,
                    Method = "MedianFrmMinusCad(Fallback)",
                    Note =
                        $"Revit식 첫 교집합 앵커({preferred.Key})가 median 대비 이상치 → median 사용. " +
                        $"first=({firstX:F2},{firstY:F2}) median=({medX:F2},{medY:F2}). " +
                        "Pos' = CAD + offset → FRM frame (Autopilot: Target = Cad + (Bim−CadAnchor))."
                };
            }

            return new MLinkOriginAlignment
            {
                OffsetX = firstX,
                OffsetY = firstY,
                SampleCount = pairs.Count,
                AnchorKey = preferred.Key,
                Method = "FirstMatchedPair(FrmMinusCad)",
                Note =
                    $"Revit TryBuildGlobalCadBimOffset 동일: 첫 LN+NO 교집합 Offset=FRM−CAD. " +
                    $"anchor={preferred.Key}, pairs={pairs.Count}, bdiMatch={preferred.BdiMatch}. " +
                    "Pos' = CAD + offset."
            };
        }

        private static double Median(List<double> values)
        {
            if (values == null || values.Count == 0) return 0;
            var s = values.OrderBy(v => v).ToList();
            int m = s.Count / 2;
            if (s.Count % 2 == 1) return s[m];
            return (s[m - 1] + s[m]) / 2.0;
        }

        private static List<MLinkAutoDesignDTO> FlattenScannedNozzles(MLinkDesignPayload scanned)
        {
            var list = new List<MLinkAutoDesignDTO>();
            if (scanned?.StandaloneNozzles != null)
                list.AddRange(scanned.StandaloneNozzles.Where(n => n != null));
            if (scanned?.NewPipes != null)
            {
                foreach (MLinkPipeDTO pipe in scanned.NewPipes)
                {
                    if (pipe?.ChildNozzles == null) continue;
                    list.AddRange(pipe.ChildNozzles.Where(n => n != null));
                }
            }

            return list
                .Where(n => !string.IsNullOrWhiteSpace(n.LateralNumber))
                .GroupBy(n => MakeLnNoKey(NormalizeKey(n.LateralNumber), NormalizeNozzleNumber(n.NozzleNumber)),
                    StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
        }

        private static void FillFrmSnapshot(MLinkAutoDesignDTO cad, FRMDBNozzleInfo frm)
        {
            cad.AsOf = frm.OPTIME;
            cad.FrmBdi = frm.BIMDESIGNINFO;
            cad.FrmUtility = frm.UT;
            cad.FrmSize = frm.SIZE;
            cad.FrmPosX = frm.X;
            cad.FrmPosY = frm.Y;
            cad.FrmLink = frm.LINK;
            cad.FrmRevitElementId = frm.COMPONENT_BIMID;
            cad.FrmBimGroupName = frm.BIM_GROUP_NAME;
            cad.FrmConnectionTag = frm.CONNECTIONTAG;
        }

        private static void AttachWarningRow(
            MLinkAutoDesignDTO cad,
            string code,
            string message,
            List<MLinkAutoDesignDTO> rows,
            List<MLinkExportWarning> warnings)
        {
            cad.IsWarning = true;
            cad.WarningCode = code;
            cad.ChangeKind = "WARNING";
            cad.MappingResult = code;
            cad.ChangeDetail = message;
            rows.Add(cad);
            warnings.Add(ToWarning(cad, code, message));
        }

        private static MLinkExportWarning ToWarning(MLinkAutoDesignDTO cad, string code, string message) =>
            new MLinkExportWarning
            {
                Code = code,
                LateralNumber = cad.LateralNumber,
                NozzleNumber = cad.NozzleNumber,
                Message = message,
                SourceFileName = cad.SourceFileName
            };

        private static string BuildChangeDetail(
            FRMDBNozzleInfo frm,
            MLinkAutoDesignDTO cad,
            bool bdi, bool ut, bool size)
        {
            var sb = new StringBuilder();
            void Add(string label, string before, string after)
            {
                if (sb.Length > 0) sb.Append(" | ");
                sb.Append(label).Append(": ").Append(before ?? "(empty)").Append(" → ").Append(after ?? "(empty)");
            }

            if (bdi) Add("BDI", frm.BIMDESIGNINFO, cad.BDI);
            if (ut) Add("UT", frm.UT, cad.Utility);
            if (size) Add("SIZE", frm.SIZE, cad.Size.ToString("0.###", CultureInfo.InvariantCulture));

            return sb.Length == 0 ? "-" : sb.ToString();
        }

        /// <summary>FRM 텍스트에 말단/pressure 포함 시 LINK=Y여도 BDI 차단 규칙 면제.</summary>
        private static bool IsLinkExempt(FRMDBNozzleInfo frm)
        {
            if (frm == null) return false;
            string blob = string.Join(" ",
                frm.NOZZLE_TAG ?? "",
                frm.BIMDESIGNINFO ?? "",
                frm.IDX ?? "",
                frm.CONNECTIONTAG ?? "",
                frm.NOZZLE_NUM ?? "");
            return ContainsIgnoreCase(blob, "말단") || ContainsIgnoreCase(blob, "pressure");
        }

        private static bool ContainsIgnoreCase(string hay, string needle) =>
            !string.IsNullOrEmpty(hay) &&
            hay.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

        private static Dictionary<string, FRMDBNozzleInfo> BuildFrmIndex(IList<FRMDBNozzleInfo> frmNozzles)
        {
            var map = new Dictionary<string, FRMDBNozzleInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (FRMDBNozzleInfo f in frmNozzles)
            {
                if (f == null || string.IsNullOrWhiteSpace(f.LATERALNUMBER))
                    continue;
                string key = MakeLnNoKey(NormalizeKey(f.LATERALNUMBER), NormalizeNozzleNumber(f.NOZZLE_NUM));
                if (!map.ContainsKey(key))
                    map[key] = f;
            }
            return map;
        }

        private static MLinkAutoDesignDTO CloneNozzle(MLinkAutoDesignDTO src)
        {
            if (src == null) return null;
            return new MLinkAutoDesignDTO
            {
                LateralNumber = src.LateralNumber,
                BDI = src.BDI,
                Utility = src.Utility,
                Size = src.Size,
                PosX = src.PosX,
                PosY = src.PosY,
                NozzleNumber = src.NozzleNumber,
                SourceFileName = src.SourceFileName,
                ActionType = src.ActionType,
                ChangeKind = src.ChangeKind,
                MappingResult = src.MappingResult,
                AsOf = src.AsOf,
                ChangeDetail = src.ChangeDetail,
                IsWarning = src.IsWarning,
                WarningCode = src.WarningCode,
                FrmBdi = src.FrmBdi,
                FrmUtility = src.FrmUtility,
                FrmSize = src.FrmSize,
                FrmPosX = src.FrmPosX,
                FrmPosY = src.FrmPosY,
                FrmLink = src.FrmLink,
                FrmRevitElementId = src.FrmRevitElementId,
                FrmBimGroupName = src.FrmBimGroupName,
                FrmConnectionTag = src.FrmConnectionTag,
                ExistingElementId = src.ExistingElementId,
                CadRawPosX = src.CadRawPosX,
                CadRawPosY = src.CadRawPosY,
                SourceFilePath = src.SourceFilePath,
                CadFileEarliestLocal = src.CadFileEarliestLocal
            };
        }

        /// <summary>FRM COMPONENT_BIMID / bimID 문자열 → Revit Element Id.</summary>
        private static int? TryParseRevitElementId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return null;
            string t = raw.Trim();
            if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) && id > 0)
                return id;

            var digits = new StringBuilder();
            foreach (char c in t)
            {
                if (char.IsDigit(c))
                    digits.Append(c);
                else if (digits.Length > 0)
                    break;
            }
            if (digits.Length > 0 &&
                int.TryParse(digits.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id) &&
                id > 0)
                return id;
            return null;
        }

        private static string InferActionType(string changeKind, string mappingResult)
        {
            string kind = changeKind ?? string.Empty;
            string map = mappingResult ?? string.Empty;
            if (kind.IndexOf("ADDED", StringComparison.OrdinalIgnoreCase) >= 0)
                return MLinkActionTypes.Insert;
            if (kind.IndexOf("BDI", StringComparison.OrdinalIgnoreCase) >= 0 ||
                map.IndexOf("BDI_UPDATED", StringComparison.OrdinalIgnoreCase) >= 0)
                return MLinkActionTypes.BdiMetaUpdate;
            if (!string.IsNullOrWhiteSpace(kind))
                return MLinkActionTypes.PropertyUpdate;
            return null;
        }

        private static string MakeLnNoKey(string ln, string no) => $"{ln}|{no}";

        private static string NormalizeKey(string value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

        private static string NormalizeNozzleNumber(string no)
        {
            if (string.IsNullOrWhiteSpace(no)) return string.Empty;
            string t = no.Trim();
            if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= 0 && n <= 999)
                return n.ToString("D3", CultureInfo.InvariantCulture);
            return t;
        }

        private static int ParseNozzleNumber(string no)
        {
            if (int.TryParse(NormalizeNozzleNumber(no), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                return n;
            return int.MaxValue;
        }

        private static bool StringEquals(string a, string b) =>
            string.Equals((a ?? string.Empty).Trim(), (b ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// BDI 동등: 문자열 일치/포함 + FRM spare ≡ AFC 빈값/'-'
        /// </summary>
        private static bool BdiEquals(string cadBdi, string frmBdi)
        {
            string a = NormalizeKey(cadBdi);
            string b = NormalizeKey(frmBdi);
            if (string.IsNullOrEmpty(a) && string.IsNullOrEmpty(b)) return true;
            if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;

            if (IsSpareToken(b) && IsEmptyOrDash(a)) return true;
            if (IsSpareToken(a) && IsEmptyOrDash(b)) return true;

            if (a.Length > 0 && b.Length > 0 &&
                (a.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 b.IndexOf(a, StringComparison.OrdinalIgnoreCase) >= 0))
                return true;
            return false;
        }

        private static bool IsSpareToken(string s) =>
            !string.IsNullOrEmpty(s) &&
            s.IndexOf("spare", StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool IsEmptyOrDash(string s) =>
            BdiCompareRules.IsEmptyOrDashOrSpare(s);

        private static bool SizeEquals(double cadSizeMm, string frmSize)
        {
            if (!TryParseSizeMm(frmSize, out double frmMm))
                return cadSizeMm <= 0;
            if (cadSizeMm <= 0 && frmMm <= 0) return true;
            return Math.Abs(cadSizeMm - frmMm) <= SizeToleranceMm;
        }

        private static bool TryParseSizeMm(string sizeText, out double mm)
        {
            mm = 0;
            if (string.IsNullOrWhiteSpace(sizeText)) return false;
            string t = sizeText.Trim();
            int slash = t.IndexOf('/');
            if (slash > 0) t = t.Substring(0, slash);
            int mmIdx = t.IndexOf("mm", StringComparison.OrdinalIgnoreCase);
            if (mmIdx >= 0) t = t.Substring(0, mmIdx).Trim();
            return double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out mm);
        }

    }
}
