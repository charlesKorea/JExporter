using System;
using System.Collections.Generic;
using System.IO;

using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;


namespace JExporter
{
    public class DwgProcessResult
    {
        public bool IsSkipped { get; set; }
        public FileResult File { get; set; }
        public string Floor { get; set; }
    }

    public class DwgFileProcessor
    {
        private readonly CadBlockExtractor _cadBlockExtractor = new CadBlockExtractor();
        private readonly CadFrmMapper _cadFrmMapper = new CadFrmMapper();

        /// <summary>
        /// DWG 추출 + FRM 매핑.
        /// activeDocument가 있고 경로가 동일하면 ReadDwgFile 대신 Active DB를 사용해
        /// eFileSharingViolation을 피한다.
        /// </summary>
        public DwgProcessResult Process(
            string filePath,
            IList<TargetEQPInfo> targets,
            FrmDatabaseService frmDb,
            bool requireKnownFloor = true,
            Document activeDocument = null)
        {
            var file = new FileResult
            {
                FileName = Path.GetFileNameWithoutExtension(filePath),
                FilePath = filePath
            };

            var floor = FloorResolver.GetFloorData(file.FileName);
            if (requireKnownFloor && floor == "Unknown")
            {
                Logger.Info($"Error Floor! SKIP!! - {file.FileName}");
                return new DwgProcessResult { IsSkipped = true };
            }

            bool useActive = activeDocument != null &&
                             !string.IsNullOrWhiteSpace(activeDocument.Database?.Filename) &&
                             string.Equals(
                                 Path.GetFullPath(activeDocument.Database.Filename),
                                 Path.GetFullPath(filePath),
                                 StringComparison.OrdinalIgnoreCase);

            if (useActive)
            {
                Logger.Info("[DwgProcessor] Active Document DB 사용 — {Path}", filePath);
                using (activeDocument.LockDocument())
                {
                    _cadBlockExtractor.Extract(activeDocument.Database, file);
                }
            }
            else
            {
                using (Database db = new Database(false, true))
                {
                    // 다른 세션/잠금 대비 — ReadWrite + allowOpenOnReadOnly
                    db.ReadDwgFile(filePath, FileShare.ReadWrite, true, string.Empty);
                    db.CloseInput(true);
                    _cadBlockExtractor.Extract(db, file);
                }
            }

            frmDb.LoadNozzleData(file);
            _cadFrmMapper.Map(file, targets ?? new List<TargetEQPInfo>());

            return new DwgProcessResult
            {
                IsSkipped = false,
                File = file,
                Floor = floor
            };
        }
    }
}
