using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

using Autodesk.AutoCAD.DatabaseServices;


namespace JExporter
{
    public class CadBlockExtractor
    {
        /// <summary>
        /// Model Space에서 Nozzle Info 블록을 추출한다.
        /// M-Link DTO는 표준 블록만 생성하며, 레거시 모델은 기존과 동일하게 모든 Nozzle Info 블록을 포함한다.
        /// </summary>
        public void Extract(Database database, FileResult file)
        {
            Stopwatch sw = Stopwatch.StartNew();

            var mlinkNozzles = new List<MLinkAutoDesignDTO>();
            var cadBlocks = new List<AFCBlockNozzleInfo>();
            int totalNozzleBlockCount = 0;
            int standardBlockCount = 0;
            int skippedBlockCount = 0;

            //Logger.Info("[Step 1/4] Nozzle Info 블록 스캔 시작 — 파일: {FileName}", file.FileName);

            using (Transaction tr = database.TransactionManager.StartTransaction())
            {
                BlockTable bt = (BlockTable)tr.GetObject(database.BlockTableId, OpenMode.ForRead);
                BlockTableRecord modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                foreach (ObjectId objId in modelSpace)
                {
                    Entity ent = tr.GetObject(objId, OpenMode.ForRead) as Entity;

                    if (!(ent is BlockReference blockRef))
                        continue;

                    if (blockRef.Name != MLinkNozzleBlockValidator.StandardBlockName)
                        continue;

                    totalNozzleBlockCount++;
                    //Logger.Info(
                    //    "[Step 1/4] Nozzle Info 블록 발견 (#{Index}) — Handle={Handle}, 위치=({X:F2}, {Y:F2})",
                    //    totalNozzleBlockCount,
                    //    blockRef.Handle,
                    //    blockRef.Position.X,
                    //    blockRef.Position.Y);

                    if (blockRef.AttributeCollection.Count == 0)
                    {
                        skippedBlockCount++;
                        Logger.Warning(
                            "[Step 1/4] 비표준 블록 스킵 (#{Index}) — 속성(Attribute) 없음, Handle={Handle}",
                            totalNozzleBlockCount,
                            blockRef.Handle);
                        continue;
                    }

                    var attributes = ReadAttributes(tr, blockRef);
                    //Logger.Info(
                    //    "[Step 1/4] 블록 #{Index} 속성 {Count}개 읽음: [{Tags}]",
                    //    totalNozzleBlockCount,
                    //    attributes.Count,
                    //    string.Join(", ", attributes.Keys));

                    if (!MLinkNozzleBlockValidator.IsStandardNozzleBlock(blockRef.Name, attributes, out string skipReason))
                    {
                        skippedBlockCount++;
                        Logger.Warning(
                            "[Step 1/4] 비표준 블록 스킵 (#{Index}) — {Reason}, Handle={Handle}",
                            totalNozzleBlockCount,
                            skipReason,
                            blockRef.Handle);
                        continue;
                    }

                    var missingRecommended = MLinkNozzleBlockValidator.GetMissingRecommendedTags(attributes);
                    if (missingRecommended.Count > 0)
                    {
                        Logger.Warning(
                            "[Step 1/4] 블록 #{Index} 권장 속성 누락: [{Tags}] — DTO 생성은 계속 진행",
                            totalNozzleBlockCount,
                            string.Join(", ", missingRecommended));
                    }

                    // 1) M-Link 표준 DTO 추출 (2D: PosX/Y만, BDI/NozzleNumber 중심)
                    var dto = BuildMLinkDto(blockRef, attributes, file.FileName);

                    if (IsPipeStartMarker(dto.NozzleNumber))
                    {
                        if (file.MLinkPipeStartList == null)
                            file.MLinkPipeStartList = new List<MLinkAutoDesignDTO>();
                        file.MLinkPipeStartList.Add(dto);
                        standardBlockCount++;

                        //Logger.Info(
                        //    "[Step 2/4] PIPE_START 마커 (#{Index}) — Lateral={Lateral}, BDI={BDI}, Pos=({X:F2}, {Y:F2}) — 노즐 목록 제외",
                        //    standardBlockCount,
                        //    dto.LateralNumber,
                        //    dto.BDI,
                        //    dto.PosX,
                        //    dto.PosY);
                    }
                    else
                    {
                        mlinkNozzles.Add(dto);
                        standardBlockCount++;

                        //Logger.Info(
                        //    "[Step 2/4] DTO 생성 (#{Index}) — BDI={BDI}, NozzleNumber={No}, Pos=({X:F2}, {Y:F2}), Size={Size}mm",
                        //    standardBlockCount,
                        //    dto.BDI,
                        //    dto.NozzleNumber,
                        //    dto.PosX,
                        //    dto.PosY,
                        //    dto.Size);
                    }

                    // 2) 하위호환: 기존 엑셀 검수 로직이 사용하는 레거시 모델로 변환
                    cadBlocks.Add(MapToLegacy(dto, blockRef));
                }

                tr.Commit();
            }

            file.MLinkNozzleList = mlinkNozzles;
            file.CADBlockList = cadBlocks;

            sw.Stop();
            Logger.Info(
                "[Step 1-2/4] 추출 완료 — 파일={FileName}, Nozzle Info 총 {Total}개, 표준 {Standard}개, 비표준 스킵 {Skipped}개, " +
                "M-Link DTO {DtoCount} EA, 레거시 {LegacyCount} EA, {ElapsedMs}ms",
                file.FileName,
                totalNozzleBlockCount,
                standardBlockCount,
                skippedBlockCount,
                mlinkNozzles.Count,
                cadBlocks.Count,
                sw.ElapsedMilliseconds);

            file.MLinkTotalNozzleBlockCount = totalNozzleBlockCount;
            file.MLinkStandardBlockCount = standardBlockCount;
        }

        /// <summary>
        /// 블록의 속성 컬렉션을 Tag → Value 사전으로 읽어들인다.
        /// </summary>
        private static Dictionary<string, string> ReadAttributes(Transaction tr, BlockReference blockRef)
        {
            var attributes = new Dictionary<string, string>();

            foreach (ObjectId attId in blockRef.AttributeCollection)
            {
                if (tr.GetObject(attId, OpenMode.ForRead) is AttributeReference attRef)
                {
                    attributes[attRef.Tag] = attRef.TextString;
                }
                else
                {
                    Logger.Warning("Nozzle Info 블록에서 속성 참조를 읽을 수 없음 — Handle={Handle}", blockRef.Handle);
                }
            }

            return attributes;
        }

        /// <summary>
        /// 블록 참조 + 속성 사전으로부터 M-Link 표준 DTO를 생성한다.
        /// 2D 도면 기준: PosX/Y만 추출, PosZ/Rotation/EquipmentTag 제외.
        /// </summary>
        private static MLinkAutoDesignDTO BuildMLinkDto(BlockReference blockRef, Dictionary<string, string> attributes, string fileName)
        {
            string rawCode = GetAttribute(attributes, "CODE");
            string rawSize = GetAttribute(attributes, "SIZE");

            return new MLinkAutoDesignDTO
            {
                BDI = MLinkParsingHelper.SanitizeLateralOrBdiCode(rawCode),
                LateralNumber = MLinkParsingHelper.SanitizeLateralOrBdiCode(GetAttribute(attributes, "LATERAL-NO")),
                Utility = GetAttribute(attributes, "UT")?.Trim(),
                NozzleNumber = GetAttribute(attributes, "NO")?.Trim(),
                Size = MLinkParsingHelper.ParseSizeToMm(rawSize),
                PosX = MLinkParsingHelper.SafeCoordinate(blockRef.Position.X),
                PosY = MLinkParsingHelper.SafeCoordinate(blockRef.Position.Y),
                SourceAttributes = attributes,
                SourceFileName = fileName
            };
        }

        /// <summary>NO 속성이 PIPE_START 이면 증설 배관 마커(노즐 아님).</summary>
        public static bool IsPipeStartMarker(string nozzleNumber)
        {
            return string.Equals(nozzleNumber?.Trim(), MLinkPipeExtractor.PipeStartMarkerNo, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// M-Link DTO를 기존 검수 로직용 레거시 모델(AFCBlockNozzleInfo)로 변환한다.
        /// </summary>
        private static AFCBlockNozzleInfo MapToLegacy(MLinkAutoDesignDTO dto, BlockReference blockRef)
        {
            string rawSize = GetAttribute(dto.SourceAttributes, "SIZE");

            var legacy = new AFCBlockNozzleInfo
            {
                PositionX = System.Math.Round(dto.PosX, 0),
                PositionY = System.Math.Round(dto.PosY, 0),
                PositionZ = System.Math.Round(MLinkParsingHelper.SafeCoordinate(blockRef.Position.Z), 0),
                Attributes = dto.SourceAttributes,
                LN = dto.LateralNumber,
                UT = dto.Utility,
                NO = dto.NozzleNumber,
                blockReference = blockRef,
                BlockHandle = blockRef.Handle.Value
            };

            if (rawSize != null)
            {
                legacy.Size = rawSize;
                legacy.SizeInch = SlpmCalculator.MMConvertInch(rawSize);
            }

            legacy.AFC_BDI = dto.BDI;
            legacy.FRM_BDI = dto.BDI;

            if (legacy.AFC_BDI == "-")
            {
                legacy.AFC_BDI = "SPARE";
                legacy.FRM_BDI = "SPARE";
            }
            else if (StringHelper.IsStringContains(legacy.AFC_BDI, "("))
            {
                legacy.FRM_BDI = MLinkParsingHelper.StripAfterParenthesis(legacy.AFC_BDI);
            }

            return legacy;
        }

        private static string GetAttribute(Dictionary<string, string> attributes, string tag)
        {
            return attributes != null && attributes.TryGetValue(tag, out string value) ? value : null;
        }
    }
}
