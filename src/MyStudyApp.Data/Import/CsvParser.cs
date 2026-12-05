using System.Text;

namespace MyStudyApp.Data.Import;

/// <summary>Một dòng dữ liệu thô từ CSV (đã tách theo RFC 4180, chưa validate).</summary>
public sealed class CsvRow
{
    public CsvRow(int lineNumber, IReadOnlyList<string> fields)
    {
        LineNumber = lineNumber;
        Fields = fields;
    }

    /// <summary>Số dòng trong file (tính cả header, bắt đầu từ 1).</summary>
    public int LineNumber { get; }

    public IReadOnlyList<string> Fields { get; }
}

/// <summary>
/// Parser CSV tối giản theo RFC 4180: UTF-8 (BOM optional), phân cách dấu phẩy,
/// trường có thể bọc trong "..." và chứa dấu phẩy / xuống dòng / "" escaped.
/// </summary>
public static class CsvParser
{
    public const int MaxRows = 10_000;

    public static List<CsvRow> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text[1..];
        }

        var rows = new List<CsvRow>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var line = 1;
        var rowStartLine = 1;
        var i = 0;

        while (i < text.Length)
        {
            var c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i += 2;
                        continue;
                    }

                    inQuotes = false;
                    i++;
                    continue;
                }

                if (c == '\n')
                {
                    line++;
                }

                field.Append(c);
                i++;
                continue;
            }

            switch (c)
            {
                case '"' when field.Length == 0:
                    inQuotes = true;
                    i++;
                    break;

                case ',':
                    fields.Add(field.ToString().Trim());
                    field.Clear();
                    i++;
                    break;

                case '\r':
                    i++;
                    break;

                case '\n':
                    fields.Add(field.ToString().Trim());
                    field.Clear();
                    if (fields.Any(f => f.Length > 0))
                    {
                        rows.Add(new CsvRow(rowStartLine, fields.ToArray()));
                        if (rows.Count > MaxRows)
                        {
                            throw new InvalidOperationException($"File has more than {MaxRows} rows.");
                        }
                    }

                    fields.Clear();
                    line++;
                    rowStartLine = line;
                    i++;
                    break;

                default:
                    field.Append(c);
                    i++;
                    break;
            }
        }

        if (inQuotes)
        {
            throw new InvalidOperationException("File has an unterminated quoted field.");
        }

        fields.Add(field.ToString().Trim());
        if (fields.Any(f => f.Length > 0))
        {
            rows.Add(new CsvRow(rowStartLine, fields.ToArray()));
            if (rows.Count > MaxRows)
            {
                throw new InvalidOperationException($"File has more than {MaxRows} rows.");
            }
        }

        return rows;
    }

    public static string Write(IEnumerable<IEnumerable<string>> rows)
    {
        var builder = new StringBuilder();
        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(",", row.Select(Escape)));
        }

        return builder.ToString();
    }

    private static string Escape(string value)
    {
        value ??= string.Empty;
        return value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }
}
