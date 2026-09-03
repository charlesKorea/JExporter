using System;
using System.Text;

using Autodesk.AutoCAD.EditorInput;


namespace JExporter
{
    public static class CadEditorHelper
    {
        public static void WriteEdAndLog(Editor ed, string log)
        {
            ed.WriteMessage(log);
            Logger.Info(log);
        }

        public static string DecToAlphabet(int num)
        {
            int rest;
            string alphabet;

            byte[] asciiA = Encoding.ASCII.GetBytes("A");
            rest = num % 26;
            asciiA[0] += (byte)rest;

            alphabet = Encoding.ASCII.GetString(asciiA);

            num = num / 26 - 1;
            if (num > -1)
            {
                alphabet = alphabet.Insert(0, DecToAlphabet(num));
            }

            return alphabet;
        }

        public static string NumberFormat(int n)
        {
            if (n == 0)
                return "0";
            return string.Format("{0:#,###}", n);
        }

        public static string NumberFormat(double n)
        {
            if (n == 0)
                return "0";
            return string.Format("{0:#,###}", n);
        }

        public static int GetIntPercentage(int total, int issues)
        {
            if (total == 0 || issues == 0)
                return -1;

            double value = Convert.ToDouble(issues) / Convert.ToDouble(total);
            value = Math.Round(value * 100, 1);
            return Convert.ToInt32(value);
        }
    }
}
