using System.Globalization;
using System.Text;

namespace Digipac.Services.Reports;

public enum PdfAlign { Left, Right, Center }

public readonly record struct PdfColor(double R, double G, double B)
{
    public static readonly PdfColor Black = new(0.12, 0.14, 0.18);
    public static readonly PdfColor Muted = new(0.42, 0.45, 0.50);
    public static readonly PdfColor Brand = new(0.01, 0.45, 0.92);
    public static readonly PdfColor BrandSoft = new(0.90, 0.95, 1.0);
    public static readonly PdfColor Rule = new(0.82, 0.85, 0.89);
    public static readonly PdfColor Zebra = new(0.97, 0.98, 0.99);
    public static readonly PdfColor White = new(1, 1, 1);
    public static readonly PdfColor Green = new(0.09, 0.55, 0.27);
    public static readonly PdfColor Amber = new(0.80, 0.52, 0.02);
    public static readonly PdfColor Red = new(0.78, 0.16, 0.16);
}

public sealed record PdfColumn(string Header, float Width, PdfAlign Align = PdfAlign.Left);

/// <summary>
/// Generador PDF 1.4 mínimo (carta, Helvetica/Courier estándar con WinAnsiEncoding): texto, líneas, rectángulos,
/// tablas con salto de página y pie "Página X de N". Sin dependencias ni licencias de terceros.
/// </summary>
public sealed class PdfDocumentWriter
{
    public const float PageWidth = 612f;
    public const float PageHeight = 792f;
    public const float Margin = 40f;
    public const float ContentWidth = PageWidth - 2 * Margin;

    private const float BottomLimit = PageHeight - Margin - 24f;

    private readonly List<StringBuilder> _pages = [];
    private readonly string _title;
    private readonly string _footer;
    private StringBuilder _page = null!;

    public PdfDocumentWriter(string title, string footer)
    {
        _title = title;
        _footer = footer;
        NewPage();
    }

    /// <summary>Cursor vertical medido desde el borde superior.</summary>
    public float Y { get; set; }

    public int PageCount => _pages.Count;

    public void NewPage()
    {
        _page = new StringBuilder();
        _pages.Add(_page);
        Y = Margin;
    }

    public void EnsureSpace(float height)
    {
        if (Y + height > BottomLimit) NewPage();
    }

    // ---- Primitivas

    public void Text(float x, float y, string text, float size = 9f, bool bold = false, PdfColor? color = null,
        PdfAlign align = PdfAlign.Left, float? maxWidth = null, bool mono = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        var value = maxWidth is { } limit ? Fit(text, size, bold, limit, mono) : text;
        var width = Measure(value, size, bold, mono);
        var left = align switch
        {
            PdfAlign.Right => x - width,
            PdfAlign.Center => x - width / 2,
            _ => x,
        };

        var font = mono ? "F3" : bold ? "F2" : "F1";
        var c = color ?? PdfColor.Black;
        _page.Append(CultureInfo.InvariantCulture,
            $"BT /{font} {N(size)} Tf {N(c.R)} {N(c.G)} {N(c.B)} rg {N(left)} {N(PageHeight - y - size)} Td ({Escape(value)}) Tj ET\n");
    }

    public void Line(float x1, float y1, float x2, float y2, float width = 0.6f, PdfColor? color = null)
    {
        var c = color ?? PdfColor.Rule;
        _page.Append(CultureInfo.InvariantCulture,
            $"{N(width)} w {N(c.R)} {N(c.G)} {N(c.B)} RG {N(x1)} {N(PageHeight - y1)} m {N(x2)} {N(PageHeight - y2)} l S\n");
    }

    public void Rect(float x, float y, float width, float height, PdfColor fill)
    {
        _page.Append(CultureInfo.InvariantCulture,
            $"{N(fill.R)} {N(fill.G)} {N(fill.B)} rg {N(x)} {N(PageHeight - y - height)} {N(width)} {N(height)} re f\n");
    }

    // ---- Bloques de alto nivel (avanzan el cursor)

    public void Title(string text, string? subtitle = null)
    {
        Rect(0, 0, PageWidth, 6, PdfColor.Brand);
        Text(Margin, Y, text, 16, bold: true, color: PdfColor.Black, maxWidth: ContentWidth);
        Y += 22;
        if (subtitle is not null)
        {
            Text(Margin, Y, subtitle, 9.5f, color: PdfColor.Muted, maxWidth: ContentWidth);
            Y += 16;
        }

        Line(Margin, Y, PageWidth - Margin, Y, 1f, PdfColor.Brand);
        Y += 12;
    }

    public void Heading(string text)
    {
        EnsureSpace(40);
        Y += 6;
        Rect(Margin, Y - 2, 3, 13, PdfColor.Brand);
        Text(Margin + 9, Y, text, 11, bold: true);
        Y += 18;
    }

    public void Paragraph(string text, float size = 8.5f, PdfColor? color = null, bool mono = false)
    {
        foreach (var line in Wrap(text, size, ContentWidth, mono))
        {
            EnsureSpace(size + 3);
            Text(Margin, Y, line, size, color: color ?? PdfColor.Black, mono: mono);
            Y += size + 3;
        }

        Y += 3;
    }

    /// <summary>Pares etiqueta/valor en columnas.</summary>
    public void KeyValues(IReadOnlyList<(string Label, string Value)> pairs, int columns = 2)
    {
        var columnWidth = ContentWidth / columns;
        for (var index = 0; index < pairs.Count; index += columns)
        {
            EnsureSpace(26);
            for (var column = 0; column < columns && index + column < pairs.Count; column++)
            {
                var (label, value) = pairs[index + column];
                var x = Margin + column * columnWidth;
                Text(x, Y, label.ToUpperInvariant(), 6.8f, bold: true, color: PdfColor.Muted, maxWidth: columnWidth - 8);
                Text(x, Y + 9, value, 9, maxWidth: columnWidth - 8);
            }

            Y += 25;
        }
    }

    /// <summary>Tarjetas de indicador (KPI) en una fila.</summary>
    public void Metrics(IReadOnlyList<(string Label, string Value, PdfColor? Accent)> metrics)
    {
        EnsureSpace(48);
        var gap = 8f;
        var width = (ContentWidth - gap * (metrics.Count - 1)) / metrics.Count;
        for (var index = 0; index < metrics.Count; index++)
        {
            var (label, value, accent) = metrics[index];
            var x = Margin + index * (width + gap);
            Rect(x, Y, width, 40, PdfColor.BrandSoft);
            Rect(x, Y, 3, 40, accent ?? PdfColor.Brand);
            Text(x + 9, Y + 7, label.ToUpperInvariant(), 6.5f, bold: true, color: PdfColor.Muted, maxWidth: width - 14);
            Text(x + 9, Y + 19, value, 11.5f, bold: true, maxWidth: width - 14);
        }

        Y += 50;
    }

    public void Table(IReadOnlyList<PdfColumn> columns, IReadOnlyList<IReadOnlyList<string>> rows, IReadOnlyList<string>? totals = null,
        Func<int, int, PdfColor?>? cellColor = null)
    {
        var scale = ContentWidth / columns.Sum(column => column.Width);
        var widths = columns.Select(column => column.Width * scale).ToArray();
        const float rowHeight = 14f;

        void Header()
        {
            Rect(Margin, Y, ContentWidth, rowHeight + 2, PdfColor.Brand);
            var x = Margin;
            for (var index = 0; index < columns.Count; index++)
            {
                DrawCell(x, widths[index], columns[index].Header, columns[index].Align, 7.2f, bold: true, PdfColor.White);
                x += widths[index];
            }

            Y += rowHeight + 2;
        }

        void DrawCell(float x, float width, string value, PdfAlign align, float size, bool bold, PdfColor color)
        {
            var textX = align switch
            {
                PdfAlign.Right => x + width - 4,
                PdfAlign.Center => x + width / 2,
                _ => x + 4,
            };
            Text(textX, Y + 3.5f, value, size, bold, color, align, width - 8);
        }

        EnsureSpace(rowHeight * 3);
        Header();

        if (rows.Count == 0)
        {
            Text(Margin + 4, Y + 4, "Sin registros en el periodo.", 8, color: PdfColor.Muted);
            Y += rowHeight + 4;
            return;
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            if (Y + rowHeight > BottomLimit)
            {
                NewPage();
                Header();
            }

            if (rowIndex % 2 == 1) Rect(Margin, Y, ContentWidth, rowHeight, PdfColor.Zebra);
            var x = Margin;
            for (var index = 0; index < columns.Count; index++)
            {
                var value = index < rows[rowIndex].Count ? rows[rowIndex][index] : string.Empty;
                DrawCell(x, widths[index], value, columns[index].Align, 7.4f, bold: false, cellColor?.Invoke(rowIndex, index) ?? PdfColor.Black);
                x += widths[index];
            }

            Y += rowHeight;
        }

        if (totals is not null)
        {
            EnsureSpace(rowHeight + 4);
            Line(Margin, Y, PageWidth - Margin, Y, 0.8f, PdfColor.Black);
            var x = Margin;
            for (var index = 0; index < columns.Count; index++)
            {
                DrawCell(x, widths[index], index < totals.Count ? totals[index] : string.Empty, columns[index].Align, 7.6f, bold: true, PdfColor.Black);
                x += widths[index];
            }

            Y += rowHeight + 2;
        }

        Y += 6;
    }

    public byte[] Save()
    {
        for (var index = 0; index < _pages.Count; index++)
        {
            var page = _pages[index];
            var footerY = PageHeight - Margin + 8;
            page.Append(CultureInfo.InvariantCulture,
                $"0.6 w {N(PdfColor.Rule.R)} {N(PdfColor.Rule.G)} {N(PdfColor.Rule.B)} RG {N(Margin)} {N(PageHeight - footerY + 4)} m {N(PageWidth - Margin)} {N(PageHeight - footerY + 4)} l S\n");
            _page = page;
            Text(Margin, footerY, _footer, 7, color: PdfColor.Muted, maxWidth: ContentWidth - 90);
            Text(PageWidth - Margin, footerY, $"Página {index + 1} de {_pages.Count}", 7, color: PdfColor.Muted, align: PdfAlign.Right);
        }

        using var output = new MemoryStream();
        var offsets = new List<long>();
        var latin1 = Encoding.Latin1;

        void Write(string value) => output.Write(latin1.GetBytes(value));

        void Object(string body)
        {
            offsets.Add(output.Position);
            Write($"{offsets.Count} 0 obj\n{body}\nendobj\n");
        }

        Write("%PDF-1.4\n");
        output.Write([0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A]);

        const int fixedObjects = 6;
        var kids = string.Join(" ", Enumerable.Range(0, _pages.Count).Select(index => $"{fixedObjects + 1 + index * 2} 0 R"));

        Object("<< /Type /Catalog /Pages 2 0 R >>");
        Object($"<< /Type /Pages /Kids [{kids}] /Count {_pages.Count} >>");
        Object("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Object("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
        Object("<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>");
        Object($"<< /Title ({Escape(_title)}) /Producer (Digipac) /CreationDate (D:{DateTime.UtcNow:yyyyMMddHHmmss}Z) >>");

        foreach (var page in _pages)
        {
            var content = latin1.GetBytes(page.ToString());
            var contentId = offsets.Count + 2;
            Object($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(PageWidth)} {N(PageHeight)}] " +
                   $"/Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> /Contents {contentId} 0 R >>");

            offsets.Add(output.Position);
            Write($"{offsets.Count} 0 obj\n<< /Length {content.Length} >>\nstream\n");
            output.Write(content);
            Write("\nendstream\nendobj\n");
        }

        var xref = output.Position;
        var table = new StringBuilder();
        table.Append(CultureInfo.InvariantCulture, $"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) table.Append(CultureInfo.InvariantCulture, $"{offset:0000000000} 00000 n \n");
        table.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R /Info 6 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        Write(table.ToString());

        return output.ToArray();
    }

    // ---- Medición y codificación

    /// <summary>Anchos AFM de Helvetica (1/1000 em) para ASCII 32–126.</summary>
    private static readonly short[] HelveticaWidths =
    [
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
        1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778,
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
        333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
        556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584,
    ];

    public static float Measure(string text, float size, bool bold = false, bool mono = false)
    {
        if (mono) return text.Length * 600 * size / 1000f;
        var total = 0f;
        foreach (var raw in text)
        {
            var character = Fold(raw);
            total += character is >= ' ' and <= '~' ? HelveticaWidths[character - ' '] : 556;
        }

        return total * size / 1000f * (bold ? 1.06f : 1f);
    }

    public static IEnumerable<string> Wrap(string text, float size, float width, bool mono = false)
    {
        foreach (var paragraph in text.Replace("\r", string.Empty).Split('\n'))
        {
            var line = new StringBuilder();
            foreach (var word in paragraph.Split(' '))
            {
                var candidate = line.Length == 0 ? word : $"{line} {word}";
                if (Measure(candidate, size, mono: mono) <= width)
                {
                    line.Clear().Append(candidate);
                    continue;
                }

                if (line.Length > 0)
                {
                    yield return line.ToString();
                    line.Clear();
                }

                var rest = word;
                while (Measure(rest, size, mono: mono) > width && rest.Length > 1)
                {
                    var cut = rest.Length - 1;
                    while (cut > 1 && Measure(rest[..cut], size, mono: mono) > width) cut--;
                    yield return rest[..cut];
                    rest = rest[cut..];
                }

                line.Append(rest);
            }

            yield return line.ToString();
        }
    }

    private static string Fit(string text, float size, bool bold, float width, bool mono)
    {
        if (Measure(text, size, bold, mono) <= width) return text;
        var cut = text.Length;
        while (cut > 1 && Measure(text[..cut] + "...", size, bold, mono) > width) cut--;
        return text[..cut] + "...";
    }

    /// <summary>Base latina de un carácter acentuado para medir (á → a).</summary>
    private static char Fold(char character) => character switch
    {
        'á' or 'à' or 'ä' or 'â' => 'a', 'é' or 'è' or 'ë' or 'ê' => 'e', 'í' or 'ì' or 'ï' or 'î' => 'i',
        'ó' or 'ò' or 'ö' or 'ô' => 'o', 'ú' or 'ù' or 'ü' or 'û' => 'u', 'ñ' => 'n',
        'Á' => 'A', 'É' => 'E', 'Í' => 'I', 'Ó' => 'O', 'Ú' or 'Ü' => 'U', 'Ñ' => 'N',
        _ => character,
    };

    private static string Escape(string text)
    {
        var builder = new StringBuilder(text.Length + 8);
        foreach (var character in text)
        {
            var mapped = character switch
            {
                '—' => '\u0097', '–' => '\u0096', '•' => '\u0095', '“' => '\u0093', '”' => '\u0094',
                '‘' => '\u0091', '’' => '\u0092', '…' => '\u0085', '€' => '\u0080',
                '\n' or '\r' or '\t' => ' ',
                _ when character <= 'ÿ' => character,
                _ => '?',
            };

            if (mapped is '(' or ')' or '\\') builder.Append('\\');
            builder.Append(mapped);
        }

        return builder.ToString();
    }

    private static string N(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
