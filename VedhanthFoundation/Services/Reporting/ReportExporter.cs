using System.Globalization;
using System.Text;
using System.Xml;
using System.IO.Compression;
using VedhanthFoundation.Services.Contracts;

namespace VedhanthFoundation.Services.Reporting;

/// <summary>
/// Turns a report into a file. Cell text is always written as text, never as a formula, so a
/// value such as "=1+1" or a leading "=" typed into a note cannot execute in the spreadsheet.
/// </summary>
public static class ReportExporter
{
    private static readonly string[] FormulaTriggers = { "=", "+", "-", "@", "\t", "\r", "\n" };

    public static string FileName(ReportResult result, string extension)
    {
        var slug = new string(result.Key.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-').ToArray());
        return $"{slug}-{DateTime.UtcNow:yyyyMMdd-HHmm}.{extension}";
    }

    public static byte[] ToCsv(ReportResult result)
    {
        var builder = new StringBuilder();

        builder.AppendLine(Row(result.Columns.Select(c => c.Label)));
        foreach (var row in result.Rows)
        {
            builder.AppendLine(Row(row.Cells));
        }

        if (result.Summary.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("Summary");
            foreach (var item in result.Summary)
            {
                builder.AppendLine(Row(new[] { item.Label, item.Value }));
            }
        }

        builder.AppendLine();
        builder.AppendLine(Row(new[]
        {
            "Generated",
            result.GeneratedAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture),
            "Window",
            DateWindow(result.FromUtc, result.ToUtc),
            "Range",
            RangeLabel(result.Range)
        }));

        // UTF-8 BOM keeps Indian-language names intact when opened in Excel.
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
    }

    private static string Row(IEnumerable<string> cells)
        => string.Join(",", cells.Select(Quote));

    private static string Quote(string? value)
    {
        var text = Neutralise(value);
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>Prefixes risky leading characters with an apostrophe so spreadsheet apps keep the text inert.</summary>
    public static string Neutralise(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Length == 0) return text;

        // Some importers trim leading spaces before parsing, so "  =1+1" is checked as well as "=1+1".
        var probe = text.TrimStart(' ');
        if (FormulaTriggers.Any(t => probe.StartsWith(t, StringComparison.Ordinal)))
        {
            return "'" + text;
        }

        return text;
    }

    public static string DateWindow(DateTime? fromUtc, DateTime? toUtc)
    {
        var from = fromUtc is null ? "start of records" : fromUtc.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var to = toUtc is null ? "today" : toUtc.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return $"{from} to {to}";
    }

    public static string RangeLabel(ReportRange range) => range switch
    {
        ReportRange.Last7Days => "Last 7 days",
        ReportRange.Last30Days => "Last 30 days",
        ReportRange.Last90Days => "Last 90 days",
        ReportRange.YearToDate => "Year to date",
        ReportRange.AllTime => "All time",
        ReportRange.Custom => "Custom range",
        _ => "Last 30 days"
    };

    /// <summary>
    /// Minimal SpreadsheetML (xlsx) writer: one sheet, inline strings, numeric cells typed by column kind.
    /// Kept dependency-free so the portal needs no extra package for exports.
    /// </summary>
    public static byte[] ToXlsx(ReportResult result, string sheetName = "Report")
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddEntry(archive, "[Content_Types].xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
                </Types>
                """);

            AddEntry(archive, "_rels/.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);

            AddEntry(archive, "xl/workbook.xml",
                $"""
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets><sheet name="{XmlEscape(SafeSheetName(sheetName))}" sheetId="1" r:id="rId1"/></sheets>
                </workbook>
                """);

            AddEntry(archive, "xl/_rels/workbook.xml.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
                </Relationships>
                """);

            AddEntry(archive, "xl/styles.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts>
                  <fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills>
                  <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
                  <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
                  <cellXfs count="2">
                    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
                    <xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1"/>
                  </cellXfs>
                </styleSheet>
                """);

            AddEntry(archive, "xl/worksheets/sheet1.xml", SheetXml(result));
        }

        return stream.ToArray();
    }

    private static string SheetXml(ReportResult result)
    {
        var xml = new StringBuilder();
        var rowIndex = 1;

        xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        xml.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        xml.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");
        xml.Append("<sheetData>");

        xml.Append($"<row r=\"{rowIndex++}\">");
        foreach (var column in result.Columns)
        {
            xml.Append(InlineCell(column.Label, header: true));
        }
        xml.Append("</row>");

        foreach (var row in result.Rows)
        {
            xml.Append($"<row r=\"{rowIndex++}\">");
            for (var i = 0; i < row.Cells.Count; i++)
            {
                var column = i < result.Columns.Count ? result.Columns[i] : null;
                xml.Append(Cell(row.Cells[i], column));
            }
            xml.Append("</row>");
        }

        if (result.Summary.Count > 0)
        {
            rowIndex++;
            xml.Append($"<row r=\"{rowIndex++}\">");
            xml.Append(InlineCell("Summary", header: true));
            xml.Append("</row>");
            foreach (var item in result.Summary)
            {
                xml.Append($"<row r=\"{rowIndex++}\">");
                xml.Append(InlineCell(item.Label));
                xml.Append(InlineCell(item.Value));
                xml.Append("</row>");
            }
        }

        xml.Append("</sheetData></worksheet>");
        return xml.ToString();
    }

    private static string Cell(string? value, ReportColumn? column)
    {
        var text = value ?? string.Empty;
        if (column is not null && column.IsNumeric && TryNumber(text, out var number))
        {
            return $"<c><v>{number.ToString("0.####", CultureInfo.InvariantCulture)}</v></c>";
        }

        return InlineCell(text);
    }

    private static bool TryNumber(string text, out double number)
    {
        var cleaned = text.Replace(",", string.Empty, StringComparison.Ordinal)
            .Replace("₹", string.Empty, StringComparison.Ordinal)
            .Replace("INR", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("%", string.Empty, StringComparison.Ordinal)
            .Trim();
        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
    }

    private static string InlineCell(string? value, bool header = false)
    {
        var style = header ? " s=\"1\"" : string.Empty;
        return $"<c{style} t=\"inlineStr\"><is><t xml:space=\"preserve\">{XmlEscape(value ?? string.Empty)}</t></is></c>";
    }

    private static string XmlEscape(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            switch (ch)
            {
                case '&': builder.Append("&amp;"); break;
                case '<': builder.Append("&lt;"); break;
                case '>': builder.Append("&gt;"); break;
                case '"': builder.Append("&quot;"); break;
                case '\'': builder.Append("&apos;"); break;
                default:
                    // Control characters are illegal in XML 1.0.
                    if (ch < 0x20 && ch is not ('\t' or '\n' or '\r')) builder.Append(' ');
                    else builder.Append(ch);
                    break;
            }
        }

        return builder.ToString();
    }

    private static string SafeSheetName(string name)
    {
        var cleaned = new string(name.Where(c => c is not ('\\' or '/' or '?' or '*' or '[' or ']' or ':')).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "Report" : cleaned[..Math.Min(31, cleaned.Length)];
    }

    private static void AddEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content.Trim());
    }
}
