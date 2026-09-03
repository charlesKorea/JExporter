namespace JExporter
{
    /// <summary>
    /// M-Link DTO JSON 내보내기 경로 선택 모드.
    /// </summary>
    public enum MLinkExportPathMode
    {
        /// <summary>현재 열린 CAD(DWG) 파일이 위치한 폴더.</summary>
        CadFileDirectory,

        /// <summary>JExporter DLL이 위치한 폴더.</summary>
        DllDirectory
    }
}
