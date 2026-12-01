using System;
using System.IO;
using System.Reflection;

using JLic;

namespace JExporter
{
    /// <summary>
    /// DDWHelper(DdwHelperLicense)·PocTrace 와 같은 JLic.Core VerifyAnyApp 를 쓴다.
    /// 앱 코드는 PT. 기존 발급 목록의 AL 도 통과시킨다.
    /// 자체 검사·만료일 하드코딩·우회 코드는 두지 않는다.
    /// </summary>
    public static class JExporterLicense
    {
        public const string AppCode = "PT";
        public static readonly string[] AcceptedAppCodes = { "PT", "AL" };

        public static LicenseResult Current { get; private set; }

        public static bool IsLicensed => Current != null && Current.Success;

        /// <summary>
        /// JExporter.dll 옆 Lic\jlab.lic.
        /// AutoCAD 안에서는 BaseDirectory 가 acad.exe 폴더이고, Costura 로 병합된 JLic.Core 는
        /// 자기 위치를 모르므로 경로를 직접 넘긴다.
        /// </summary>
        public static string DefaultLicensePath
        {
            get
            {
                string dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(dir))
                    dir = AppDomain.CurrentDomain.BaseDirectory;
                return Path.Combine(dir, "Lic", LicensePaths.DefaultFileName);
            }
        }

        public static LicenseResult Verify()
        {
            return Verify(DefaultLicensePath);
        }

        /// <summary>경로를 직접 지정해 같은 검증을 한다. 테스트와 진단용.</summary>
        public static LicenseResult Verify(string licensePath)
        {
            Current = LicenseApi.VerifyAnyApp(AcceptedAppCodes, licensePath);
            return Current;
        }

        /// <summary>
        /// 이번 AutoCAD 세션에서 이미 통과했으면 다시 읽지 않는다.
        /// 실패했으면 매번 다시 검증해 lic 를 넣은 뒤 AutoCAD 재시작 없이 쓸 수 있게 한다.
        /// </summary>
        public static LicenseResult EnsureVerified()
        {
            if (IsLicensed)
                return Current;

            LicenseResult result = Verify();
            if (result.Success)
                Logger.StartupInfo("License", $"License ok user={result.UserName} group={result.Group}");
            else
                Logger.StartupWarn("License", $"License failed: {result.ErrorCode} {result.Error} ({DefaultLicensePath})");
            return result;
        }
    }
}
