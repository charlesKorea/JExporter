using System.Collections.Generic;

namespace JExporter
{
    /// <summary>
    /// M-Link DTO 좌표 보정 확장 메서드 (레거시 호환용).
    /// 현재 M-Link Export는 도면 원점(0,0) 기준 PosX/Y를 그대로 사용하며 이 메서드는 호출하지 않는다.
    /// </summary>
    public static class MLinkCoordinateExtensions
    {
        /// <summary>
        /// 모든 DTO의 좌표(PosX/Y)에서 도면 기준점을 빼서 보정한다.
        /// </summary>
        public static IList<MLinkAutoDesignDTO> ApplyBasePointOffset(
            this IList<MLinkAutoDesignDTO> nozzles,
            MLinkBasePoint basePoint)
        {
            if (nozzles == null || basePoint.IsOrigin)
                return nozzles;

            foreach (var dto in nozzles)
            {
                if (dto == null)
                    continue;

                dto.PosX -= basePoint.X;
                dto.PosY -= basePoint.Y;
            }

            return nozzles;
        }
    }
}
