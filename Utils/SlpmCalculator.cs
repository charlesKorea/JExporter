namespace JExporter
{
    public static class SlpmCalculator
    {
        public static double GetSLPMFromPOC(string ut, string size)
        {
            if (!int.TryParse(size, out int mmSize)) return -1;

            if (ut == "PA")
            {
                if (mmSize == 6 || mmSize == 8) return 70;
                if (mmSize == 10 || mmSize == 12) return 200;
                if (mmSize == 13 || mmSize == 15) return 370;
                if (mmSize == 19 || mmSize == 20) return 750;
                if (mmSize == 25) return 1300;
                if (mmSize == 40) return 3900;
                if (mmSize == 50) return 7450;
            }
            else if (ut == "HPA")
            {
                if (mmSize == 6 || mmSize == 8) return 90;
                if (mmSize == 10 || mmSize == 12) return 230;
                if (mmSize == 13 || mmSize == 15) return 400;
                if (mmSize == 19 || mmSize == 20) return 800;
                if (mmSize == 25) return 1390;
                if (mmSize == 40) return 4150;
                if (mmSize == 50) return 7900;
            }
            else if (StringHelper.IsStringContains(ut, "PCW") ||
                StringHelper.IsStringContains(ut, "LTS") || StringHelper.IsStringContains(ut, "LTR") ||
                StringHelper.IsStringContains(ut, "BCW") ||
                StringHelper.IsStringContains(ut, "NW") ||
                StringHelper.IsStringContains(ut, "LPS") || StringHelper.IsStringContains(ut, "LPR") ||
                StringHelper.IsStringContains(ut, "DW"))
            {
                if (mmSize == 6 || mmSize == 8) return 0.7;
                if (mmSize == 10 || mmSize == 12) return 3;
                if (mmSize == 13 || mmSize == 15) return 6;
                if (mmSize == 19 || mmSize == 20) return 14;
                if (mmSize == 25) return 25;
                if (mmSize == 40) return 70;
                if (mmSize == 50) return 130;
                if (mmSize == 65) return 250;
            }
            else
            {
                if (mmSize == 6 || mmSize == 8) return 60;
                if (mmSize == 10 || mmSize == 12) return 175;
                if (mmSize == 13 || mmSize == 15) return 320;
                if (mmSize == 19 || mmSize == 20) return 670;
                if (mmSize == 25) return 1160;
                if (mmSize == 40) return 3450;
                if (mmSize == 50) return 6600;
            }

            return -1;
        }

        public static string MMConvertInch(string mm)
        {
            if (mm == "6" || mm == "8") return "1/4\"";
            if (mm == "10" || mm == "12") return "3/8\"";
            if (mm == "13" || mm == "15") return "1/2\"";
            if (mm == "19" || mm == "20") return "3/4\"";
            if (mm == "25") return "1\"";
            if (mm == "40") return "1 1/2\"";
            if (mm == "50") return "2\"";

            return "???";
        }
    }
}
