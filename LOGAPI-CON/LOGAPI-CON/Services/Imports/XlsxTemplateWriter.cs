using System.IO.Compression;
using System.Security;
using System.Text;

namespace LOGAPI_CON.Services.Imports;

/// <summary>Tipo de dato esperado en una columna: define la validación de Excel y la alineación.</summary>
public enum TemplateColumnKind { Text, Number, YesNo }

/// <summary>Columna de plantilla. <paramref name="Header"/> debe ser el encabezado que reconoce el importador.</summary>
public sealed record TemplateColumn(
    string Header,
    string Description,
    bool Required = false,
    TemplateColumnKind Kind = TemplateColumnKind.Text,
    double Width = 16);

/// <summary>Definición completa de una plantilla: hoja de captura + hoja de instrucciones.</summary>
public sealed record XlsxTemplate(
    string Title,
    string Subtitle,
    IReadOnlyList<TemplateColumn> Columns,
    IReadOnlyList<IReadOnlyList<string>> SampleRows,
    IReadOnlyList<string> Notes);

/// <summary>
/// Genera plantillas .xlsx con formato corporativo sin dependencias externas (Open XML a mano, como el lector).
///
/// Contrato con <see cref="SpreadsheetReader"/> (por eso la importación no cambia):
/// <list type="bullet">
/// <item>La hoja de captura es la PRIMERA (<c>xl/worksheets/sheet1.xml</c>): el lector solo lee esa.</item>
/// <item>La fila 1 son exactamente los encabezados (el lector toma la primera fila no vacía como encabezado),
/// así que el título y la guía viven en la segunda hoja, «Instrucciones».</item>
/// <item>Todas las celdas son cadenas inline (<c>t="inlineStr"</c>): el lector las lee tal cual, sin que Excel
/// convierta claves como «0012» en números ni cambie el separador decimal.</item>
/// </list>
/// Formato: encabezados con los colores de la marca (azul #0272EA = obligatoria, marino #001D3C = opcional),
/// fila congelada, filtro, anchos por columna, filas de ejemplo diferenciadas y validación de datos
/// (Sí/No con lista desplegable, números ≥ 0).
/// </summary>
public static class XlsxTemplateWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Filas con validación de datos (cubre el máximo de una carga).</summary>
    private const int ValidatedRows = SpreadsheetReader.MaxDataRows + 1;

    // Índices de estilo (cellXfs) definidos en StylesXml.
    private const int HeaderRequired = 1, HeaderOptional = 2, Sample = 3, SampleNumber = 4, Title = 5, Subtitle = 6,
        GuideHeader = 7, GuideText = 8, GuideRequired = 9, GuideOptional = 10, Note = 11, GuideColumn = 12, TextInput = 13;

    public static byte[] Build(XlsxTemplate template)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(zip, "[Content_Types].xml", ContentTypesXml);
            Add(zip, "_rels/.rels", RootRelsXml);
            Add(zip, "docProps/app.xml", AppXml);
            Add(zip, "docProps/core.xml", CoreXml(template.Title));
            Add(zip, "xl/workbook.xml", WorkbookXml(template.Columns.Count));
            Add(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml);
            Add(zip, "xl/styles.xml", StylesXml);
            Add(zip, "xl/worksheets/sheet1.xml", DataSheetXml(template));
            Add(zip, "xl/worksheets/sheet2.xml", GuideSheetXml(template));
        }

        return memory.ToArray();
    }

    // ------------------------------------------------------------------ Hoja 1: captura

    private static string DataSheetXml(XlsxTemplate template)
    {
        var columns = template.Columns;
        var last = ColumnName(columns.Count - 1);
        var xml = new StringBuilder();

        xml.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""")
           .Append("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">""")
           .Append("""<sheetPr><tabColor rgb="FF0272EA"/></sheetPr>""")
           .Append($"""<dimension ref="A1:{last}{template.SampleRows.Count + 1}"/>""")
           .Append("""<sheetViews><sheetView workbookViewId="0" tabSelected="1" zoomScale="110"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/><selection pane="bottomLeft" activeCell="A2" sqref="A2"/></sheetView></sheetViews>""")
           .Append("""<sheetFormatPr defaultRowHeight="18" customHeight="1"/>""");

        xml.Append("<cols>");
        for (var index = 0; index < columns.Count; index++)
        {
            xml.Append($"""<col min="{index + 1}" max="{index + 1}" width="{columns[index].Width.ToString(System.Globalization.CultureInfo.InvariantCulture)}" customWidth="1"{(columns[index].Kind == TemplateColumnKind.Text ? $" style=\"{TextInput}\"" : string.Empty)}/>""");
        }
        xml.Append("</cols><sheetData>");

        // Fila 1: encabezados EXACTOS que espera el importador.
        xml.Append("""<row r="1" ht="30" customHeight="1">""");
        for (var index = 0; index < columns.Count; index++)
        {
            Cell(xml, index, 1, columns[index].Header, columns[index].Required ? HeaderRequired : HeaderOptional);
        }
        xml.Append("</row>");

        for (var row = 0; row < template.SampleRows.Count; row++)
        {
            var number = row + 2;
            xml.Append($"""<row r="{number}">""");
            for (var index = 0; index < columns.Count; index++)
            {
                var value = index < template.SampleRows[row].Count ? template.SampleRows[row][index] : string.Empty;
                Cell(xml, index, number, value, columns[index].Kind == TemplateColumnKind.Text ? Sample : SampleNumber);
            }
            xml.Append("</row>");
        }

        xml.Append("</sheetData>")
           .Append($"""<autoFilter ref="A1:{last}1"/>""");

        var validations = new List<string>();
        for (var index = 0; index < columns.Count; index++)
        {
            var range = $"{ColumnName(index)}2:{ColumnName(index)}{ValidatedRows}";
            var column = columns[index];
            switch (column.Kind)
            {
                case TemplateColumnKind.YesNo:
                    validations.Add($"""<dataValidation type="list" allowBlank="1" showInputMessage="1" showErrorMessage="1" errorTitle="Valor no válido" error="Escribe Si o No." promptTitle="{Escape(column.Header)}" prompt="Si o No" sqref="{range}"><formula1>"Si,No"</formula1></dataValidation>""");
                    break;
                case TemplateColumnKind.Number:
                    validations.Add($"""<dataValidation type="decimal" operator="greaterThanOrEqual" allowBlank="1" showErrorMessage="1" errorStyle="warning" errorTitle="Número no válido" error="Captura un número mayor o igual a 0 (sin símbolos ni texto)." sqref="{range}"><formula1>0</formula1></dataValidation>""");
                    break;
            }
        }

        if (validations.Count > 0)
        {
            xml.Append($"""<dataValidations count="{validations.Count}">""").Append(string.Concat(validations)).Append("</dataValidations>");
        }

        xml.Append("""<pageMargins left="0.5" right="0.5" top="0.6" bottom="0.6" header="0.3" footer="0.3"/>""")
           .Append("""<pageSetup orientation="landscape" fitToWidth="1" fitToHeight="0"/>""")
           .Append("</worksheet>");
        return xml.ToString();
    }

    // ------------------------------------------------------------------ Hoja 2: instrucciones

    private static string GuideSheetXml(XlsxTemplate template)
    {
        var xml = new StringBuilder();
        xml.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""")
           .Append("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">""")
           .Append("""<sheetPr><tabColor rgb="FF001D3C"/></sheetPr>""")
           .Append("""<sheetViews><sheetView workbookViewId="0" showGridLines="0"/></sheetViews>""")
           .Append("""<sheetFormatPr defaultRowHeight="18" customHeight="1"/>""")
           .Append("""<cols><col min="1" max="1" width="24" customWidth="1"/><col min="2" max="2" width="14" customWidth="1"/><col min="3" max="3" width="72" customWidth="1"/><col min="4" max="4" width="24" customWidth="1"/></cols>""")
           .Append("<sheetData>");

        var row = 1;
        xml.Append($"""<row r="{row}" ht="34" customHeight="1">""");
        Cell(xml, 0, row, template.Title, Title);
        for (var index = 1; index < 4; index++) Cell(xml, index, row, string.Empty, Title);
        xml.Append("</row>");

        row++;
        xml.Append($"""<row r="{row}" ht="22" customHeight="1">""");
        Cell(xml, 0, row, template.Subtitle, Subtitle);
        for (var index = 1; index < 4; index++) Cell(xml, index, row, string.Empty, Subtitle);
        xml.Append("</row>");

        row += 2;
        xml.Append($"""<row r="{row}" ht="24" customHeight="1">""");
        Cell(xml, 0, row, "Columna", GuideHeader);
        Cell(xml, 1, row, "Uso", GuideHeader);
        Cell(xml, 2, row, "Qué capturar", GuideHeader);
        Cell(xml, 3, row, "Ejemplo", GuideHeader);
        xml.Append("</row>");

        for (var index = 0; index < template.Columns.Count; index++)
        {
            row++;
            var column = template.Columns[index];
            var example = template.SampleRows.Count > 0 && index < template.SampleRows[0].Count ? template.SampleRows[0][index] : string.Empty;
            xml.Append($"""<row r="{row}">""");
            Cell(xml, 0, row, column.Header, GuideColumn);
            Cell(xml, 1, row, column.Required ? "Obligatoria" : "Opcional", column.Required ? GuideRequired : GuideOptional);
            Cell(xml, 2, row, column.Description, GuideText);
            Cell(xml, 3, row, example, GuideText);
            xml.Append("</row>");
        }

        row++;
        foreach (var note in template.Notes)
        {
            row++;
            xml.Append($"""<row r="{row}">""");
            Cell(xml, 0, row, "• " + note, Note);
            xml.Append("</row>");
        }

        xml.Append("</sheetData>")
           .Append("""<mergeCells count="2"><mergeCell ref="A1:D1"/><mergeCell ref="A2:D2"/></mergeCells>""")
           .Append("""<pageMargins left="0.5" right="0.5" top="0.6" bottom="0.6" header="0.3" footer="0.3"/>""")
           .Append("</worksheet>");
        return xml.ToString();
    }

    // ------------------------------------------------------------------ Utilidades

    private static void Cell(StringBuilder xml, int column, int row, string value, int style)
    {
        var reference = $"{ColumnName(column)}{row}";
        if (string.IsNullOrEmpty(value))
        {
            xml.Append($"""<c r="{reference}" s="{style}"/>""");
            return;
        }

        xml.Append($"""<c r="{reference}" s="{style}" t="inlineStr"><is><t xml:space="preserve">{Escape(value)}</t></is></c>""");
    }

    /// <summary>0 → A, 25 → Z, 26 → AA.</summary>
    private static string ColumnName(int index)
    {
        var name = string.Empty;
        for (var value = index + 1; value > 0; value = (value - 1) / 26)
        {
            name = (char)('A' + (value - 1) % 26) + name;
        }
        return name;
    }

    private static string Escape(string value) => SecurityElement.Escape(value) ?? string.Empty;

    private static void Add(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private const string ContentTypesXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/><Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/><Override PartName="/docProps/app.xml" ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/></Types>""";

    private const string RootRelsXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/><Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties" Target="docProps/app.xml"/></Relationships>""";

    private const string AppXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties"><Application>LOGAPI-CON</Application></Properties>""";

    private static string CoreXml(string title) =>
        $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:dcterms="http://purl.org/dc/terms/" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"><dc:title>{Escape(title)}</dc:title><dc:creator>Construpac · LOGAPI-CON</dc:creator><dcterms:created xsi:type="dcterms:W3CDTF">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</dcterms:created></cp:coreProperties>""";

    private static string WorkbookXml(int columnCount) =>
        $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><bookViews><workbookView activeTab="0"/></bookViews><sheets><sheet name="Datos" sheetId="1" r:id="rId1"/><sheet name="Instrucciones" sheetId="2" r:id="rId2"/></sheets><definedNames><definedName name="_xlnm._FilterDatabase" localSheetId="0" hidden="1">Datos!$A$1:${ColumnName(columnCount - 1)}$1</definedName></definedNames></workbook>""";

    private const string WorkbookRelsXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet2.xml"/><Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>""";

    /// <summary>
    /// Paleta corporativa: azul #0272EA (acento), marino #001D3C (base), hielo #EAF3FE (ejemplos), pizarra #CBD5E1 (bordes).
    /// cellXfs: 0 normal · 1 encabezado obligatorio · 2 encabezado opcional · 3 ejemplo texto · 4 ejemplo número ·
    /// 5 título · 6 subtítulo · 7 encabezado de guía · 8 texto de guía · 9 «Obligatoria» · 10 «Opcional» · 11 nota · 12 nombre de columna · 13 captura de texto.
    /// </summary>
    private const string StylesXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>"""
        + """<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">"""
        + """<fonts count="8">"""
        + """<font><sz val="11"/><color rgb="FF1F2937"/><name val="Calibri"/><family val="2"/></font>"""
        + """<font><b/><sz val="11"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font>"""
        + """<font><i/><sz val="11"/><color rgb="FF334155"/><name val="Calibri"/><family val="2"/></font>"""
        + """<font><b/><sz val="18"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font>"""
        + """<font><sz val="11"/><color rgb="FFDBEAFE"/><name val="Calibri"/><family val="2"/></font>"""
        + """<font><b/><sz val="10"/><color rgb="FF0272EA"/><name val="Calibri"/><family val="2"/></font>"""
        + """<font><sz val="10"/><color rgb="FF475569"/><name val="Calibri"/><family val="2"/></font>"""
        + """<font><b/><sz val="11"/><color rgb="FF001D3C"/><name val="Calibri"/><family val="2"/></font>"""
        + """</fonts>"""
        + """<fills count="6">"""
        + """<fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill>"""
        + """<fill><patternFill patternType="solid"><fgColor rgb="FF0272EA"/><bgColor indexed="64"/></patternFill></fill>"""
        + """<fill><patternFill patternType="solid"><fgColor rgb="FF001D3C"/><bgColor indexed="64"/></patternFill></fill>"""
        + """<fill><patternFill patternType="solid"><fgColor rgb="FFEAF3FE"/><bgColor indexed="64"/></patternFill></fill>"""
        + """<fill><patternFill patternType="solid"><fgColor rgb="FFF1F5F9"/><bgColor indexed="64"/></patternFill></fill>"""
        + """</fills>"""
        + """<borders count="3">"""
        + """<border><left/><right/><top/><bottom/><diagonal/></border>"""
        + """<border><left style="thin"><color rgb="FFCBD5E1"/></left><right style="thin"><color rgb="FFCBD5E1"/></right><top style="thin"><color rgb="FFCBD5E1"/></top><bottom style="thin"><color rgb="FFCBD5E1"/></bottom><diagonal/></border>"""
        + """<border><left/><right/><top/><bottom style="medium"><color rgb="FF0272EA"/></bottom><diagonal/></border>"""
        + """</borders>"""
        + """<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>"""
        + """<cellXfs count="14">"""
        + """<xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>"""
        + """<xf numFmtId="49" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>"""
        + """<xf numFmtId="49" fontId="1" fillId="3" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>"""
        + """<xf numFmtId="49" fontId="2" fillId="4" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center"/></xf>"""
        + """<xf numFmtId="49" fontId="2" fillId="4" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>"""
        + """<xf numFmtId="0" fontId="3" fillId="3" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment vertical="center" indent="1"/></xf>"""
        + """<xf numFmtId="0" fontId="4" fillId="3" borderId="2" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center" indent="1"/></xf>"""
        + """<xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center" indent="1"/></xf>"""
        + """<xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf>"""
        + """<xf numFmtId="0" fontId="5" fillId="4" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="top"/></xf>"""
        + """<xf numFmtId="0" fontId="6" fillId="5" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="top"/></xf>"""
        + """<xf numFmtId="0" fontId="6" fillId="0" borderId="0" xfId="0" applyFont="1" applyAlignment="1"><alignment vertical="top"/></xf>"""
        + """<xf numFmtId="0" fontId="7" fillId="0" borderId="1" xfId="0" applyFont="1" applyBorder="1" applyAlignment="1"><alignment vertical="top"/></xf>"""
        // 13: captura de texto (formato @) para que Excel no convierta claves como 0012 en números.
        + """<xf numFmtId="49" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>"""
        + """</cellXfs>"""
        + """<cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>"""
        + """</styleSheet>""";
}
