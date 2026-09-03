using System;

namespace JExporter
{
    public static class FloorResolver
    {
        public static string GetFloorData(string path)
        {
            if (StringHelper.IsStringContains(path, "P20-F1")) return "FSF";
            if (StringHelper.IsStringContains(path, "P20-F2")) return "CSF_FAB";
            if (StringHelper.IsStringContains(path, "P20-F3")) return "CSF_FAB";
            if (StringHelper.IsStringContains(path, "1st") || StringHelper.IsStringContains(path, "1F") || StringHelper.IsStringContains(path, "First")) return "FSF";
            if (StringHelper.IsStringContains(path, "2nd") || StringHelper.IsStringContains(path, "2F") || StringHelper.IsStringContains(path, "Second")) return "CSF_FAB";
            if (StringHelper.IsStringContains(path, "3rd") || StringHelper.IsStringContains(path, "3F") || StringHelper.IsStringContains(path, "Third")) return "CSF_FAB";

            return "Unknown";
        }

        public static string GetFloorDataFromLateral(string LN)
        {
            if (StringHelper.IsStringContains(LN, "1P") || StringHelper.IsStringContains(LN, "1L")) return "FSF";
            if (StringHelper.IsStringContains(LN, "2P") || StringHelper.IsStringContains(LN, "2L")) return "CSF";
            if (StringHelper.IsStringContains(LN, "3P") || StringHelper.IsStringContains(LN, "3L")) return "FAB";

            return "UnKnown";
        }

        /// <summary>
        /// AFC ������Ʈ��� �⵵��� ���� ��ġ�� ������Ʈ ��ġ ����.
        /// ��ҹ��� ���� + ����� �κ� ���ڿ� ��Ī, PH ��Ī ����.
        /// </summary>
        public static bool IsSameProject(string afcFileProject, string targetEQPLocation)
        {
            if (string.IsNullOrWhiteSpace(afcFileProject) || string.IsNullOrWhiteSpace(targetEQPLocation))
                return false;

            if (StringHelper.IsStringContains(targetEQPLocation, afcFileProject)
                || StringHelper.IsStringContains(afcFileProject, targetEQPLocation))
                return true;

            // PH �� X ��Ī (���� ���� ���谡 ���� ���)
            if (StringHelper.IsStringContains(targetEQPLocation, "PH1")
                && string.Equals(afcFileProject, "X2", StringComparison.OrdinalIgnoreCase))
                return true;

            if (StringHelper.IsStringContains(targetEQPLocation, "PH2")
                && string.Equals(afcFileProject, "X2-2", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        public static bool IsSameFloor(string afcFloor, string frmFloor)
        {
            if (StringHelper.IsStringContains(afcFloor, frmFloor) || StringHelper.IsStringContains(frmFloor, afcFloor)) return true;

            if (afcFloor == "CSF_FAB")
            {
                if (StringHelper.IsStringContains(frmFloor, "CSF")) return true;
                if (StringHelper.IsStringContains(frmFloor, "A/F")) return true;
                if (StringHelper.IsStringContains(frmFloor, "FAB")) return true;
            }

            return false;
        }

        /// <summary>���� ���ؽ�Ʈ Floor�� ���� ��(��ǥ ����)�� ��� �� ���� FRM Floor ��.</summary>
        public static bool IsFloorInContext(string contextFloor, string frmFloor)
        {
            if (string.IsNullOrWhiteSpace(contextFloor) || string.IsNullOrWhiteSpace(frmFloor))
                return false;

            if (!contextFloor.Contains(","))
                return IsSameFloor(contextFloor, frmFloor);

            foreach (string part in contextFloor.Split(','))
            {
                string floor = part.Trim();
                if (!string.IsNullOrEmpty(floor) && IsSameFloor(floor, frmFloor))
                    return true;
            }

            return false;
        }
    }
}
