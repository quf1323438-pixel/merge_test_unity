using System;
using System.Collections.Generic;

public static class CsvReader
{
    public static List<string[]> Read(string text)
    {
        List<string[]> rows = new List<string[]>();
        List<string> cells = new List<string>();
        string cell = "";
        bool insideQuotes = false;

        // Excel이 파일 맨 앞에 넣는 표시를 제거한다.
        text = text.TrimStart('\uFEFF');

        for (int i = 0; i < text.Length; i++)
        {
            char character = text[i];

            if (character == '"')
            {
                // 따옴표 두 개는 셀 안의 따옴표 한 개를 의미한다.
                if (insideQuotes && i + 1 < text.Length && text[i + 1] == '"')
                {
                    cell += '"';
                    i++;
                }
                else
                {
                    insideQuotes = !insideQuotes;
                }
            }
            else if (character == ',' && !insideQuotes)
            {
                cells.Add(cell);
                cell = "";
            }
            else if (character == '\n' && !insideQuotes)
            {
                cells.Add(cell);
                rows.Add(cells.ToArray());
                cells.Clear();
                cell = "";
            }
            else if (character != '\r' || insideQuotes)
            {
                cell += character;
            }
        }

        if (insideQuotes)
        {
            throw new FormatException("CSV의 따옴표가 닫히지 않았습니다.");
        }

        // 마지막 줄에 줄바꿈이 없어도 저장한다.
        if (cell.Length > 0 || cells.Count > 0)
        {
            cells.Add(cell);
            rows.Add(cells.ToArray());
        }

        return rows;
    }
}
