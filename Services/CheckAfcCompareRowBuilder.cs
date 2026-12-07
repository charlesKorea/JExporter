using System.Collections.Generic;
using System.Linq;

namespace JExporter
{
    public static class CheckAfcCompareRowBuilder
    {
        public static CheckAfcHtmlFileSection FromFileResult(FileResult file)
        {
            var section = new CheckAfcHtmlFileSection
            {
                FileName = file?.FileName,
                FilePath = file?.FilePath,
                Skipped = false
            };

            if (file?.MapInfoList == null)
                return section;

            foreach (AFCnFRMMapInfo map in file.MapInfoList)
            {
                if (map?.cad == null)
                    continue;

                string kind = CheckAfcCompareKind.Classify(map);
                section.Rows.Add(new CheckAfcCompareRowDto
                {
                    CadFile = file.FileName,
                    Lateral = map.cad.LN,
                    Nozzle = map.cad.NO,
                    CadBdi = map.cad.AFC_BDI,
                    FrmBdi = map.frm?.BIMDESIGNINFO,
                    Utility = map.cad.UT,
                    MappingResult = map.mappedResult.ToString(),
                    CheckResult = map.checkResult,
                    Kind = kind,
                    KindLabelKo = CheckAfcCompareKind.LabelKo(kind),
                    KindLabelZh = CheckAfcCompareKind.LabelZh(kind),
                    PosX = map.cad.PositionX,
                    PosY = map.cad.PositionY,
                    IsTarget = map.isTarget,
                    CadNote = map.textOnCAD
                });
            }

            return section;
        }

        public static CheckAfcHtmlReport BuildReport(string project, IEnumerable<CheckAfcHtmlFileSection> files)
        {
            return new CheckAfcHtmlReport
            {
                Project = project ?? "X1",
                GeneratedAt = System.DateTime.Now,
                Files = files?.ToList() ?? new List<CheckAfcHtmlFileSection>()
            };
        }
    }
}