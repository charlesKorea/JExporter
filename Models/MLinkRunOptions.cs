namespace JExporter
{
    public enum MLinkExtractionMode
    {
        Full,
        ChangedOnly
    }

    public enum UiLanguage
    {
        Korean,
        Chinese
    }

    public class MLinkRunOptions
    {
        public string Project { get; set; } = "X1";
        public bool FolderScope { get; set; }
        public MLinkExportPathMode ExportPathMode { get; set; } = MLinkExportPathMode.CadFileDirectory;
        public MLinkExtractionMode ExtractionMode { get; set; } = MLinkExtractionMode.ChangedOnly;
        public bool ExportRawFrmCompareExcel { get; set; }
    }
}
