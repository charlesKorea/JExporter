using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace JExporter
{
    /// <summary>
    /// Serilog 없이 DLL 옆 Logs 폴더에 파일로만 기록한다.
    /// </summary>
    public static class Logger
    {
        private static readonly object Sync = new object();
        private static string _logFilePath;

        /// <summary>현재 로그 파일 전체 경로 (DLL 옆 Logs 폴더).</summary>
        public static string LogFilePath
        {
            get
            {
                EnsureLogPath();
                return _logFilePath;
            }
        }

        /// <summary>명령 실행 전 로그 경로 준비 (호환용 no-op).</summary>
        public static void Configure() => ConfigureIfNeeded();

        /// <summary>NETLOAD/명령 진입 시 로그 경로만 준비 (Serilog 미사용).</summary>
        public static void ConfigureIfNeeded(bool forceSerilog = false)
        {
            EnsureLogPath();
        }

        /// <summary>NETLOAD/부팅 단계 로그.</summary>
        public static void StartupInfo(string phase, string message)
            => WriteBootstrap("INFO", phase, message);

        public static void StartupWarn(string phase, string message)
            => WriteBootstrap("WARN", phase, message);

        public static void StartupError(string phase, string message, Exception ex = null)
            => WriteBootstrap("ERROR", phase, message, ex);

        public static void Info(string message)
            => WriteBootstrap("INFO", "App", message);

        public static void Info(string template, params object[] args)
            => Info(FormatTemplate(template, args));

        public static void Warning(string message)
            => WriteBootstrap("WARN", "App", message);

        public static void Warning(string template, params object[] args)
            => Warning(FormatTemplate(template, args));

        public static void Warning(Exception ex, string message)
            => WriteBootstrap("WARN", "App", message, ex);

        public static void Warning(Exception ex, string template, params object[] args)
            => Warning(ex, FormatTemplate(template, args));

        public static void Error(string message)
            => WriteBootstrap("ERROR", "App", message);

        public static void Error(string template, params object[] args)
            => Error(FormatTemplate(template, args));

        public static void Error(Exception ex, string message)
            => WriteBootstrap("ERROR", "App", message, ex);

        public static void Error(Exception ex, string template, params object[] args)
            => Error(ex, FormatTemplate(template, args));

        /// <summary>호환 alias.</summary>
        public static void LogInformation(string message) => Info(message);

        /// <summary>호환 alias.</summary>
        public static void LogError(string message) => Error(message);

        private static void EnsureLogPath()
        {
            if (!string.IsNullOrEmpty(_logFilePath))
                return;

            lock (Sync)
            {
                if (!string.IsNullOrEmpty(_logFilePath))
                    return;

                string dllDirectory;
                try
                {
                    dllDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                }
                catch
                {
                    dllDirectory = AppDomain.CurrentDomain.BaseDirectory;
                }

                if (string.IsNullOrEmpty(dllDirectory))
                    dllDirectory = Environment.CurrentDirectory;

                string logDirectory = Path.Combine(dllDirectory, "Logs");
                Directory.CreateDirectory(logDirectory);
                _logFilePath = Path.Combine(logDirectory, $"JExporter_{DateTime.Now:yyyyMMdd}.log");
            }
        }

        private static string FormatTemplate(string template, object[] args)
        {
            if (string.IsNullOrEmpty(template) || args == null || args.Length == 0)
                return template;

            var sb = new StringBuilder(template.Length + args.Length * 8);
            int argIndex = 0;
            for (int i = 0; i < template.Length; i++)
            {
                if (template[i] == '{' && argIndex < args.Length)
                {
                    int close = template.IndexOf('}', i + 1);
                    if (close > i + 1)
                    {
                        sb.Append(args[argIndex]?.ToString() ?? string.Empty);
                        argIndex++;
                        i = close;
                        continue;
                    }
                }

                sb.Append(template[i]);
            }

            return sb.ToString();
        }

        private static void WriteBootstrap(string level, string phase, string message, Exception ex = null)
        {
            try
            {
                EnsureLogPath();

                var sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                sb.Append(" [").Append(level).Append("] [").Append(phase).Append("] ");
                sb.Append(message);

                if (ex != null)
                {
                    sb.AppendLine();
                    sb.Append("  Exception: ").Append(ex.GetType().FullName).Append(": ").Append(ex.Message);
                    if (!string.IsNullOrEmpty(ex.StackTrace))
                    {
                        sb.AppendLine();
                        sb.Append(ex.StackTrace);
                    }

                    if (ex.InnerException != null)
                    {
                        sb.AppendLine();
                        sb.Append("  Inner: ").Append(ex.InnerException.GetType().FullName)
                            .Append(": ").Append(ex.InnerException.Message);
                    }
                }

                sb.AppendLine();

                lock (Sync)
                {
                    File.AppendAllText(_logFilePath, sb.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
                // 로그 기록 실패 시 AutoCAD 로드/명령 실행을 막지 않음
            }
        }
    }
}
