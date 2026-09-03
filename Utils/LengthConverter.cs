using System;

namespace JExporter
{
    public class LengthConverter
    {
        private const double InchesToMillimeters = 25.4;
        private const double MillimetersToInches = 1 / 25.4;

        public static double InchToMm(double inches)
        {
            return inches * InchesToMillimeters;
        }

        public static double MmToInch(double millimeters)
        {
            return millimeters * MillimetersToInches;
        }

        public static double InchToMm(double inches, int decimalPlaces)
        {
            return Math.Round(inches * InchesToMillimeters, decimalPlaces);
        }

        public static double MmToInch(double millimeters, int decimalPlaces)
        {
            return Math.Round(millimeters * MillimetersToInches, decimalPlaces);
        }
    }
}
