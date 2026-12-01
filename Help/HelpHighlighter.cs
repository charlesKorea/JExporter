using System.Collections.Generic;

namespace JExporter
{
    public enum HighlightKind
    {
        Title,
        Section,
        Step,
        Label,
        Warning,
        Quote,
    }

    public struct HighlightSpan
    {
        public int Start;
        public int Length;
        public HighlightKind Kind;

        public HighlightSpan(int start, int length, HighlightKind kind)
        {
            Start = start;
            Length = length;
            Kind = kind;
        }
    }

    /// <summary>
    /// Help / Release Note 본문에서 색을 입힐 부분을 찾는다. WinForms 에 의존하지 않는다. (jsearchmk HelpHighlighter 와 같은 규칙)
    /// 줄 단위 규칙(제목, 소제목, 단계 번호, 항목 이름, 주의)을 먼저 적용하고 따옴표 안 문구는 나중에 덮어 쓴다.
    /// text 는 RichTextBox.Text 처럼 줄바꿈이 '\n' 이어도 '\r\n' 이어도 된다. 위치는 text 안의 문자 위치다.
    /// </summary>
    public static class HelpHighlighter
    {
        private const int SectionMaxLength = 40;
        private const int LabelMaxLength = 40;
        private const int QuoteMaxLength = 60;

        public static List<HighlightSpan> Spans(string text)
        {
            var result = new List<HighlightSpan>();
            if (string.IsNullOrEmpty(text))
                return result;

            var quotes = new List<HighlightSpan>();
            int pos = 0;
            while (pos <= text.Length)
            {
                int end = text.IndexOf('\n', pos);
                int next = end < 0 ? text.Length + 1 : end + 1;
                if (end < 0)
                    end = text.Length;
                int lineEnd = end;
                if (lineEnd > pos && text[lineEnd - 1] == '\r')
                    lineEnd--;

                AddLine(text, pos, lineEnd, result, quotes);
                pos = next;
            }

            result.AddRange(quotes);
            return result;
        }

        private static void AddLine(string text, int start, int end, List<HighlightSpan> spans, List<HighlightSpan> quotes)
        {
            int first = start;
            while (first < end && (text[first] == ' ' || text[first] == '\t'))
                first++;
            if (first >= end)
                return;

            string line = text.Substring(first, end - first);
            if (IsRule(line))
                return;

            if (line.StartsWith("[한국어]", System.StringComparison.Ordinal) || line.StartsWith("[中文]", System.StringComparison.Ordinal))
            {
                spans.Add(new HighlightSpan(first, line.Length, HighlightKind.Title));
                return;
            }

            int marker = StepMarkerLength(line);
            if (marker > 0)
            {
                spans.Add(new HighlightSpan(first, marker, HighlightKind.Step));
            }
            else if (IsBullet(line))
            {
                int labelStart = 1;
                while (labelStart < line.Length && (line[labelStart] == ' ' || line[labelStart] == '\t'))
                    labelStart++;
                int colon = IndexOfColon(line, labelStart);
                if (colon > labelStart && colon - labelStart <= LabelMaxLength)
                    spans.Add(new HighlightSpan(first + labelStart, colon - labelStart + 1, HighlightKind.Label));
            }
            else if (IsWarning(line))
            {
                spans.Add(new HighlightSpan(first, line.Length, HighlightKind.Warning));
            }
            else if (IsSection(line))
            {
                spans.Add(new HighlightSpan(first, line.Length, HighlightKind.Section));
            }

            AddQuotes(line, first, quotes);
        }

        private static bool IsRule(string line)
        {
            foreach (char c in line)
            {
                if (c != '-' && c != '=' && c != '_')
                    return false;
            }
            return line.Length >= 3;
        }

        private static bool IsBullet(string line)
        {
            return line.Length >= 2 && (line[0] == '-' || line[0] == '•' || line[0] == '・') && (line[1] == ' ' || line[1] == '\t');
        }

        private static int StepMarkerLength(string line)
        {
            char c = line[0];
            if (c >= '①' && c <= '⑳')
                return 1;

            int i = 0;
            while (i < line.Length && line[i] >= '0' && line[i] <= '9')
                i++;
            if (i > 0 && i < line.Length && (line[i] == ')' || line[i] == '）' || line[i] == '.'))
                return i + 1;
            return 0;
        }

        private static int IndexOfColon(string line, int from)
        {
            for (int i = from; i < line.Length; i++)
            {
                if (line[i] == ':' || line[i] == '：')
                    return i;
            }
            return -1;
        }

        private static bool IsWarning(string line)
        {
            return line.IndexOf("주의", System.StringComparison.Ordinal) >= 0 || line.IndexOf("注意", System.StringComparison.Ordinal) >= 0 || line.IndexOf("※", System.StringComparison.Ordinal) >= 0;
        }

        private static bool IsSection(string line)
        {
            if (line.Length > SectionMaxLength)
                return false;

            char last = line[line.Length - 1];
            switch (last)
            {
                case '.':
                case '。':
                case ':':
                case '：':
                case ',':
                case '，':
                case ';':
                case '；':
                    return false;
            }

            return line.IndexOf(" = ", System.StringComparison.Ordinal) < 0 && line.IndexOf('：') < 0;
        }

        private static void AddQuotes(string line, int offset, List<HighlightSpan> quotes)
        {
            int i = 0;
            while (i < line.Length)
            {
                char open = line[i];
                char close = CloseOf(open);
                if (close == '\0')
                {
                    i++;
                    continue;
                }

                int j = line.IndexOf(close, i + 1);
                if (j > i + 1 && j - i - 1 <= QuoteMaxLength)
                {
                    quotes.Add(new HighlightSpan(offset + i, j - i + 1, HighlightKind.Quote));
                    i = j + 1;
                }
                else
                {
                    i++;
                }
            }
        }

        private static char CloseOf(char open)
        {
            switch (open)
            {
                case '\'': return '\'';
                case '「': return '」';
                case '“': return '”';
                case '‘': return '’';
                default: return '\0';
            }
        }
    }
}
