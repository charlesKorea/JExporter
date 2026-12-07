namespace JExporter
{
    /// <summary>CheckAFCData 실행 옵션 (파일/폴더 + Line).</summary>
    public class CheckAfcRunOptions
    {
        public string Project { get; set; } = "X1";
        public bool FolderScope { get; set; }
        /// <summary>FRM 대조 결과 HTML 리포트(파일별 지도·표·Excel 다운로드) 생성.</summary>
        public bool ExportHtmlReport { get; set; } = true;
    }
}
