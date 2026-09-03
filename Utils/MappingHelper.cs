using Autodesk.AutoCAD.Geometry;

namespace JExporter
{
    public static class MappingHelper
    {
        public static Point3d Get5DCoodinate(FRMDBNozzleInfo frmNoz, AFCBlockNozzleInfo afcNoz)
        {
            return new Point3d(frmNoz.X - afcNoz.PositionX, frmNoz.Y - afcNoz.PositionY, frmNoz.Z - afcNoz.PositionZ);
        }

        public static bool GetDataErrorReason(AFCnFRMMapInfo mapInfo, FRMDBNozzleInfo nozInfo, TargetEQPInfo target, out string reason)
        {
            reason = string.Empty;
            if (nozInfo.LINK != "Y")
                return false;

            if (!string.IsNullOrEmpty(nozInfo.CONNECTIONTAG) && (target.EQPID != nozInfo.CONNECTIONTAG))
            {
                reason += $" C.TAG NG!(지정:{target.EQPID}) ";
                return true;
            }

            if (!StringHelper.IsStringContains(mapInfo.cad.FRM_BDI, nozInfo.BIMDESIGNINFO))
            {
                reason += $" BDI 불일치!(지정:{mapInfo.cad.FRM_BDI}) ";
                return true;
            }

            return false;
        }

        public static bool IsMappingUT(string afcUT, string frmUT)
        {
            if (StringHelper.IsStringContains(afcUT, frmUT) || StringHelper.IsStringContains(frmUT, afcUT)) return true;

            if (StringHelper.IsStringContains(afcUT, "fww") && StringHelper.IsStringContains(frmUT, "fww")) return true;
            if (StringHelper.IsStringContains(afcUT, "fww") && StringHelper.IsStringContains(frmUT, "iww1")) return true;
            if (StringHelper.IsStringContains(afcUT, "nfw") && StringHelper.IsStringContains(frmUT, "iww2")) return true;

            return false;
        }
    }
}
