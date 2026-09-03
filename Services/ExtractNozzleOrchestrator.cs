using System;
using System.Collections.Generic;
using System.IO;

using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;


namespace JExporter
{
    /// <summary>
    /// 출도·다른 벤더용 — FRM/target.xlsx 기반 출도 검수 Excel.
    /// AFC 설계 벤더 Feedback(DWG/Excel)은 CheckAFCData 명령 전용.
    /// </summary>
    public class ExtractNozzleOrchestrator
    {
        private readonly FrmDatabaseService _frmDb = new FrmDatabaseService();
        private readonly SqliteDataService _sqliteData = new SqliteDataService();
        private readonly DwgFileProcessor _dwgProcessor = new DwgFileProcessor();
        private readonly TargetExcelReader _targetReader = new TargetExcelReader();
        private readonly CadCheckResultExporter _excelExporter = new CadCheckResultExporter();

        public void Run(Document document, string project)
        {
            Logger.Configure();
            Logger.Info("==== ExtractNozzleToExcel 시작 ====");
            Logger.Info($"프로젝트 라인(명령 입력): {project}");

            Editor ed = document.Editor;
            string currentFilePath = document.Database.Filename;
            if (string.IsNullOrEmpty(currentFilePath))
            {
                CadEditorHelper.WriteEdAndLog(ed, "\n파일을 찾을 수 없습니다.");
                return;
            }

            string folderPath = Path.GetDirectoryName(currentFilePath);
            string[] dwgFiles = Directory.GetFiles(folderPath, "*.dwg");

            var targets = _targetReader.Read();
            Logger.Info($"[ExtractNozzle] target.xlsx 출도대상={targets.Count} EA, Project(명령)={project}");
            var files = new List<FileResult>();
            var floors = new HashSet<string>();
            int nProcessed = 1;

            if (!_frmDb.Open())
            {
                CadEditorHelper.WriteEdAndLog(ed, "[ERROR] CANNOT ACCESS FRM DATA HERE!!!");
                return;
            }
            Logger.Info("=== FRM OPEN OK!===");

            try
            {
                foreach (string filePath in dwgFiles)
                {
                    string nameOnly = Path.GetFileNameWithoutExtension(filePath) ?? string.Empty;
                    if (nameOnly.IndexOf("_SDS_Feedback_", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;

                    try
                    {
                        CadEditorHelper.WriteEdAndLog(ed, $">>>[{nProcessed++}/{dwgFiles.Length}] Processing file: {filePath} ");

                        var result = _dwgProcessor.Process(filePath, targets, _frmDb);
                        if (!result.IsSkipped)
                        {
                            if (!string.IsNullOrEmpty(result.Floor) && result.Floor != "Unknown")
                                floors.Add(result.Floor);
                            files.Add(result.File);
                        }
                    }
                    catch (Exception ex)
                    {
                        CadEditorHelper.WriteEdAndLog(ed, $"\nProcess 파일 처리 중 오류 발생: {filePath}\n{ex.Message}\n{ex.StackTrace}");
                    }
                }

                if (files.Count > 0)
                {
                    Logger.Info(
                        $"[ExtractNozzle] 엑셀 Export 시작 — Project={project}, Floors=[{string.Join(", ", floors)}], Files={files.Count}");
                    var eqpPocs = _frmDb.GetObjectPocData(project);
                    var eqpCodes = _frmDb.GetEquipmentCodes(project);
                    var jbammNozzles = new List<JBAMM_NOZ_RAW_DATA>();
                    var modelingResults = new List<MODELING_RESULT_DATA>();

                    try
                    {
                        jbammNozzles = _sqliteData.GetJBAMMData(project);
                        modelingResults = _sqliteData.GetHUResultData(project);
                    }
                    catch (Exception e)
                    {
                        Logger.Info($"SQlite Exception {e.Message} {e.Source}");
                    }

                    _excelExporter.Export(new ExcelExportContext
                    {
                        Project = project,
                        Floor = floors.Count > 0 ? string.Join(", ", floors) : "Unknown",
                        Targets = targets,
                        EqpPocs = eqpPocs,
                        EqpCodes = eqpCodes,
                        JbammNozzles = jbammNozzles,
                        ModelingResults = modelingResults
                    }, files);
                }
            }
            finally
            {
                _frmDb.Dispose();
            }

            CadEditorHelper.WriteEdAndLog(ed, ">>> 모든 작업이 완료되었습니다!");
        }
    }
}
