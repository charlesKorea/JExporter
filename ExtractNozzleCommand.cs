using System;

using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using System.Windows.Forms;

using JLic;

using Application = Autodesk.AutoCAD.ApplicationServices.Application;
using Exception = System.Exception;

namespace JExporter
{
    /// <summary>
    /// AutoCAD 명령 진입점.
    /// - ExtractNozzleToExcel: 출도/다른 벤더용 FRM·target.xlsx 검수 Excel
    /// - CheckAFCData: AFC 설계 벤더용 FRM 대조 + Feedback DWG/Excel
    /// - MakeJsonForRevit: Revit용 M-Link JSON
    /// </summary>
    public class ExtractNozzleCommand
    {
        public static ExtractNozzleCommand LastInstance { get; private set; }
        private ExtractNozzleOrchestrator _orchestrator;
        private CheckAfcDataOrchestrator _checkAfcOrchestrator;
        private MLinkExtractOrchestrator _mlinkOrchestrator;

        public ExtractNozzleCommand()
        {
            LastInstance = this;
        }

        [CommandMethod("ExtractNozzleToExcel", CommandFlags.Modal)]
        public void ExtractNozzleToExcel()
        {
            try
            {
                Logger.ConfigureIfNeeded();
                Logger.StartupInfo("Command", "ExtractNozzleToExcel 명령 호출");
                if (!EnsureLicensed())
                    return;

                Document currentDoc = Application.DocumentManager.MdiActiveDocument;
                if (currentDoc == null)
                {
                    Logger.StartupWarn("Command", "MdiActiveDocument가 null — 명령 중단");
                    return;
                }

                Editor ed = currentDoc.Editor;
                if (!TryGetProjectLineCode(ed, out string project))
                    return;

                Logger.StartupInfo("Command", $"프로젝트 라인 → {project}");

                if (_orchestrator == null)
                    _orchestrator = new ExtractNozzleOrchestrator();

                _orchestrator.Run(currentDoc, project);
                Logger.StartupInfo("Command", "ExtractNozzleToExcel 명령 정상 종료");
            }
            catch (Exception ex)
            {
                Logger.StartupError("Command", "ExtractNozzleToExcel 명령 실행 중 예외", ex);
                throw;
            }
        }

        /// <summary>
        /// AFC 설계 벤더사 전용 — FRM 대조 후 상이 블록 Feedback DWG + 벤더 Excel.
        /// </summary>
        [CommandMethod("CheckAFCData", CommandFlags.Modal)]
        public void CheckAFCData()
        {
            try
            {
                Logger.ConfigureIfNeeded();
                Logger.StartupInfo("Command", "CheckAFCData 명령 호출");
                if (!EnsureLicensed())
                    return;

                Document currentDoc = Application.DocumentManager.MdiActiveDocument;
                if (currentDoc == null)
                {
                    Logger.StartupWarn("Command", "MdiActiveDocument가 null — 명령 중단");
                    return;
                }

                if (_checkAfcOrchestrator == null)
                    _checkAfcOrchestrator = new CheckAfcDataOrchestrator();

                using (var cfg = new CheckAfcRunSettingsForm(AppUiState.CurrentLanguage, currentDoc.Database.Filename))
                {
                    DialogResult dr = Application.ShowModalDialog(cfg);
                    if (dr != DialogResult.OK || cfg.Options == null)
                    {
                        Logger.StartupInfo("Command", "CheckAFCData 설정 취소");
                        return;
                    }

                    Logger.StartupInfo("Command", $"CheckAFCData 프로젝트 라인 → {cfg.Options.Project}");
                    _checkAfcOrchestrator.Run(currentDoc, cfg.Options);
                }

                Logger.StartupInfo("Command", "CheckAFCData 명령 정상 종료");
            }
            catch (Exception ex)
            {
                Logger.StartupError("Command", "CheckAFCData 명령 실행 중 예외", ex);
                throw;
            }
        }

        /// <summary>
        /// 명령줄에 함께 입력된 인자를 우선 사용한다. (예: ExtractNozzleToExcel PH1)
        /// 인자가 없으면 프롬프트를 표시한다.
        /// </summary>
        private static bool TryGetProjectLineCode(Editor ed, out string project)
        {
            project = null;

            var opts = new PromptStringOptions("\n프로젝트 라인 (X1/PH1/PH2): ")
            {
                AllowSpaces = false
            };

            PromptResult pr = ed.GetString(opts);
            if (pr.Status != PromptStatus.OK)
            {
                Logger.StartupInfo("Command", "프로젝트 라인 입력 취소");
                return false;
            }

            if (!ProjectLineResolver.TryParse(pr.StringResult, out project, out string errorMessage))
            {
                CadEditorHelper.WriteEdAndLog(ed, $"\n{errorMessage}");
                Logger.StartupWarn("Command", errorMessage);
                return false;
            }

            return true;
        }

        [CommandMethod("MakeJsonForRevit", CommandFlags.Modal)]
        public void MakeJsonForRevit()
        {
            try
            {
                Logger.ConfigureIfNeeded();
                Logger.StartupInfo("Command", "MakeJsonForRevit 명령 호출");
                if (!EnsureLicensed())
                    return;

                Document currentDoc = Application.DocumentManager.MdiActiveDocument;
                if (currentDoc == null)
                {
                    Logger.StartupWarn("Command", "MdiActiveDocument가 null — 명령 중단");
                    return;
                }

                if (_mlinkOrchestrator == null)
                    _mlinkOrchestrator = new MLinkExtractOrchestrator();

                using (var cfg = new MLinkRunSettingsForm(AppUiState.CurrentLanguage, currentDoc.Database.Filename))
                {
                    DialogResult dr = Application.ShowModalDialog(cfg);
                    if (dr != DialogResult.OK || cfg.Options == null)
                    {
                        Logger.StartupInfo("Command", "MakeJsonForRevit 설정 취소");
                        return;
                    }
                    _mlinkOrchestrator.Run(currentDoc, cfg.Options);
                }
                Logger.StartupInfo("Command", "MakeJsonForRevit 명령 정상 종료");
            }
            catch (Exception ex)
            {
                Logger.StartupError("Command", "MakeJsonForRevit 명령 실행 중 예외", ex);
                throw;
            }
        }

        [CommandMethod("JExporterHub", CommandFlags.Modal)]
        public void JExporterHub()
        {
            ShowMainHubForm();
        }

        /// <summary>NETLOAD 후 허브를 닫았을 때 다시 여는 명령.</summary>
        [CommandMethod("LoadForm", CommandFlags.Modal)]
        public void LoadForm()
        {
            ShowMainHubForm();
        }

        /// <summary>JExporter 메인 WinForm(허브) 표시.</summary>
        public static void ShowMainHubForm()
        {
            try
            {
                Logger.ConfigureIfNeeded();
                if (!EnsureLicensed())
                    return;

                Document currentDoc = Application.DocumentManager.MdiActiveDocument;
                if (currentDoc == null)
                {
                    Logger.StartupWarn("Command", "MdiActiveDocument가 null — LoadForm/JExporterHub 중단");
                    return;
                }

                var cmd = LastInstance ?? new ExtractNozzleCommand();
                using (var hub = new JExporterMainHubForm(
                           () => cmd.ExtractNozzleToExcel(),
                           () => cmd.CheckAFCData(),
                           () => cmd.MakeJsonForRevit()))
                {
                    Application.ShowModalDialog(hub);
                }
            }
            catch (Exception ex)
            {
                Logger.StartupError("Command", "ShowMainHubForm 실행 중 예외", ex);
                throw;
            }
        }

        /// <summary>JLic.Core 검증에 실패하면 안내만 하고 명령을 실행하지 않는다.</summary>
        internal static bool EnsureLicensed()
        {
            LicenseResult lic = JExporterLicense.EnsureVerified();
            if (lic.Success)
                return true;

            UiLanguage lang = AppUiState.CurrentLanguage;
            string message = UiText.LicenseFailure(lang, lic.ErrorCode);
            Application.DocumentManager.MdiActiveDocument?.Editor?.WriteMessage($"\n[JExporter] {message}\n");
            MessageBox.Show(message, UiText.T(lang, "license.title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }
}
