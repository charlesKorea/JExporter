using System.Collections.Generic;

namespace JExporter
{
    /// <summary>
    /// Release Note 탭에 보여줄 버전별 변경 내역(한국어/중국어). WinForms 에 의존하지 않는다.
    /// AppVersion.Current 를 올릴 때 맨 위에 같은 버전의 항목을 추가한다.
    /// 항목은 HelpTopic 으로 만들어 Help 탭과 같은 Render/TitleOf 를 쓴다.
    /// </summary>
    public static class ReleaseNotes
    {
        private static readonly List<HelpTopic> _entries = Create();

        /// <summary>최신 버전이 맨 앞.</summary>
        public static IList<HelpTopic> Entries
        {
            get { return _entries; }
        }

        private static HelpTopic Entry(string version, string date, string ko, string zh)
        {
            return new HelpTopic
            {
                Id = version,
                TitleKo = version + " (" + date + ")",
                TitleZh = version + " (" + date + ")",
                BodyKo = ko,
                BodyZh = zh,
            };
        }

        private static List<HelpTopic> Create()
        {
            return new List<HelpTopic>
            {
                Entry("1.1.2", "2026-12-07",
@"CheckAFCData HTML 대조 리포트
- 설정에 HTML 리포트 생성 체크박스 추가 (기본 켜짐).
- DWG 폴더에 CheckAFCData_Report_*.html 저장 후 브라우저로 엽니다.
- CAD 파일별 탭: 격자+점 위치 뷰(일치/불일치/오류/증설 색), 검색·헤더 정렬 표, Excel(CSV) 다운로드.",
@"CheckAFCData HTML 对照报告
- 设置中新增 HTML 报告复选框（默认开启）。
- 在 DWG 文件夹生成 CheckAFCData_Report_*.html 并用浏览器打开。
- 按 CAD 文件分 tab：区域+点位图、可搜索排序表、Excel(CSV) 下载。"),
                Entry("1.1.1", "2026-12-07",
@"작업 탭에서 CheckAFCData 만 사용할 수 있습니다
- ExtractNozzleToExcel, MakeJsonForRevit 타일은 비활성화했습니다. (AutoCAD 명령은 그대로 등록되어 있습니다.)
- 버전 1.1.1",
@"工作标签页仅可使用 CheckAFCData
- ExtractNozzleToExcel、MakeJsonForRevit 磁贴已禁用。（AutoCAD 命令仍注册。）
- 版本 1.1.1"),
                Entry("1.1.0", "2026-12-01",
@"메뉴판을 탭 형태로 바꿨습니다
- 작업: 세 기능(ExtractNozzleToExcel, CheckAFCData, MakeJsonForRevit)을 타일과 설명으로 실행합니다.
- Help: 기능별 설명을 한국어 / 中文 / 둘 다로 봅니다.
- Release Note: 버전별 변경 내역입니다.
- Setting: 언어, 테마(Light / Dark), 강조색, 라이선스 상태, 로그 폴더 열기.
- 설정은 %APPDATA%\JExporter\ui-settings.json 에 저장되어 다음 실행에도 유지됩니다.
- Dark 테마는 설정 창, 진행 창, 미리보기 창에도 적용됩니다.
※ 화면은 MetroModernUI(MetroFramework) 를 쓰며 JExporter.dll 안에 함께 들어 있습니다.",
@"菜单改为标签形式
- 工作: 以磁贴和说明执行三项功能（ExtractNozzleToExcel、CheckAFCData、MakeJsonForRevit）。
- 帮助: 以 한국어 / 中文 / 双语查看各功能说明。
- 版本说明: 各版本变更内容。
- 设置: 语言、主题（Light / Dark）、强调色、许可证状态、打开日志文件夹。
- 设置保存在 %APPDATA%\JExporter\ui-settings.json，下次启动也会保留。
- Dark 主题同样应用于设置窗口、进度窗口和预览窗口。
※ 界面使用 MetroModernUI（MetroFramework），已合并在 JExporter.dll 中。"),
                Entry("1.0.1", "2026-12-01",
@"JLic 라이선스 검증을 넣었습니다
- PocTrace · DDWHelper 와 같은 JLic.Core 로 JExporter.dll 옆 Lic\jlab.lic 를 검증합니다.
- 앱 코드 PT (기존 AL 도 통과).
- 모든 명령과 메뉴판은 검증을 통과해야 실행됩니다. 실패하면 안내만 보입니다.",
@"加入 JLic 许可证校验
- 与 PocTrace · DDWHelper 使用同一个 JLic.Core 校验 JExporter.dll 旁边的 Lic\jlab.lic。
- 应用代码 PT（旧的 AL 也可通过）。
- 所有命令与菜单都需通过校验才能执行。失败时只显示提示。"),
                Entry("1.0.0", "2026-12-01",
@"독립 저장소로 분리했습니다
- jcs-codes-260718 의 AutoCADAddin\1. Current Source Code 를 charlesKorea/JExporter 로 옮겼습니다.
- AutoCAD 2021 / 2024 용 DLL 을 따로 빌드합니다(build-acad.ps1).",
@"拆分为独立仓库
- 将 jcs-codes-260718 的 AutoCADAddin\1. Current Source Code 移至 charlesKorea/JExporter。
- 分别构建 AutoCAD 2021 / 2024 用 DLL（build-acad.ps1）。"),
            };
        }
    }
}
