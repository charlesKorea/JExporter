using System.Collections.Generic;
using System.Linq;

namespace JExporter
{
    /// <summary>
    /// 표준 "Nozzle Info" 블록 여부를 판별한다.
    /// 필수 속성 태그가 없으면 비표준으로 간주한다.
    /// </summary>
    public static class MLinkNozzleBlockValidator
    {
        /// <summary>표준 Nozzle Info 블록 이름.</summary>
        public const string StandardBlockName = "Nozzle Info";

        /// <summary>표준 블록에 반드시 있어야 하는 속성 태그.</summary>
        private static readonly string[] RequiredAttributeTags = { "CODE", "NO" };

        /// <summary>표준 블록에 권장되는 속성 태그(없어도 DTO 생성은 가능).</summary>
        private static readonly string[] RecommendedAttributeTags = { "LATERAL-NO", "UT", "SIZE" };

        /// <summary>
        /// 블록 이름과 속성 사전을 기준으로 표준 Nozzle Info 블록인지 판별한다.
        /// </summary>
        public static bool IsStandardNozzleBlock(string blockName, IReadOnlyDictionary<string, string> attributes, out string reason)
        {
            reason = null;

            if (blockName != StandardBlockName)
            {
                reason = $"블록 이름 불일치 (기대: '{StandardBlockName}', 실제: '{blockName ?? "(null)"}')";
                return false;
            }

            if (attributes == null || attributes.Count == 0)
            {
                reason = "속성(Attribute)이 없음";
                return false;
            }

            var missingRequired = RequiredAttributeTags
                .Where(tag => !attributes.TryGetValue(tag, out string value) || string.IsNullOrWhiteSpace(value))
                .ToList();

            if (missingRequired.Count > 0)
            {
                reason = $"필수 속성 누락: {string.Join(", ", missingRequired)}";
                return false;
            }

            return true;
        }

        /// <summary>권장 속성 중 누락된 태그 목록을 반환한다.</summary>
        public static IReadOnlyList<string> GetMissingRecommendedTags(IReadOnlyDictionary<string, string> attributes)
        {
            if (attributes == null || attributes.Count == 0)
                return RecommendedAttributeTags.ToList();

            return RecommendedAttributeTags
                .Where(tag => !attributes.TryGetValue(tag, out string value) || string.IsNullOrWhiteSpace(value))
                .ToList();
        }
    }
}
