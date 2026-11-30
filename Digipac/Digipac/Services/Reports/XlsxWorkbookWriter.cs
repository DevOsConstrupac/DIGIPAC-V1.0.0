using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace Digipac.Services.Reports;

public enum XlsxStyle
{
    Normal = 0,
    Header = 1,
    Money = 2,
    Title = 3,
    Bold = 4,
    MoneyBold = 5,
    Integer = 6,
    Muted = 7,
}

public sealed record XlsxCell(object? Value, XlsxStyle Style = XlsxStyle.Normal)
{
    public static XlsxCell Text(string? value, XlsxStyle style = XlsxStyle.Normal) => new(value ?? string.Empty, style);
    public static XlsxCell Money(decimal value, bool bold = false) => new(value, bold ? XlsxStyle.MoneyBold : XlsxStyle.Money);
    public static XlsxCell Int(int value) => new((decimal)value, XlsxStyle.Integer);
}

public sealed class XlsxSheet(string name, params double[] columnWidths)
{
    public string Name { get; } = name.Length > 31 ? name[..31] : name;
    public IReadOnlyList<double> ColumnWidths { get; } = columnWidths;
    public List<IReadOnlyList<XlsxCell>> Rows { get; } = [];

    /// <summary>Fila (1-based) que queda congelada como encabezado; 0 sin congelar.</summary>
    public int FreezeAfterRow { get; set; }

    public XlsxSheet Row(params XlsxCell[] cells)
    {
        Rows.Add(cells);
        return this;
    }

    public XlsxSheet Blank() => Row();
}

/// <summary>Libro OOXML con varias hojas, estilos de encabezado y formato moneda. Sin dependencias externas.</summary>
public static class XlsxWorkbookWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static byte[] Build(string title, IReadOnlyList<XlsxSheet> sheets)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(zip, "[Content_Types].xml", ContentTypes(sheets.Count));
            Add(zip, "_rels/.rels",
                """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/></Relationships>""");
            Add(zip, "docProps/core.xml",
                $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:dcterms="http://purl.org/dc/terms/" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"><dc:title>{Xml(title)}</dc:title><dc:creator>Digipac</dc:creator><dcterms:created xsi:type="dcterms:W3CDTF">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</dcterms:created></cp:coreProperties>""");
            Add(zip, "xl/workbook.xml", Workbook(sheets));
            Add(zip, "xl/_rels/workbook.xml.rels", WorkbookRels(sheets.Count));
            Add(zip, "xl/styles.xml", Styles);
            for (var index = 0; index < sheets.Count; index++)
            {
                Add(zip, $"xl/worksheets/sheet{index + 1}.xml", Sheet(sheets[index], index == 0));
            }
        }

        return memory.ToArray();
    }

    private static string ContentTypes(int sheets)
    {
        var builder = new StringBuilder("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/><Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>""");
        for (var index = 1; index <= sheets; index++)
        {
            builder.Append($"""<Override PartName="/xl/worksheets/sheet{index}.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>""");
        }

        return builder.Append("</Types>").ToString();
    }

    private static string Workbook(IReadOnlyList<XlsxSheet> sheets)
    {
        var builder = new StringBuilder("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets>""");
        for (var index = 0; index < sheets.Count; index++)
        {
            builder.Append($"""<sheet name="{Xml(SafeSheetName(sheets[index].Name))}" sheetId="{index + 1}" r:id="rId{index + 1}"/>""");
        }

        return builder.Append("</sheets></workbook>").ToString();
    }

    private static string WorkbookRels(int sheets)
    {
        var builder = new StringBuilder("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">""");
        for (var index = 1; index <= sheets; index++)
        {
            builder.Append($"""<Relationship Id="rId{index}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{index}.xml"/>""");
        }

        builder.Append($"""<Relationship Id="rId{sheets + 1}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>""");
        return builder.Append("</Relationships>").ToString();
    }

    private static string Sheet(XlsxSheet sheet, bool selected)
    {
        var builder = new StringBuilder("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">""");
        builder.Append($"""<sheetViews><sheetView workbookViewId="0"{(selected ? " tabSelected=\"1\"" : string.Empty)}>""");
        if (sheet.FreezeAfterRow > 0)
        {
            builder.Append($"""<pane ySplit="{sheet.FreezeAfterRow}" topLeftCell="A{sheet.FreezeAfterRow + 1}" activePane="bottomLeft" state="frozen"/>""");
        }

        builder.Append("</sheetView></sheetViews>");

        if (sheet.ColumnWidths.Count > 0)
        {
            builder.Append("<cols>");
            for (var index = 0; index < sheet.ColumnWidths.Count; index++)
            {
                builder.Append($"""<col min="{index + 1}" max="{index + 1}" width="{sheet.ColumnWidths[index].ToString(CultureInfo.InvariantCulture)}" customWidth="1"/>""");
            }

            builder.Append("</cols>");
        }

        builder.Append("<sheetData>");
        for (var rowIndex = 0; rowIndex < sheet.Rows.Count; rowIndex++)
        {
            var row = sheet.Rows[rowIndex];
            builder.Append($"""<row r="{rowIndex + 1}">""");
            for (var column = 0; column < row.Count; column++)
            {
                var cell = row[column];
                var reference = $"{ColumnName(column)}{rowIndex + 1}";
                var style = (int)cell.Style;
                switch (cell.Value)
                {
                    case null:
                        builder.Append($"""<c r="{reference}" s="{style}"/>""");
                        break;
                    case decimal number:
                        builder.Append($"""<c r="{reference}" s="{style}"><v>{number.ToString(CultureInfo.InvariantCulture)}</v></c>""");
                        break;
                    default:
                        builder.Append($"""<c r="{reference}" s="{style}" t="inlineStr"><is><t xml:space="preserve">{Xml(Convert.ToString(cell.Value, CultureInfo.InvariantCulture) ?? string.Empty)}</t></is></c>""");
                        break;
                }
            }

            builder.Append("</row>");
        }

        return builder.Append("</sheetData></worksheet>").ToString();
    }

    private const string Styles =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">""" +
        """<numFmts count="1"><numFmt numFmtId="164" formatCode="&quot;$&quot;#,##0.00"/></numFmts>""" +
        """<fonts count="5"><font><sz val="10"/><name val="Calibri"/></font><font><b/><sz val="10"/><color rgb="FFFFFFFF"/><name val="Calibri"/></font><font><b/><sz val="14"/><color rgb="FF1F2937"/><name val="Calibri"/></font><font><b/><sz val="10"/><name val="Calibri"/></font><font><i/><sz val="9"/><color rgb="FF6B7280"/><name val="Calibri"/></font></fonts>""" +
        """<fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF0272EA"/><bgColor indexed="64"/></patternFill></fill></fills>""" +
        """<borders count="2"><border><left/><right/><top/><bottom/><diagonal/></border><border><left/><right/><top style="thin"><color rgb="FF1F2937"/></top><bottom/><diagonal/></border></borders>""" +
        """<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>""" +
        """<cellXfs count="8">""" +
        """<xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>""" +
        """<xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1"><alignment vertical="center" wrapText="1"/></xf>""" +
        """<xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>""" +
        """<xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1"/>""" +
        """<xf numFmtId="0" fontId="3" fillId="0" borderId="0" xfId="0" applyFont="1"/>""" +
        """<xf numFmtId="164" fontId="3" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyBorder="1"/>""" +
        """<xf numFmtId="1" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>""" +
        """<xf numFmtId="0" fontId="4" fillId="0" borderId="0" xfId="0" applyFont="1"/>""" +
        """</cellXfs><cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles></styleSheet>""";

    private static string SafeSheetName(string name)
    {
        var clean = new string(name.Select(character => "[]:*?/\\".Contains(character) ? '-' : character).ToArray());
        return clean.Length > 31 ? clean[..31] : clean;
    }

    private static string ColumnName(int index)
    {
        var name = string.Empty;
        for (var value = index + 1; value > 0; value = (value - 1) / 26)
        {
            name = (char)('A' + (value - 1) % 26) + name;
        }

        return name;
    }

    private static string Xml(string value) => SecurityElement.Escape(value) ?? string.Empty;

    private static void Add(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(content);
        stream.Write(bytes);
    }
}
