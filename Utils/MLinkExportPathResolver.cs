using System.IO;
using System.Reflection;

namespace JExporter
{
    /// <summary>
    /// M-Link JSON 내보내기 경로를 모드에 따라 결정한다.
    /// </summary>
    public static class MLinkExportPathResolver
    {
        /// <summary>
        /// 선택된 모드에 따라 내보내기 디렉터리를 반환한다.
        /// </summary>
        public static string Resolve(MLinkExportPathMode mode, string cadFilePath)
        {
            switch (mode)
            {
                case MLinkExportPathMode.CadFileDirectory:
                    if (string.IsNullOrWhiteSpace(cadFilePath))
                        return null;
                    return Path.GetDirectoryName(cadFilePath);

                case MLinkExportPathMode.DllDirectory:
                    return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

                default:
                    return null;
            }
        }

        /// <summary>모드에 대한 사용자 표시용 설명.</summary>
        public static string Describe(MLinkExportPathMode mode)
        {
            switch (mode)
            {
                case MLinkExportPathMode.CadFileDirectory:
                    return "CAD 도면 폴더";
                case MLinkExportPathMode.DllDirectory:
                    return "DLL 폴더";
                default:
                    return mode.ToString();
            }
        }
    }
}
