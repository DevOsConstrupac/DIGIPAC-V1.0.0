using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Digipac.Errors;

namespace Digipac.Services.Imports;

public sealed record SpreadsheetRow(int RowNumber, IReadOnlyList<string> Cells);

public sealed class SpreadsheetTable(IReadOnlyList<string> headers, IReadOnlyList<SpreadsheetRow> rows)
{
    public IReadOnlyList<string> Headers { get; } = headers;
    public IReadOnlyList<SpreadsheetRow> Rows { get; } = rows;

    public int Column(params string[] aliases)
    {
        var normalized = aliases.Select(SpreadsheetReader.NormalizeHeader).ToHashSet(StringComparer.Ordinal);
        for (var index = 0; index < Headers.Count; index++)
        {
            if (normalized.Contains(Headers[index])) return index;
        }
        return -1;
    }
}

public static class SpreadsheetReader
{
    public const long MaxFileBytes = 10_000_000;
    public const int MaxDataRows = 5_000;
    private const long MaxUncompressedEntryBytes = 50L * 1024 * 1024;

    public static readonly IReadOnlyList<string> SupportedExtensions = [".xlsx", ".csv"];

    public static SpreadsheetTable Read(Stream content, string fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!SupportedExtensions.Contains(extension))
        {
            throw new BadRequestException("El archivo debe ser .xlsx o .csv.", "import.invalid_extension");
        }

        List<List<string>> raw;
        try
        {
            raw = extension == ".csv" ? ReadCsv(content) : ReadXlsx(content);
        }
        catch (Exception exception) when (exception is InvalidDataException or System.Xml.XmlException or DecoderFallbackException)
        {
            throw new BadRequestException(
                extension == ".csv" ? "El CSV no es válido o no está en UTF-8." : "El archivo no es un Excel válido o está dañado.",
                "import.invalid_file");
        }

        var headerIndex = raw.FindIndex(row => row.Any(cell => !string.IsNullOrWhiteSpace(cell)));
        if (headerIndex < 0)
        {
            throw new BadRequestException("El archivo está vacío.", "import.empty");
        }

        var headers = raw[headerIndex].Select(NormalizeHeader).ToList();
        var rows = new List<SpreadsheetRow>();
        for (var index = headerIndex + 1; index < raw.Count; index++)
        {
            if (raw[index].All(string.IsNullOrWhiteSpace)) continue;
            rows.Add(new SpreadsheetRow(index + 1, raw[index].Select(cell => cell.Trim()).ToList()));
        }

        if (rows.Count == 0)
        {
            throw new BadRequestException("El archivo solo tiene encabezados; no hay registros que importar.", "import.empty");
        }

        if (rows.Count > MaxDataRows)
        {
            throw new BadRequestException($"El archivo tiene {rows.Count} registros; el máximo por carga es {MaxDataRows}.", "import.too_many_rows");
        }

        return new SpreadsheetTable(headers, rows);
    }

    /// <summary>"Número de parte" → "numerodeparte".</summary>
    public static string NormalizeHeader(string value) =>
        new((value ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
            .ToArray());

    /// <summary>Acepta 1234.5, 1,234.5, 1.234,5 y 1234,5. Con ambos separadores, el último es el decimal.</summary>
    public static bool TryParseDecimal(string? value, out decimal result)
    {
        result = 0m;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var text = value.Trim().Replace("$", string.Empty).Replace(" ", string.Empty);

        var lastComma = text.LastIndexOf(',');
        var lastDot = text.LastIndexOf('.');
        var commaIsDecimal = lastComma >= 0 && (lastDot >= 0
            ? lastComma > lastDot
            : text.Count(c => c == ',') == 1 && text.Length - lastComma - 1 != 3);

        var culture = commaIsDecimal ? CultureInfo.GetCultureInfo("es-ES") : CultureInfo.InvariantCulture;
        return decimal.TryParse(text, NumberStyles.Number, culture, out result);
    }

    /// <summary>Sí/No, 1/0, true/false, x. Vacío = null; otro valor = FormatException.</summary>
    public static bool? ParseBoolean(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "" => null,
        "1" or "si" or "sí" or "s" or "true" or "verdadero" or "x" or "yes" or "y" => true,
        "0" or "no" or "n" or "false" or "falso" => false,
        _ => throw new FormatException(),
    };

    private static List<List<string>> ReadCsv(Stream stream)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        var firstLine = text.Split('\n', 2)[0];
        var delimiter = new[] { ';', '\t', ',' }.OrderByDescending(candidate => firstLine.Count(c => c == candidate)).First();

        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;

        for (var index = 0; index < text.Length; index++)
        {
            var c = text[index];
            if (quoted)
            {
                if (c == '"' && index + 1 < text.Length && text[index + 1] == '"') { cell.Append('"'); index++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
                continue;
            }

            if (c == '"') quoted = true;
            else if (c == delimiter) { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n')
            {
                row.Add(cell.ToString()); cell.Clear();
                rows.Add(row); row = [];
            }
            else if (c != '\r') cell.Append(c);
        }

        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            rows.Add(row);
        }

        return rows;
    }

    private static List<List<string>> ReadXlsx(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

        var shared = new List<string>();
        var sharedEntry = archive.GetEntry("xl/sharedStrings.xml");
        if (sharedEntry is not null)
        {
            var xml = LoadXml(sharedEntry);
            shared.AddRange(xml.Descendants().Where(x => x.Name.LocalName == "si")
                .Select(x => string.Concat(x.Descendants().Where(t => t.Name.LocalName == "t").Select(t => t.Value))));
        }

        var sheet = archive.GetEntry("xl/worksheets/sheet1.xml")
                    ?? archive.Entries.Where(entry => entry.FullName.StartsWith("xl/worksheets/", StringComparison.OrdinalIgnoreCase) && entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(entry => entry.FullName, StringComparer.OrdinalIgnoreCase).FirstOrDefault()
                    ?? throw new InvalidDataException("No se encontró ninguna hoja.");

        var document = LoadXml(sheet);
        var result = new List<List<string>>();
        var expectedRow = 1;

        foreach (var row in document.Descendants().Where(x => x.Name.LocalName == "row"))
        {
            // Excel omite filas vacías: se rellenan para conservar la numeración real.
            if (int.TryParse(row.Attribute("r")?.Value, out var rowNumber))
            {
                while (expectedRow < rowNumber) { result.Add([]); expectedRow++; }
            }

            var cells = new Dictionary<int, string>();
            var nextColumn = 0;
            foreach (var cell in row.Elements().Where(x => x.Name.LocalName == "c"))
            {
                var column = ColumnIndex(cell.Attribute("r")?.Value) ?? nextColumn;
                nextColumn = column + 1;

                var type = cell.Attribute("t")?.Value;
                var value = cell.Elements().FirstOrDefault(x => x.Name.LocalName == "v")?.Value
                            ?? string.Concat(cell.Elements().Where(x => x.Name.LocalName == "is").Descendants().Where(x => x.Name.LocalName == "t").Select(x => x.Value));

                if (type == "s" && int.TryParse(value, out var sharedIndex) && sharedIndex >= 0 && sharedIndex < shared.Count) value = shared[sharedIndex];
                else if (type == "b") value = value == "1" ? "true" : "false";

                cells[column] = value;
            }

            var width = cells.Count == 0 ? 0 : cells.Keys.Max() + 1;
            result.Add(Enumerable.Range(0, width).Select(index => cells.GetValueOrDefault(index, string.Empty)).ToList());
            expectedRow++;
        }

        return result;
    }

    private static XDocument LoadXml(ZipArchiveEntry entry)
    {
        if (entry.Length > MaxUncompressedEntryBytes) throw new InvalidDataException("Contenido del Excel demasiado grande.");
        using var reader = new StreamReader(entry.Open());
        return XDocument.Parse(reader.ReadToEnd());
    }

    /// <summary>"C12" → 2 (base 0).</summary>
    private static int? ColumnIndex(string? reference)
    {
        if (string.IsNullOrEmpty(reference) || !char.IsLetter(reference[0])) return null;
        var column = 0;
        foreach (var ch in reference.TakeWhile(char.IsLetter)) column = column * 26 + char.ToUpperInvariant(ch) - 'A' + 1;
        return column - 1;
    }
}
