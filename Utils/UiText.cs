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
                    return lang == UiLanguage.Chinese ? "请选择要执行的工作流" : "실행할 워크플로우를 선택하세요";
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
                case "license.title":
                    return lang == UiLanguage.Chinese ? "JExporter 许可证" : "JExporter 라이선스";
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
