using JLic;

namespace JExporter
{
    public static class UiText
    {
        public static string T(UiLanguage lang, string key)
        {
            switch (key)
            {
                case "hub.title":
                    return lang == UiLanguage.Chinese ? "JExporter 自动化中心" : "JExporter 자동화 허브";
                case "hub.subtitle":
                    return lang == UiLanguage.Chinese
                        ? "当前仅可使用 CheckAFCData（其余功能暂不在菜单中启用）"
                        : "현재 CheckAFCData 만 사용할 수 있습니다 (나머지 기능은 메뉴에서 비활성)";
                case "hub.cmd.extract":
                    return lang == UiLanguage.Chinese ? "导出喷嘴到 Excel" : "ExtractNozzleToExcel";
                case "hub.cmd.check":
                    return lang == UiLanguage.Chinese ? "AFC 数据检查" : "CheckAFCData";
                case "hub.cmd.makejson":
                    return lang == UiLanguage.Chinese ? "为 Revit 生成 JSON" : "MakeJsonForRevit";
                case "hub.close":
                    return lang == UiLanguage.Chinese ? "关闭" : "닫기";
                case "cfg.title":
                    return lang == UiLanguage.Chinese ? "MakeJsonForRevit 设置" : "MakeJsonForRevit 설정";
                case "cfg.project":
                    return lang == UiLanguage.Chinese ? "Line 选择" : "Line 선택";
                case "cfg.scope":
                    return lang == UiLanguage.Chinese ? "分析范围" : "분석 대상";
                case "cfg.scope.current":
                    return lang == UiLanguage.Chinese ? "单个 CAD 文件(当前)" : "단일 CAD 파일(현재 파일)";
                case "cfg.scope.folder":
                    return lang == UiLanguage.Chinese ? "当前文件夹 DWG 全部" : "현재 폴더 내 CAD 파일 전체";
                case "cfg.mode":
                    return lang == UiLanguage.Chinese ? "JSON 导出方式" : "JSON 도출 방식";
                case "cfg.mode.full":
                    return lang == UiLanguage.Chinese ? "方式1: 全部 CAD Block 导出(JSON Full)" : "1번: 모든 CAD 블록 JSON 도출 (Full)";
                case "cfg.mode.diff":
                    return lang == UiLanguage.Chinese ? "方式2: FRM 对比后仅变更对象导出(ChangedOnly)" : "2번: FRM 비교 후 변경점 객체만 JSON 도출 (ChangedOnly)";
                case "cfg.frm.guide":
                    return lang == UiLanguage.Chinese
                        ? "提示: 方式2需要可访问 FRM DB。连接失败时会回退到 Full。"
                        : "안내: 2번 방식은 FRM DB 연결이 필수입니다. 실패 시 Full로 폴백됩니다.";
                case "cfg.raw":
                    return lang == UiLanguage.Chinese
                        ? "导出 raw_frm_compare Excel (每个文件分别生成)"
                        : "raw_frm_compare Excel 도출 (파일별 생성)";
                case "cfg.raw.off":
                    return lang == UiLanguage.Chinese ? "默认未选中" : "기본값: 체크 안 함";
                case "cfg.exportpath":
                    return lang == UiLanguage.Chinese ? "JSON 保存路径" : "JSON 저장 경로";
                case "cfg.ok":
                    return lang == UiLanguage.Chinese ? "开始" : "시작";
                case "cfg.cancel":
                    return lang == UiLanguage.Chinese ? "取消" : "취소";
                case "check.title":
                    return lang == UiLanguage.Chinese ? "CheckAFCData 设置" : "CheckAFCData 설정";
                case "check.guide":
                    return lang == UiLanguage.Chinese
                        ? "提示: 当前打开的 DWG 会通过 Active Document 处理，避免文件共享锁定错误。"
                        : "안내: 현재 열린 DWG는 Active Document로 처리하여 파일 공유 잠금(eFileSharingViolation)을 피합니다.";
                case "check.exportHtml":
                    return lang == UiLanguage.Chinese
                        ? "生成 HTML 对照报告（按 CAD 文件：区域图、可搜索排序表、Excel 下载）"
                        : "HTML 대조 리포트 생성 (CAD 파일별 위치 뷰·검색/정렬 표·Excel 다운로드)";
                case "license.title":
                    return lang == UiLanguage.Chinese ? "JExporter 许可证" : "JExporter 라이선스";
                case "tab.work":
                    return lang == UiLanguage.Chinese ? "工作" : "작업";
                case "tab.help":
                    return lang == UiLanguage.Chinese ? "帮助" : "Help";
                case "tab.release":
                    return lang == UiLanguage.Chinese ? "版本说明" : "Release Note";
                case "tab.setting":
                    return lang == UiLanguage.Chinese ? "设置" : "Setting";
                case "hub.desc.extract":
                    return lang == UiLanguage.Chinese
                        ? "出图 / 其他厂商用。读取当前文件夹全部 DWG，与 FRM、target.xlsx 对照生成出图检讨 Excel。"
                        : "출도·다른 벤더용. 현재 폴더 DWG 전체를 FRM·target.xlsx 와 대조해 출도 검수 Excel 을 만듭니다.";
                case "hub.desc.check":
                    return lang == UiLanguage.Chinese
                        ? "AFC 设计厂商用。与 FRM 对比，把不一致的块生成 Feedback DWG 和厂商 Excel。"
                        : "AFC 설계 벤더용. FRM 과 대조해 다른 블록을 Feedback DWG 와 벤더 Excel 로 돌려줍니다.";
                case "hub.desc.makejson":
                    return lang == UiLanguage.Chinese
                        ? "Revit M-Link 用。导出喷嘴与新配管 JSON（Full / 仅变更），可先预览。"
                        : "Revit M-Link 용. 노즐과 신규 배관을 JSON(Full / 변경점만)으로 내보내며 미리보기를 거칩니다.";
                case "help.language":
                    return lang == UiLanguage.Chinese ? "语言 / 언어" : "언어 / 语言";
                case "set.language":
                    return lang == UiLanguage.Chinese ? "语言" : "언어";
                case "set.theme":
                    return lang == UiLanguage.Chinese ? "主题" : "테마";
                case "set.accent":
                    return lang == UiLanguage.Chinese ? "强调色" : "강조색";
                case "set.license":
                    return lang == UiLanguage.Chinese ? "许可证" : "라이선스";
                case "set.logs":
                    return lang == UiLanguage.Chinese ? "打开日志文件夹" : "로그 폴더 열기";
                case "set.recheck":
                    return lang == UiLanguage.Chinese ? "重新校验许可证" : "라이선스 다시 확인";
                case "set.saved":
                    return lang == UiLanguage.Chinese ? "设置已保存: " : "설정 저장: ";
                case "lic.unknown":
                    return lang == UiLanguage.Chinese ? "尚未校验" : "확인 전";
                case "lic.user":
                    return lang == UiLanguage.Chinese ? "用户" : "사용자";
                case "lic.group":
                    return lang == UiLanguage.Chinese ? "组" : "그룹";
                case "lic.expire":
                    return lang == UiLanguage.Chinese ? "到期日" : "만료일";
                case "lic.noexpire":
                    return lang == UiLanguage.Chinese ? "无期限" : "기한 없음";
                case "lic.file":
                    return lang == UiLanguage.Chinese ? "文件" : "파일";
                case "lic.ok":
                    return lang == UiLanguage.Chinese ? "已授权" : "인증됨";
                case "lic.fail":
                    return lang == UiLanguage.Chinese ? "未授权" : "인증 실패";
                default:
                    return key;
            }
        }

        /// <summary>JLic.Core 가 돌려준 오류 코드를 안내 문구로 바꾼다. 판단은 DLL이 한다.</summary>
        public static string LicenseFailure(UiLanguage lang, LicenseErrorCode code)
        {
            bool zh = lang == UiLanguage.Chinese;
            string contact = zh ? " 请联系 comi.jang@samsung.com" : " 문의: comi.jang@samsung.com";
            switch (code)
            {
                case LicenseErrorCode.FileMissing:
                    return (zh
                        ? "未找到许可证文件。请把 Lic\\jlab.lic 放在 JExporter.dll 旁边。"
                        : "라이선스 파일이 없습니다. JExporter.dll 옆에 Lic\\jlab.lic 를 두세요.") + contact;
                case LicenseErrorCode.MachineNotLicensed:
                    return (zh ? "此电脑未获得授权。" : "이 PC는 라이선스에 등록되어 있지 않습니다.") + contact;
                case LicenseErrorCode.AppDenied:
                    return (zh ? "没有使用本程序的权限。" : "이 프로그램을 사용할 권한이 없습니다.") + contact;
                case LicenseErrorCode.Expired:
                    return (zh ? "许可证已过期。" : "라이선스가 만료되었습니다.") + contact;
                case LicenseErrorCode.KeysMissing:
                    return (zh ? "无法读取许可证验证密钥。" : "라이선스 검증 키를 읽지 못했습니다.") + contact;
                default:
                    return (zh ? "许可证文件无效或已被修改。" : "라이선스 파일이 올바르지 않거나 변경되었습니다.") + contact;
            }
        }
    }
}
