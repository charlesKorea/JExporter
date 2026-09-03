using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;


using AcColor = Autodesk.AutoCAD.Colors.Color;

namespace JExporter
{
    /// <summary>
    /// 벤더사 피드백 DWG — FRM과 상이한 Nozzle Info를 우측 빈 공간에
    /// 앰버(노랑) 복제 + FRM BDI + "(3D H/U 있음)" 텍스트로 표시 후
    /// {원본}_SDS_Feedback_{yyyyMMdd}_{HHmmss}.dwg 로 저장.
    /// </summary>
    public class VendorFeedbackDwgService
    {
        /// <summary>블랙 배경에서 가시성 좋은 앰버 골드 (눈부신 네온 노랑 제외).</summary>
        private static readonly AcColor FeedbackColor = AcColor.FromRgb(212, 160, 23);

        private const string FeedbackLayer = "SDS_FEEDBACK";
        private const string HuNote = "(3D H/U 있음)";
        private const double MinGap = 500.0;
        private const double ExtraMargin = 300.0;
        /// <summary>CODE(BDI) 행 — 블록 폭 대비 좌측 보정.</summary>
        private const double CodeRowLeftNudgeRatio = 0.05;
        /// <summary>CODE(BDI) 행 — 3번째 줄 대비 아래 보정.</summary>
        private const double CodeRowDownNudgeRatio = 0.08;

        public class FeedbackDwgResult
        {
            public bool Success { get; set; }
            public string OutputPath { get; set; }
            public int PlacedCount { get; set; }
            public int SkippedNoSpace { get; set; }
            public int SkippedNotFound { get; set; }
            public string Message { get; set; }
            public List<VendorFeedbackRow> Rows { get; } = new List<VendorFeedbackRow>();
        }

        public FeedbackDwgResult Create(FileResult file, Document activeDocument = null)
        {
            var result = new FeedbackDwgResult();
            if (file == null || string.IsNullOrWhiteSpace(file.FilePath) || !File.Exists(file.FilePath))
            {
                result.Message = "원본 DWG 경로 없음";
                return result;
            }

            List<AFCnFRMMapInfo> diffs = (file.MapInfoList ?? new List<AFCnFRMMapInfo>())
                .Where(IsFeedbackCandidate)
                .ToList();

            if (diffs.Count == 0)
            {
                result.Success = true;
                result.Message = "Feedback 대상 차이 없음";
                result.PlacedCount = 0;
                return result;
            }

            string dir = Path.GetDirectoryName(file.FilePath) ?? string.Empty;
            string baseName = Path.GetFileNameWithoutExtension(file.FilePath);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string outPath = Path.Combine(dir, $"{baseName}_SDS_Feedback_{stamp}.dwg");

            bool isActiveOpen =
                activeDocument != null &&
                !string.IsNullOrWhiteSpace(activeDocument.Database?.Filename) &&
                string.Equals(
                    Path.GetFullPath(activeDocument.Database.Filename),
                    Path.GetFullPath(file.FilePath),
                    StringComparison.OrdinalIgnoreCase);

            try
            {
                if (isActiveOpen)
                {
                    // 열린 도면은 ReadDwgFile 공유 잠금 회피 — Wblock 사본에 Feedback 작성
                    Logger.Info("[VendorFeedback] Active Document Wblock 사용 — {Path}", file.FilePath);
                    using (activeDocument.LockDocument())
                    using (Database side = activeDocument.Database.Wblock())
                    {
                        ApplyFeedbackMarks(side, file, diffs, result);
                        side.SaveAs(outPath, DwgVersion.Current);
                    }
                }
                else
                {
                    using (Database db = new Database(false, true))
                    {
                        db.ReadDwgFile(file.FilePath, FileShare.ReadWrite, true, string.Empty);
                        db.CloseInput(true);
                        ApplyFeedbackMarks(db, file, diffs, result);
                        db.SaveAs(outPath, DwgVersion.Current);
                    }
                }

                result.Success = true;
                result.OutputPath = outPath;
                result.Message =
                    $"Feedback DWG 저장 — Placed={result.PlacedCount}, " +
                    $"NoSpace={result.SkippedNoSpace}, NotFound={result.SkippedNotFound}";
                Logger.Info("[VendorFeedback] {Message} → {Path}", result.Message, outPath);
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
                Logger.Error(ex, "[VendorFeedback] DWG 생성 실패 — {File}", file.FilePath);
            }

            return result;
        }

        private void ApplyFeedbackMarks(
            Database db,
            FileResult file,
            List<AFCnFRMMapInfo> diffs,
            FeedbackDwgResult result)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                EnsureFeedbackLayer(db, tr);

                ObjectId msId = SymbolUtilityServices.GetBlockModelSpaceId(db);
                BlockTableRecord ms = (BlockTableRecord)tr.GetObject(msId, OpenMode.ForWrite);

                var occupied = CollectNozzleExtents(tr, ms);

                foreach (AFCnFRMMapInfo map in diffs)
                {
                    BlockReference src = FindSourceBlock(tr, ms, map);
                    if (src == null)
                    {
                        result.SkippedNotFound++;
                        result.Rows.Add(ToRow(map, file, "SKIP", "원본 블록 Handle 미발견"));
                        continue;
                    }

                    Extents3d? ext = TryGetExtents(src);
                    double width = ext.HasValue
                        ? Math.Max(200.0, ext.Value.MaxPoint.X - ext.Value.MinPoint.X)
                        : 1200.0;
                    double height = ext.HasValue
                        ? Math.Max(200.0, ext.Value.MaxPoint.Y - ext.Value.MinPoint.Y)
                        : 800.0;

                    double offsetX = width + MinGap;
                    Point3d targetPos = new Point3d(
                        src.Position.X + offsetX,
                        src.Position.Y,
                        src.Position.Z);

                    Extents3d proposed = new Extents3d(
                        new Point3d(targetPos.X - width * 0.1, targetPos.Y - height * 0.1, 0),
                        new Point3d(targetPos.X + width + ExtraMargin, targetPos.Y + height * 0.1, 0));

                    if (IntersectsAny(proposed, occupied))
                    {
                        offsetX += width + MinGap;
                        targetPos = new Point3d(src.Position.X + offsetX, src.Position.Y, src.Position.Z);
                        proposed = new Extents3d(
                            new Point3d(targetPos.X - width * 0.1, targetPos.Y - height * 0.1, 0),
                            new Point3d(targetPos.X + width + ExtraMargin, targetPos.Y + height * 0.1, 0));

                        if (IntersectsAny(proposed, occupied))
                        {
                            result.SkippedNoSpace++;
                            result.Rows.Add(ToRow(map, file, "SKIP", "우측 공간 부족"));
                            continue;
                        }
                    }

                    BlockReference clone = (BlockReference)src.Clone();
                    clone.TransformBy(Matrix3d.Displacement(new Vector3d(offsetX, 0, 0)));
                    ApplyFeedbackColor(clone);
                    try { clone.Layer = FeedbackLayer; }
                    catch (Exception ex)
                    {
                        Logger.Warning(ex, "[VendorFeedback] Layer 설정 실패 — Layer={Layer}", FeedbackLayer);
                    }

                    string frmBdi = map.frm?.BIMDESIGNINFO ?? string.Empty;
                    bool isBdiDiff = IsBdiDiffResult(map.mappedResult);

                    ms.AppendEntity(clone);
                    tr.AddNewlyCreatedDBObject(clone, true);

                    if (isBdiDiff && !string.IsNullOrWhiteSpace(frmBdi))
                        SetFeedbackCodeAttribute(tr, clone, src, frmBdi);
                    ColorizeAttributes(tr, clone);

                    Extents3d? cloneExt = TryGetExtents(clone);
                    Point3d textPos;
                    if (cloneExt.HasValue)
                    {
                        textPos = new Point3d(
                            cloneExt.Value.MaxPoint.X + 50,
                            (cloneExt.Value.MinPoint.Y + cloneExt.Value.MaxPoint.Y) * 0.5,
                            clone.Position.Z);
                        occupied.Add(Inflate(cloneExt.Value, ExtraMargin));
                    }
                    else
                    {
                        textPos = new Point3d(targetPos.X + width * 0.5, targetPos.Y, targetPos.Z);
                    }

                    if (isBdiDiff)
                    {
                        double textHeight = Math.Max(25.0, height * 0.15);
                        using (var note = new DBText())
                        {
                            note.Position = textPos;
                            note.Height = textHeight;
                            note.TextString = HuNote;
                            note.Color = FeedbackColor;
                            try { note.Layer = FeedbackLayer; } catch { /* ignore */ }
                            ms.AppendEntity(note);
                            tr.AddNewlyCreatedDBObject(note, true);
                        }
                    }

                    result.PlacedCount++;
                    result.Rows.Add(ToRow(map, file, "PLACED",
                        isBdiDiff
                            ? $"FRM BDI={frmBdi} + {HuNote}"
                            : "Yellow copy"));
                }

                tr.Commit();
            }
        }

        private static bool IsFeedbackCandidate(AFCnFRMMapInfo m)
        {
            if (m == null) return false;
            return m.mappedResult == MAPPING_RESULT.BDI_UPDATED
                   || m.mappedResult == MAPPING_RESULT.BDI_UPDATE_ERROR
                   || m.mappedResult == MAPPING_RESULT.UT_MISMATCHED
                   || m.mappedResult == MAPPING_RESULT.NOT_MATCHED
                   || m.mappedResult == MAPPING_RESULT.BDI_LENGTH_ERROR;
        }

        private static bool IsBdiDiffResult(MAPPING_RESULT r) =>
            r == MAPPING_RESULT.BDI_UPDATED || r == MAPPING_RESULT.BDI_UPDATE_ERROR;

        private static void EnsureFeedbackLayer(Database db, Transaction tr)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(FeedbackLayer))
                return;

            lt.UpgradeOpen();
            using (var layer = new LayerTableRecord())
            {
                layer.Name = FeedbackLayer;
                layer.Color = FeedbackColor;
                lt.Add(layer);
                tr.AddNewlyCreatedDBObject(layer, true);
            }
        }

        private static List<Extents3d> CollectNozzleExtents(Transaction tr, BlockTableRecord ms)
        {
            var list = new List<Extents3d>();
            foreach (ObjectId id in ms)
            {
                if (!(tr.GetObject(id, OpenMode.ForRead) is BlockReference br))
                    continue;
                if (!IsNozzleInfoBlock(tr, br))
                    continue;
                Extents3d? e = TryGetExtents(br);
                if (e.HasValue)
                    list.Add(Inflate(e.Value, 50));
            }
            return list;
        }

        private static BlockReference FindSourceBlock(Transaction tr, BlockTableRecord ms, AFCnFRMMapInfo map)
        {
            long handle = map.cad?.BlockHandle ?? 0;
            if (handle > 0)
            {
                try
                {
                    Handle h = new Handle(handle);
                    ObjectId id = ms.Database.GetObjectId(false, h, 0);
                    if (!id.IsNull && tr.GetObject(id, OpenMode.ForRead) is BlockReference br)
                        return br;
                }
                catch
                {
                    // fall through to attribute match
                }
            }

            string ln = map.cad?.LN ?? string.Empty;
            string no = map.cad?.NO ?? string.Empty;
            foreach (ObjectId id in ms)
            {
                if (!(tr.GetObject(id, OpenMode.ForRead) is BlockReference br))
                    continue;
                if (!IsNozzleInfoBlock(tr, br))
                    continue;

                string aLn = GetAttr(tr, br, "LATERAL-NO");
                string aNo = GetAttr(tr, br, "NO");
                if (string.Equals(Sanitize(aLn), Sanitize(ln), StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(Sanitize(aNo), Sanitize(no), StringComparison.OrdinalIgnoreCase))
                    return br;
            }
            return null;
        }

        /// <summary>
        /// Dynamic/Anonymous 블록에서 br.Name 접근 시 eKeyNotFound가 나므로
        /// DynamicBlockTableRecord / BlockTableRecord 이름으로 안전 비교.
        /// </summary>
        private static bool IsNozzleInfoBlock(Transaction tr, BlockReference br)
        {
            string name = GetEffectiveBlockName(tr, br);
            return string.Equals(
                name,
                MLinkNozzleBlockValidator.StandardBlockName,
                StringComparison.OrdinalIgnoreCase);
        }

        private static string GetEffectiveBlockName(Transaction tr, BlockReference br)
        {
            if (br == null) return string.Empty;
            try
            {
                if (br.IsDynamicBlock)
                {
                    var dyn = (BlockTableRecord)tr.GetObject(br.DynamicBlockTableRecord, OpenMode.ForRead);
                    if (dyn != null && !string.IsNullOrEmpty(dyn.Name))
                        return dyn.Name;
                }
            }
            catch
            {
                // fall through
            }

            try
            {
                return br.Name ?? string.Empty;
            }
            catch
            {
                try
                {
                    var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                    return btr?.Name ?? string.Empty;
                }
                catch
                {
                    return string.Empty;
                }
            }
        }

        private static string GetAttr(Transaction tr, BlockReference br, string tag)
        {
            foreach (ObjectId id in br.AttributeCollection)
            {
                if (tr.GetObject(id, OpenMode.ForRead) is AttributeReference ar &&
                    string.Equals(ar.Tag, tag, StringComparison.OrdinalIgnoreCase))
                    return ar.TextString;
            }
            return string.Empty;
        }

        private static void SetBlockAttribute(Transaction tr, BlockReference br, string tag, string value)
        {
            AttributeReference ar = GetAttributeRef(tr, br, tag);
            if (ar == null)
                return;

            ar.UpgradeOpen();
            ar.TextString = value ?? string.Empty;
            ar.Color = FeedbackColor;
        }

        /// <summary>
        /// Feedback 복제 블록 — FRM BDI를 CODE(3번째/Bottom) 행 중앙에 배치.
        /// 긴 BDI가 3행 밖으로 나가지 않도록 좌·하향 보정 + 가운데 정렬.
        /// </summary>
        private static void SetFeedbackCodeAttribute(
            Transaction tr,
            BlockReference clone,
            BlockReference src,
            string frmBdi)
        {
            AttributeReference code = GetAttributeRef(tr, clone, "CODE");
            if (code == null)
                return;

            code.UpgradeOpen();
            code.TextString = frmBdi ?? string.Empty;
            code.Color = FeedbackColor;
            AlignCodeAttributeToBottomRow(tr, clone, src, code);
        }

        private static void AlignCodeAttributeToBottomRow(
            Transaction tr,
            BlockReference clone,
            BlockReference src,
            AttributeReference code)
        {
            if (code == null || clone == null)
                return;

            Extents3d? blockExt = TryGetBlockDefinitionExtents(tr, clone);
            if (!blockExt.HasValue)
                blockExt = TryGetExtents(clone);
            if (!blockExt.HasValue)
                return;

            double minX = blockExt.Value.MinPoint.X;
            double maxX = blockExt.Value.MaxPoint.X;
            double minY = blockExt.Value.MinPoint.Y;
            double maxY = blockExt.Value.MaxPoint.Y;
            double width = Math.Max(1.0, maxX - minX);
            double height = Math.Max(1.0, maxY - minY);
            double rowH = height / 3.0;

            // 3행 블록 — 하단(BDI/CODE) 행 중심 (블록 정의 좌표 → WCS)
            double localCenterX = (minX + maxX) * 0.5 - width * CodeRowLeftNudgeRatio;
            double localBottomRowY = minY + rowH * 0.5 - rowH * CodeRowDownNudgeRatio;
            var localPt = new Point3d(localCenterX, localBottomRowY, 0);
            Point3d worldPt = localPt.TransformBy(clone.BlockTransform);

            // 원본 CODE 위치가 있으면 그 높이·글자 크기 유지
            AttributeReference srcCode = src != null ? GetAttributeRef(tr, src, "CODE") : null;
            if (srcCode != null && srcCode.Height > 0)
                code.Height = srcCode.Height;

            code.HorizontalMode = TextHorizontalMode.TextCenter;
            code.VerticalMode = TextVerticalMode.TextVerticalMid;
            code.AlignmentPoint = worldPt;
            code.Position = worldPt;
        }

        private static Extents3d? TryGetBlockDefinitionExtents(Transaction tr, BlockReference br)
        {
            if (br == null)
                return null;

            try
            {
                ObjectId btrId = br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord;
                var btr = (BlockTableRecord)tr.GetObject(btrId, OpenMode.ForRead);
                if (btr == null || btr.Bounds == null)
                    return null;
                return btr.Bounds.Value;
            }
            catch
            {
                return null;
            }
        }

        private static AttributeReference GetAttributeRef(Transaction tr, BlockReference br, string tag)
        {
            if (br == null || string.IsNullOrEmpty(tag))
                return null;

            foreach (ObjectId id in br.AttributeCollection)
            {
                if (tr.GetObject(id, OpenMode.ForRead) is AttributeReference ar &&
                    string.Equals(ar.Tag, tag, StringComparison.OrdinalIgnoreCase))
                    return ar;
            }
            return null;
        }

        private static void ColorizeAttributes(Transaction tr, BlockReference br)
        {
            ApplyFeedbackColor(br);
            foreach (ObjectId id in br.AttributeCollection)
            {
                if (tr.GetObject(id, OpenMode.ForWrite) is AttributeReference ar)
                    ar.Color = FeedbackColor;
            }
        }

        private static void ApplyFeedbackColor(Entity ent)
        {
            if (ent == null) return;
            ent.Color = FeedbackColor;
        }

        private static Extents3d? TryGetExtents(Entity ent)
        {
            try
            {
                return ent.GeometricExtents;
            }
            catch
            {
                return null;
            }
        }

        private static Extents3d Inflate(Extents3d e, double m) =>
            new Extents3d(
                new Point3d(e.MinPoint.X - m, e.MinPoint.Y - m, e.MinPoint.Z),
                new Point3d(e.MaxPoint.X + m, e.MaxPoint.Y + m, e.MaxPoint.Z));

        private static bool IntersectsAny(Extents3d a, List<Extents3d> list)
        {
            foreach (Extents3d b in list)
            {
                if (a.MinPoint.X <= b.MaxPoint.X && a.MaxPoint.X >= b.MinPoint.X &&
                    a.MinPoint.Y <= b.MaxPoint.Y && a.MaxPoint.Y >= b.MinPoint.Y)
                    return true;
            }
            return false;
        }

        private static string Sanitize(string s) =>
            MLinkParsingHelper.SanitizeLateralOrBdiCode(s ?? string.Empty);

        private static VendorFeedbackRow ToRow(AFCnFRMMapInfo map, FileResult file, string status, string detail)
        {
            return new VendorFeedbackRow
            {
                CadFileName = file?.FileName ?? map?.CADFileName,
                LateralNumber = map?.cad?.LN,
                NozzleNumber = map?.cad?.NO,
                CadBdi = map?.cad?.AFC_BDI,
                FrmBdi = map?.frm?.BIMDESIGNINFO,
                Utility = map?.cad?.UT,
                MappingResult = map?.mappedResult.ToString(),
                CheckResult = map?.checkResult,
                RevitElementId = map?.frm?.COMPONENT_BIMID,
                BimGroupName = map?.frm?.BIM_GROUP_NAME,
                ConnectionTag = map?.frm?.CONNECTIONTAG,
                FeedbackStatus = status,
                FeedbackDetail = detail
            };
        }
    }

    /// <summary>벤더 Feedback Excel 1행.</summary>
    public class VendorFeedbackRow
    {
        public string CadFileName { get; set; }
        public string LateralNumber { get; set; }
        public string NozzleNumber { get; set; }
        public string CadBdi { get; set; }
        public string FrmBdi { get; set; }
        public string Utility { get; set; }
        public string MappingResult { get; set; }
        public string CheckResult { get; set; }
        public string RevitElementId { get; set; }
        public string BimGroupName { get; set; }
        public string ConnectionTag { get; set; }
        public string FeedbackStatus { get; set; }
        public string FeedbackDetail { get; set; }
        public string FeedbackDwgPath { get; set; }
    }
}
