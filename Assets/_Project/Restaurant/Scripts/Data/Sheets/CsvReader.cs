using System;
using System.Collections.Generic;
using System.Text;

namespace Farm.Data.Sheets
{
    /// <summary>
    /// CSV 읽기·쓰기 (RFC 4180). 구글 시트 "CSV로 다운로드"와 엑셀 "CSV UTF-8" 형식을 읽는다.
    /// - 쉼표로 칸을 나누고, 쉼표·따옴표·줄바꿈이 든 칸은 큰따옴표로 감싼다 ("" = 따옴표 한 개).
    /// - 줄 끝은 \n, \r\n 모두 받는다. 맨 앞 BOM은 지운다.
    /// </summary>
    public static class CsvReader
    {
        /// <summary>한 줄 = 칸 목록. Line은 그 줄이 시작하는 파일의 줄 번호(1부터).</summary>
        public class Row
        {
            public int Line { get; }
            public List<string> Cells { get; }

            public Row(int line, List<string> cells)
            {
                Line = line;
                Cells = cells;
            }
        }

        /// <summary>
        /// 바이트를 UTF-8로 읽는다. UTF-8이 아니면(예: 엑셀 기본 "CSV" = CP949) false.
        /// </summary>
        public static bool TryDecodeUtf8(byte[] bytes, out string text)
        {
            text = null;
            if (bytes == null) return false;
            try
            {
                text = new UTF8Encoding(false, true).GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                return false;
            }
            text = StripBom(text);
            return true;
        }

        public static string StripBom(string text) =>
            !string.IsNullOrEmpty(text) && text[0] == '﻿' ? text.Substring(1) : text;

        /// <summary>CSV 글을 줄 목록으로. 닫히지 않은 따옴표가 있으면 error에 이유를 적고 그때까지 읽은 줄을 돌려준다.</summary>
        public static List<Row> Parse(string text, out string error)
        {
            error = null;
            var rows = new List<Row>();
            text = StripBom(text ?? string.Empty);

            var cells = new List<string>();
            var cell = new StringBuilder();
            bool inQuotes = false;
            int line = 1, rowStart = 1, quoteStart = 0;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else
                    {
                        if (c == '\n') line++;
                        if (c != '\r') cell.Append(c);
                    }
                    continue;
                }

                switch (c)
                {
                    case '"':
                        inQuotes = true;
                        quoteStart = line;
                        break;
                    case ',':
                        cells.Add(cell.ToString());
                        cell.Clear();
                        break;
                    case '\r':
                        break;
                    case '\n':
                        cells.Add(cell.ToString());
                        cell.Clear();
                        rows.Add(new Row(rowStart, cells));
                        cells = new List<string>();
                        line++;
                        rowStart = line;
                        break;
                    default:
                        cell.Append(c);
                        break;
                }
            }

            if (inQuotes) error = $"{quoteStart}줄: 큰따옴표가 닫히지 않았어요.";
            if (cell.Length > 0 || cells.Count > 0)
            {
                cells.Add(cell.ToString());
                rows.Add(new Row(rowStart, cells));
            }
            return rows;
        }

        /// <summary>칸 하나를 CSV에 쓸 수 있게 감싼다.</summary>
        public static string Escape(string value)
        {
            value ??= string.Empty;
            bool needQuotes = value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0
                              || value.StartsWith(" ") || value.EndsWith(" ");
            return needQuotes ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }

        public static string WriteRow(IEnumerable<string> cells)
        {
            var parts = new List<string>();
            foreach (var c in cells) parts.Add(Escape(c));
            return string.Join(",", parts);
        }
    }
}
