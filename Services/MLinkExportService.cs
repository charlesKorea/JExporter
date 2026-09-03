using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Newtonsoft.Json;


namespace JExporter
{
    /// <summary>
    /// M-Link DTO Export 결과.
    /// </summary>
    public class MLinkExportResult
    {
        public bool Success { get; set; }
        public int Count { get; set; }
        public string FilePath { get; set; }
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// M-Link Design Payload 를 JSON으로 직렬화하여 지정 경로에 저장하는 서비스.
    /// </summary>
    public class MLinkExportService
    {
        /// <summary>내보내기 파일명 접두사. 실제 파일명은 타임스탬프가 붙는다.</summary>
        public const string FileNamePrefix = "MLink_DesignData";

        private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include
        };

        /// <summary>
        /// MLinkDesignPayload 를 JSON(Indented)으로 직렬화하여 저장한다.
        /// </summary>
        public MLinkExportResult Export(MLinkDesignPayload payload, string exportDirectory)
        {
            payload = payload ?? new MLinkDesignPayload();
            int count = (payload.StandaloneNozzles?.Count ?? 0) + (payload.NewPipes?.Count ?? 0);
            var result = new MLinkExportResult { Count = count };

            if (string.IsNullOrWhiteSpace(exportDirectory))
            {
                result.Success = false;
                result.ErrorMessage = "내보내기 경로가 지정되지 않았습니다.";
                Logger.Error("[Step 4/4] Export 실패 — {Error}", result.ErrorMessage);
                return result;
            }

            try
            {
                Logger.Info(
                    "[Step 4/4] JSON 직렬화 시작 — Standalone={Noz}, NewPipes={Pipe}, 경로={ExportDir}",
                    payload.StandaloneNozzles?.Count ?? 0,
                    payload.NewPipes?.Count ?? 0,
                    exportDirectory);

                Directory.CreateDirectory(exportDirectory);

                string fileName = $"{FileNamePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
                string filePath = Path.Combine(exportDirectory, fileName);

                payload.RecalcActionCounts();
                string json = JsonConvert.SerializeObject(payload, SerializerSettings);
                File.WriteAllText(filePath, json);

                var fileInfo = new FileInfo(filePath);
                result.Success = true;
                result.FilePath = filePath;

                Logger.Info(
                    "[Step 4/4] Export 완료 — {FilePath} (Standalone+Pipe={Count} EA, {SizeBytes} bytes)",
                    filePath,
                    result.Count,
                    fileInfo.Length);
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                Logger.Error(ex, "[Step 4/4] Export 실패 — 경로={ExportDir}", exportDirectory);
            }

            return result;
        }

        /// <summary>하위 호환 — Standalone 노즐 리스트만 Export.</summary>
        public MLinkExportResult Export(IList<MLinkAutoDesignDTO> nozzles, string exportDirectory)
        {
            return Export(new MLinkDesignPayload
            {
                StandaloneNozzles = nozzles != null
                    ? new List<MLinkAutoDesignDTO>(nozzles)
                    : new List<MLinkAutoDesignDTO>()
            }, exportDirectory);
        }

        /// <summary>
        /// BIM Group(Revit 파일명) 기준으로 JSON을 분할 저장한다.
        /// </summary>
        public IList<MLinkExportResult> ExportByRevitFile(MLinkDesignPayload payload, string exportDirectory)
        {
            payload = payload ?? new MLinkDesignPayload();
            var results = new List<MLinkExportResult>();

            string KeyOf(MLinkAutoDesignDTO n) =>
                string.IsNullOrWhiteSpace(n?.FrmBimGroupName) ? "UNMAPPED" : n.FrmBimGroupName.Trim();

            var nozzleGroups = (payload.StandaloneNozzles ?? new List<MLinkAutoDesignDTO>())
                .Where(n => n != null)
                .GroupBy(KeyOf, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            var pipeGroups = new Dictionary<string, List<MLinkPipeDTO>>(StringComparer.OrdinalIgnoreCase);
            foreach (MLinkPipeDTO p in payload.NewPipes ?? new List<MLinkPipeDTO>())
            {
                if (p == null) continue;
                var childMap = (p.ChildNozzles ?? new List<MLinkAutoDesignDTO>())
                    .Where(c => c != null)
                    .GroupBy(KeyOf, StringComparer.OrdinalIgnoreCase);

                if (!childMap.Any())
                {
                    if (!pipeGroups.ContainsKey("UNMAPPED")) pipeGroups["UNMAPPED"] = new List<MLinkPipeDTO>();
                    pipeGroups["UNMAPPED"].Add(ClonePipe(p, new List<MLinkAutoDesignDTO>()));
                    continue;
                }

                foreach (var g in childMap)
                {
                    if (!pipeGroups.ContainsKey(g.Key)) pipeGroups[g.Key] = new List<MLinkPipeDTO>();
                    pipeGroups[g.Key].Add(ClonePipe(p, g.ToList()));
                }
            }

            var keys = new HashSet<string>(nozzleGroups.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (string key in pipeGroups.Keys) keys.Add(key);

            foreach (string group in keys)
            {
                var one = new MLinkDesignPayload
                {
                    SchemaVersion = payload.SchemaVersion,
                    IntentMode = payload.IntentMode,
                    Project = payload.Project,
                    OriginAlignment = payload.OriginAlignment,
                    StandaloneNozzles = nozzleGroups.ContainsKey(group) ? nozzleGroups[group] : new List<MLinkAutoDesignDTO>(),
                    NewPipes = pipeGroups.ContainsKey(group) ? pipeGroups[group] : new List<MLinkPipeDTO>(),
                    Warnings = new List<MLinkExportWarning>()
                };
                one.RecalcActionCounts();

                string safe = SanitizeFileName(group);
                string pref = $"{FileNamePrefix}_{safe}";
                MLinkExportResult r = ExportWithPrefix(one, exportDirectory, pref);
                results.Add(r);
            }

            return results;
        }

        private MLinkExportResult ExportWithPrefix(MLinkDesignPayload payload, string exportDirectory, string fileNamePrefix)
        {
            payload = payload ?? new MLinkDesignPayload();
            int count = (payload.StandaloneNozzles?.Count ?? 0) + (payload.NewPipes?.Count ?? 0);
            var result = new MLinkExportResult { Count = count };
            if (string.IsNullOrWhiteSpace(exportDirectory))
            {
                result.Success = false;
                result.ErrorMessage = "내보내기 경로가 지정되지 않았습니다.";
                return result;
            }

            try
            {
                Directory.CreateDirectory(exportDirectory);
                string fileName = $"{fileNamePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
                string filePath = Path.Combine(exportDirectory, fileName);
                string json = JsonConvert.SerializeObject(payload, SerializerSettings);
                File.WriteAllText(filePath, json);
                result.Success = true;
                result.FilePath = filePath;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
            }
            return result;
        }

        private static string SanitizeFileName(string name)
        {
            string t = string.IsNullOrWhiteSpace(name) ? "UNMAPPED" : name.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
                t = t.Replace(c, '_');
            return t.Replace(' ', '_');
        }

        private static MLinkPipeDTO ClonePipe(MLinkPipeDTO src, List<MLinkAutoDesignDTO> children)
        {
            return new MLinkPipeDTO
            {
                LateralNumber = src.LateralNumber,
                Utility = src.Utility,
                Size = src.Size,
                Vertices = src.Vertices != null ? new List<MLinkPointDTO>(src.Vertices) : new List<MLinkPointDTO>(),
                ChildNozzles = children ?? new List<MLinkAutoDesignDTO>(),
                ActionType = src.ActionType,
                ChangeKind = src.ChangeKind,
                MappingResult = src.MappingResult,
                ChangeDetail = src.ChangeDetail
            };
        }
    }
}
