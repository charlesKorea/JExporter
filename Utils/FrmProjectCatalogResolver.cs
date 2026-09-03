using System;

namespace JExporter
{
    /// <summary>
    /// W5D PROJECT / 라인 코드 → FRM 프로젝트 DB 카탈로그명.
    /// CAD GetObjectPocData와 동일하게 '-' → '_' 변환 후 {catalog}.dbo.* 3-part name 사용.
    /// </summary>
    public static class FrmProjectCatalogResolver
    {
        /// <summary>
        /// 예: X1→X1, X2→X2, X2-2→X2_2, P4-1→P4_1.
        /// </summary>
        public static string ResolveCatalog(string project)
        {
            if (string.IsNullOrWhiteSpace(project))
                return null;

            string p = project.Trim();
            if (p.Equals("ERROR", StringComparison.OrdinalIgnoreCase))
                return null;

            return p.Replace("-", "_");
        }

        /// <summary>3-part 테이블 접두사. 예: X1.dbo.</summary>
        public static string ResolveTablePath(string project)
        {
            string catalog = ResolveCatalog(project);
            return string.IsNullOrEmpty(catalog) ? null : catalog + ".dbo.";
        }
    }
}
