using System;
using System.IO;
using System.Linq;
using System.Reflection;

using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;

using Application = Autodesk.AutoCAD.ApplicationServices.Application;
using Exception = System.Exception;

[assembly: ExtensionApplication(typeof(JExporter.JExporterApplication))]
[assembly: CommandClass(typeof(JExporter.ExtractNozzleCommand))]

namespace JExporter
{
    /// <summary>
    /// NETLOAD 시 어셈블리 로드·명령 등록 상태를 로그 파일에 기록한다.
    /// </summary>
    public class JExporterApplication : IExtensionApplication
    {
        private static bool _handlersRegistered;
        private static bool _hubShownAfterLoad;

        static JExporterApplication()
        {
            RegisterDiagnosticHandlers();
            LogAssemblyLoadStart();
        }

        public void Initialize()
        {
            try
            {
                Logger.ConfigureIfNeeded();
                Logger.StartupInfo("NETLOAD", "=== JExporter Initialize 시작 ===");
                Logger.StartupInfo("NETLOAD", $"빌드 대상 AutoCAD: {BuildTargetAcadYear}");
                Logger.StartupInfo("NETLOAD", $"로그 파일: {Logger.LogFilePath}");
                Logger.StartupInfo("NETLOAD", $"어셈블리: {Assembly.GetExecutingAssembly().FullName}");
                Logger.StartupInfo("NETLOAD", $"DLL 경로: {Assembly.GetExecutingAssembly().Location}");
                Logger.StartupInfo("NETLOAD", $".NET 버전: {Environment.Version}");
                Logger.StartupInfo("NETLOAD", $"AutoCAD BaseDirectory: {AppDomain.CurrentDomain.BaseDirectory}");
                Logger.StartupInfo("NETLOAD", $"현재 작업 디렉터리: {Environment.CurrentDirectory}");

                var commandMethods = typeof(ExtractNozzleCommand)
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(m => m.GetCustomAttributes(typeof(CommandMethodAttribute), false).Length > 0)
                    .Select(m => ((CommandMethodAttribute)m.GetCustomAttributes(typeof(CommandMethodAttribute), false)[0]).GlobalName)
                    .ToList();

                Logger.StartupInfo("NETLOAD", $"어셈블리 버전: {Assembly.GetExecutingAssembly().GetName().Version}");
                Logger.StartupInfo("NETLOAD", $"CommandClass: ExtractNozzleCommand — CommandMethod {commandMethods.Count}개");
                Logger.StartupInfo("NETLOAD", $"등록 명령: {string.Join(", ", commandMethods)}");

                var ed = Application.DocumentManager.MdiActiveDocument?.Editor;
                if (ed != null)
                {
                    ed.WriteMessage(
                        $"\n[JExporter] 로드 완료 (빌드: AutoCAD {BuildTargetAcadYear}). 로그: {Logger.LogFilePath}\n[JExporter] 명령: LoadForm, JExporterHub\n");
                }
                else
                {
                    Logger.StartupWarn("NETLOAD", "MdiActiveDocument/Editor 없음 — 명령줄 메시지 생략 (로그 파일만 확인)");
                }

                Logger.StartupInfo("NETLOAD", "=== JExporter Initialize 완료 ===");
                TryOpenHubOnLoad();
            }
            catch (Exception ex)
            {
                Logger.StartupError("NETLOAD", "Initialize 중 예외 발생", ex);

                try
                {
                    Application.DocumentManager.MdiActiveDocument?.Editor
                        ?.WriteMessage($"\n[JExporter] Initialize 오류 — 로그 확인: {Logger.LogFilePath}\n");
                }
                catch
                {
                    // ignore
                }

                throw;
            }
        }

        public void Terminate()
        {
            Logger.StartupInfo("NETLOAD", "=== JExporter Terminate (언로드) ===");
        }

        /// <summary>컴파일 구성(ACAD_2021 / ACAD_2024)에 따른 대상 CAD 연도.</summary>
        internal static string BuildTargetAcadYear
        {
            get
            {
#if ACAD_2024
                return "2024";
#elif ACAD_2021
                return "2021";
#else
                return "2021(default)";
#endif
            }
        }

        private static void RegisterDiagnosticHandlers()
        {
            if (_handlersRegistered)
                return;

            _handlersRegistered = true;

            AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        }

        private static void LogAssemblyLoadStart()
        {
            try
            {
                Logger.StartupInfo("NETLOAD", "=== JExporter 어셈블리 static 초기화 ===");
            }
            catch (Exception ex)
            {
                // Logger 자체 실패 시 최후 수단
                try
                {
                    string fallback = Path.Combine(
                        Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? Environment.CurrentDirectory,
                        "JExporter_BOOTSTRAP_ERROR.txt");
                    File.AppendAllText(fallback,
                        $"{DateTime.Now:O} static init failed: {ex}\r\n");
                }
                catch
                {
                    // ignore
                }
            }
        }

        private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
        {
            Logger.StartupWarn("AssemblyResolve", $"누락된 어셈블리 요청: {args.Name}");

            try
            {
                string dllDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(dllDirectory))
                    return null;

                string simpleName = new AssemblyName(args.Name).Name + ".dll";
                string candidate = Path.Combine(dllDirectory, simpleName);
                if (System.IO.File.Exists(candidate))
                {
                    Logger.StartupInfo("AssemblyResolve", $"로컬 DLL에서 로드: {candidate}");
                    return Assembly.LoadFrom(candidate);
                }

                Logger.StartupWarn("AssemblyResolve", $"로컬에 없음: {candidate}");
            }
            catch (Exception ex)
            {
                Logger.StartupError("AssemblyResolve", $"해결 시도 실패: {args.Name}", ex);
            }

            return null;
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            Logger.StartupError(
                "UnhandledException",
                $"IsTerminating={e.IsTerminating}",
                ex ?? new Exception(e.ExceptionObject?.ToString() ?? "unknown"));
        }

        private static void TryOpenHubOnLoad()
        {
            if (_hubShownAfterLoad) return;
            _hubShownAfterLoad = true;
            try
            {
                if (Application.DocumentManager.MdiActiveDocument == null)
                    return;

                ExtractNozzleCommand.ShowMainHubForm();
            }
            catch (Exception ex)
            {
                Logger.StartupWarn("NETLOAD", $"허브 자동 오픈 실패: {ex.Message}");
            }
        }
    }
}
