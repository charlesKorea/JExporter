using System;

namespace JExporter
{
    public static class StringHelper
    {
        public static bool IsStringContains(string source, string target)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(target))
                return false;

            return source.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
