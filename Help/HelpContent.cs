using System.Collections.Generic;
using System.Text;

namespace JExporter
{
    public enum HelpLanguage
    {
        KoreanAndChinese = 0,
        Korean = 1,
        Chinese = 2,
    }

    public sealed class HelpTopic
    {
        public string Id;
        public string TitleKo;
        public string TitleZh;
        public string BodyKo;
        public string BodyZh;
    }

    /// <summary>
    /// Help 탭에 보여줄 기능별 설명(한국어/중국어). WinForms 에 의존하지 않는다.
    /// 기능을 바꾸면 여기의 한국어와 중국어 설명도 함께 고친다.
    /// </summary>
    public static class HelpContent
    {
        private static readonly List<HelpTopic> _topics = Create();

        public static IList<HelpTopic> Topics
        {
            get { return _topics; }
        }

        public static HelpLanguage FromUiLanguage(UiLanguage language)
        {
            return language == UiLanguage.Chinese ? HelpLanguage.Chinese : HelpLanguage.Korean;
        }

        public static string TitleOf(HelpTopic topic, HelpLanguage language)
        {
            if (topic == null)
                return string.Empty;

            switch (language)
            {
                case HelpLanguage.Korean: return topic.TitleKo;
                case HelpLanguage.Chinese: return topic.TitleZh;
                default: return topic.TitleKo + " / " + topic.TitleZh;
            }
        }

        public static string Render(HelpTopic topic, HelpLanguage language)
        {
            if (topic == null)
                return string.Empty;

            var sb = new StringBuilder();
            if (language == HelpLanguage.Korean || language == HelpLanguage.KoreanAndChinese)
            {
                sb.AppendLine("[한국어] " + topic.TitleKo);
                sb.AppendLine();
                sb.AppendLine(topic.BodyKo.Trim());
            }

            if (language == HelpLanguage.KoreanAndChinese)
            {
                sb.AppendLine();
                sb.AppendLine("------------------------------------------------------------");
                sb.AppendLine();
            }

            if (language == HelpLanguage.Chinese || language == HelpLanguage.KoreanAndChinese)
            {
                sb.AppendLine("[中文] " + topic.TitleZh);
                sb.AppendLine();
                sb.AppendLine(topic.BodyZh.Trim());
            }

            return sb.ToString().TrimEnd();
        }

        private static List<HelpTopic> Create()
        {
            return new List<HelpTopic>
            {
                new HelpTopic
                {
                    Id = "overview",
                    TitleKo = "시작하기",
                    TitleZh = "入门",
                    BodyKo = @"
JExporter 는 AutoCAD 2021 / 2024 애드인입니다

설치와 로드
1) AutoCAD 버전에 맞는 DLL 을 고릅니다. 2021 은 bin\Acad2021, 2024 는 bin\Acad2024 의 JExporter.dll 입니다.
2) JExporter.dll 옆에 Lic\jlab.lic 를 둡니다.
3) AutoCAD 명령줄에서 NETLOAD 로 JExporter.dll 을 엽니다. 열린 도면이 있으면 메뉴판이 바로 뜹니다.
※ 2021 용 DLL 과 2024 용 DLL 은 서로 바꿔 쓸 수 없습니다.

명령
- LoadForm: 메뉴판을 다시 엽니다.
- JExporterHub: LoadForm 과 같습니다.
- ExtractNozzleToExcel: 출도 검수 Excel 을 만듭니다.
- CheckAFCData: AFC 설계 벤더용 FRM 대조와 Feedback DWG 를 만듭니다.
- MakeJsonForRevit: Revit M-Link 용 JSON 을 만듭니다.

메뉴판 탭
- 작업: 세 기능을 타일로 실행합니다. 실행 중에는 메뉴판이 잠시 숨겨집니다.
- Help: 기능별 설명입니다.
- Release Note: 버전별 변경 내역입니다.
- Setting: 언어, 테마, 강조색, 라이선스 상태입니다.",
                    BodyZh = @"
JExporter 是 AutoCAD 2021 / 2024 插件

安装与加载
1) 按 AutoCAD 版本选择 DLL。2021 用 bin\Acad2021，2024 用 bin\Acad2024 中的 JExporter.dll。
2) 在 JExporter.dll 旁边放置 Lic\jlab.lic。
3) 在 AutoCAD 命令行用 NETLOAD 加载 JExporter.dll。有打开的图纸时会直接显示菜单。
※ 2021 与 2024 的 DLL 不能互换使用。

命令
- LoadForm: 重新打开菜单。
- JExporterHub: 与 LoadForm 相同。
- ExtractNozzleToExcel: 生成出图检讨 Excel。
- CheckAFCData: 为 AFC 设计厂商做 FRM 对比并生成 Feedback DWG。
- MakeJsonForRevit: 生成 Revit M-Link 用 JSON。

菜单标签
- 工作: 以磁贴执行三项功能。执行期间菜单会暂时隐藏。
- 帮助: 各功能说明。
- 版本说明: 各版本变更内容。
- 设置: 语言、主题、强调色、许可证状态。",
                },
                new HelpTopic
                {
                    Id = "extract",
                    TitleKo = "ExtractNozzleToExcel (출도 검수)",
                    TitleZh = "ExtractNozzleToExcel（出图检讨）",
                    BodyKo = @"
출도·다른 벤더용 검수 Excel 을 만듭니다

순서
1) 검수할 도면을 저장한 뒤 엽니다. 저장하지 않은 새 도면이면 멈춥니다.
2) 명령줄의 '프로젝트 라인 (X1/PH1/PH2)' 에 라인을 입력합니다.
3) 현재 도면 폴더의 모든 DWG 를 읽습니다. 이름에 _SDS_Feedback_ 이 들어간 파일은 건너뜁니다.

필요한 데이터
- FRM DB: 연결이 안 되면 작업을 멈춥니다.
- target.xlsx: JExporter.dll 옆에 둡니다.
- Nozzle Info 블록: CODE, NO 속성이 필요합니다.

결과
- 파일: 도면 폴더의 {라인}_{층}_SDS CAD Check Result {N} EA_{날짜_시각}.xlsx
- 시트: 统计(통계), 출도검토(出图检讨), 철거계획(拆除设备), 出图对象
※ 모델링 SQLite 를 읽지 못해도 Excel 은 만들고, 사유는 로그에 남습니다.",
                    BodyZh = @"
为出图及其他厂商生成检讨 Excel

步骤
1) 保存要检讨的图纸后打开。未保存的新图纸会停止。
2) 在命令行提示“프로젝트 라인 (X1/PH1/PH2)”处输入 Line。
3) 读取当前图纸文件夹中的全部 DWG。文件名含 _SDS_Feedback_ 的文件会跳过。

所需数据
- FRM DB: 无法连接时停止。
- target.xlsx: 放在 JExporter.dll 旁边。
- Nozzle Info 块: 需要 CODE、NO 属性。

结果
- 文件: 图纸文件夹中的 {Line}_{楼层}_SDS CAD Check Result {N} EA_{日期_时间}.xlsx
- 工作表: 统计(통계)、출도검토(出图检讨)、철거계획(拆除设备)、出图对象
※ 即使无法读取建模 SQLite 也会生成 Excel，原因记录在日志中。",
                },
                new HelpTopic
                {
                    Id = "checkafc",
                    TitleKo = "CheckAFCData (AFC 설계 벤더)",
                    TitleZh = "CheckAFCData（AFC 设计厂商）",
                    BodyKo = @"
FRM 과 대조해 다른 블록을 Feedback DWG 와 벤더 Excel 로 돌려줍니다

설정 창
- Line 선택: X1, X2-PH1, X2-PH2
- 분석 대상: 현재 파일 하나, 또는 현재 폴더의 DWG 전체(괄호 안은 파일 수)

결과
- Feedback DWG: 원본 옆 {원본}_SDS_Feedback_{날짜}_{시각}.dwg
- 벤더 Excel: 폴더의 SDS_Vendor_Feedback_{라인}_{날짜_시각}.xlsx (Summary, Feedback, Errors 시트)
- 고칠 항목이 없으면 Excel 을 만들지 않습니다.

주의: FRM DB 에 연결하지 못하면 멈춥니다. 네트워크와 DB Safer 를 확인하세요.
※ 열려 있는 도면은 파일 공유 잠금(eFileSharingViolation)을 피하려고 맨 마지막에 Active Document 로 처리합니다.",
                    BodyZh = @"
与 FRM 对比，把不一致的块生成 Feedback DWG 和厂商 Excel

设置窗口
- Line 选择: X1、X2-PH1、X2-PH2
- 分析范围: 当前单个文件，或当前文件夹全部 DWG（括号内为文件数）

结果
- Feedback DWG: 原文件旁的 {原文件}_SDS_Feedback_{日期}_{时间}.dwg
- 厂商 Excel: 文件夹中的 SDS_Vendor_Feedback_{Line}_{日期_时间}.xlsx（Summary、Feedback、Errors 工作表）
- 没有需要修改的项目时不生成 Excel。

注意: 无法连接 FRM DB 时会停止。请检查网络与 DB Safer。
※ 为避免文件共享锁定（eFileSharingViolation），当前打开的图纸最后通过 Active Document 处理。",
                },
                new HelpTopic
                {
                    Id = "makejson",
                    TitleKo = "MakeJsonForRevit (Revit M-Link JSON)",
                    TitleZh = "MakeJsonForRevit（Revit M-Link JSON）",
                    BodyKo = @"
CAD 노즐과 신규 배관을 Revit M-Link JSON 으로 내보냅니다

설정 창
- Line 선택: X1, X2-PH1, X2-PH2
- 분석 대상: 현재 파일 또는 현재 폴더 DWG 전체
- JSON 저장 경로: CAD(도면 폴더) 또는 DLL(JExporter.dll 폴더)
- 1번 Full: 모든 CAD 블록을 JSON 으로 냅니다.
- 2번 ChangedOnly: FRM 과 비교해 바뀐 객체만 냅니다. 기본값입니다.
- raw_frm_compare Excel: 파일별 CAD-FRM 비교 Excel 을 함께 만듭니다. 기본은 꺼져 있습니다.
※ 2번은 FRM DB 연결이 필요합니다. 연결하지 못하면 Full 로 바꿔 진행합니다.

CAD 표기
- 노즐: Nozzle Info 블록(CODE, NO 필수. LATERAL-NO, UT, SIZE 권장)
- 신규 배관: NO=PIPE_START 표식과 MLINK_NEW_PIPE 레이어의 폴리라인

미리보기
- 탭: File Summary, Standalone, New Pipes
- 버튼: 전체 선택, 전체 해제, Excel 저장, 취소, Export JSON
- 경고 행은 미리보기에만 보이고 JSON 에는 들어가지 않습니다.

결과
- JSON: MLink_DesignData_{Revit그룹}_{날짜_시각}.json (Revit 파일별)
- 통계 HTML: MLink_ExportStats_{날짜_시각}.html (자동으로 열림)
- 폴더 실행은 진행 창에서 파일별 결과를 보고 '취소' 할 수 있습니다.",
                    BodyZh = @"
把 CAD 喷嘴和新配管导出为 Revit M-Link JSON

设置窗口
- Line 选择: X1、X2-PH1、X2-PH2
- 分析范围: 当前文件或当前文件夹全部 DWG
- JSON 保存路径: CAD（图纸文件夹）或 DLL（JExporter.dll 文件夹）
- 方式1 Full: 导出全部 CAD 块。
- 方式2 ChangedOnly: 与 FRM 对比后只导出变更对象。默认值。
- raw_frm_compare Excel: 同时按文件生成 CAD-FRM 对比 Excel。默认不勾选。
※ 方式2需要 FRM DB 连接。连接失败时改为 Full 继续。

CAD 标记
- 喷嘴: Nozzle Info 块（CODE、NO 必需。建议 LATERAL-NO、UT、SIZE）
- 新配管: NO=PIPE_START 标记与 MLINK_NEW_PIPE 图层的多段线

预览
- 标签: File Summary、Standalone、New Pipes
- 按钮: 전체 선택（全选）、전체 해제（全部取消）、Excel 저장（保存 Excel）、취소（取消）、Export JSON
- 警告行只在预览中显示，不写入 JSON。

结果
- JSON: MLink_DesignData_{Revit组}_{日期_时间}.json（按 Revit 文件）
- 统计 HTML: MLink_ExportStats_{日期_时间}.html（自动打开）
- 文件夹执行时可在进度窗口查看各文件结果，并用“취소（取消）”停止。",
                },
                new HelpTopic
                {
                    Id = "settings",
                    TitleKo = "Setting (언어 · 테마 · 강조색)",
                    TitleZh = "设置（语言 · 主题 · 强调色）",
                    BodyKo = @"
Setting 탭에서 바꾼 값은 바로 적용되고 다음 실행에도 유지됩니다

항목
- 언어: 한국어 / 中文. 메뉴판과 설정 창 문구가 바뀝니다.
- 테마: Light / Dark. Dark 는 탭과 바탕에 은은한 그라데이션을 씁니다.
- 강조색: 탭 밑줄, 콤보 상자, 창 테두리에 쓰는 색입니다.
- 라이선스: 사용자, 그룹, 만료일, lic 파일 위치를 보여 줍니다.
- 로그 폴더 열기: JExporter.dll 옆 Logs 폴더를 엽니다.

저장 위치
- %APPDATA%\JExporter\ui-settings.json
※ 파일을 지우면 기본값(한국어, Light, Blue)으로 돌아갑니다.",
                    BodyZh = @"
在设置标签中修改的值会立即生效，下次启动也会保留

项目
- 语言: 한국어 / 中文。菜单和设置窗口的文字随之变化。
- 主题: Light / Dark。Dark 在标签和背景上使用柔和渐变。
- 强调色: 用于标签下划线、下拉框、窗口边框的颜色。
- 许可证: 显示用户、组、到期日、lic 文件位置。
- 打开日志文件夹: 打开 JExporter.dll 旁边的 Logs 文件夹。

保存位置
- %APPDATA%\JExporter\ui-settings.json
※ 删除该文件后恢复默认值（한국어、Light、Blue）。",
                },
                new HelpTopic
                {
                    Id = "license",
                    TitleKo = "라이선스",
                    TitleZh = "许可证",
                    BodyKo = @"
PocTrace · DDWHelper 와 같은 JLic.Core 로 Lic\jlab.lic 를 검증합니다

규칙
- 위치: JExporter.dll 옆 Lic\jlab.lic
- 앱 코드: PT (기존 AL 도 통과)
- 형식: JLicManager 로 발급한 JLic 형식만 통과합니다.
- 시점: 명령을 실행할 때 확인합니다. 한 번 통과하면 AutoCAD 를 끌 때까지 다시 읽지 않습니다.
- 실패: 안내만 보이고 명령은 실행하지 않습니다. lic 를 넣은 뒤 명령을 다시 실행하면 됩니다.

안내 문구
- 라이선스 파일이 없습니다: Lic\jlab.lic 위치를 확인하세요.
- 이 PC는 라이선스에 등록되어 있지 않습니다: 이 PC 의 MAC 으로 다시 발급받으세요.
- 라이선스가 만료되었습니다: 만료일을 연장해 다시 발급받으세요.",
                    BodyZh = @"
与 PocTrace · DDWHelper 使用同一个 JLic.Core 校验 Lic\jlab.lic

规则
- 位置: JExporter.dll 旁边的 Lic\jlab.lic
- 应用代码: PT（旧的 AL 也可通过）
- 格式: 只接受用 JLicManager 签发的 JLic 格式。
- 时机: 执行命令时校验。通过一次后，在关闭 AutoCAD 前不再读取。
- 失败: 只显示提示，不执行命令。放好 lic 后重新执行命令即可。

提示信息
- 未找到许可证文件: 请确认 Lic\jlab.lic 的位置。
- 此电脑未获得授权: 请用本机 MAC 重新签发。
- 许可证已过期: 请延长到期日后重新签发。",
                },
                new HelpTopic
                {
                    Id = "logs",
                    TitleKo = "로그와 문제 해결",
                    TitleZh = "日志与故障排除",
                    BodyKo = @"
문제가 생기면 먼저 로그를 확인합니다

로그
- 위치: JExporter.dll 옆 Logs\JExporter_{날짜}.log
- NETLOAD, 명령 실행, 라이선스 결과, 예외가 남습니다.

자주 있는 경우
- 명령이 없다고 나옴: AutoCAD 버전과 DLL 폴더(Acad2021 / Acad2024)가 맞는지 확인합니다.
- 메뉴판을 닫았음: LoadForm 을 입력합니다.
- FRM 연결 실패: 사내망, DB Safer, 방화벽을 확인합니다.
- 결과 파일이 없음: 도면을 저장했는지, 폴더에 쓰기 권한이 있는지 확인합니다.",
                    BodyZh = @"
出现问题时先查看日志

日志
- 位置: JExporter.dll 旁边的 Logs\JExporter_{日期}.log
- 记录 NETLOAD、命令执行、许可证结果和异常。

常见情况
- 提示没有命令: 确认 AutoCAD 版本与 DLL 文件夹（Acad2021 / Acad2024）一致。
- 菜单已关闭: 输入 LoadForm。
- FRM 连接失败: 检查内网、DB Safer、防火墙。
- 没有结果文件: 确认图纸已保存，并且文件夹有写入权限。",
                },
            };
        }
    }
}
