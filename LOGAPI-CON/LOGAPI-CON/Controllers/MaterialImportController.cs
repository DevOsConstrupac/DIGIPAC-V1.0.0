using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

[ApiController]
[Route("api/materials/import")]
[Authorize(Policy = AppPolicies.InventoryWrite)]
public sealed class MaterialImportController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public MaterialImportController(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    /// <summary>Tamaño máximo descomprimido por parte del .xlsx (protección contra zip bombs).</summary>
    private const long MaxUncompressedEntryBytes = 50L * 1024 * 1024;

    [HttpPost]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Import(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) throw new BadRequestException("Selecciona un archivo Excel válido.", "import.file_required");
        if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException("El archivo debe estar en formato .xlsx.", "import.invalid_extension");

        var userId = _currentUser.RequireId();

        await using var input = file.OpenReadStream();
        using var memory = new MemoryStream();
        await input.CopyToAsync(memory, cancellationToken);
        memory.Position = 0;

        List<List<string>> rows;
        try
        {
            rows = ReadXlsx(memory);
        }
        catch (Exception exception) when (exception is InvalidDataException or System.Xml.XmlException)
        {
            throw new BadRequestException("El archivo no es un Excel válido o está dañado.", "import.invalid_file");
        }

        if (rows.Count < 2) throw new BadRequestException("El Excel no contiene encabezados y registros suficientes.", "import.empty");

        var headers = rows[0].Select(Normalize).ToList();
        var keyIndex = Find(headers, "clave", "sourcekey", "codigo");
        if (keyIndex < 0) throw new BadRequestException("El Excel debe contener una columna Clave.", "import.missing_key_column");

        var dataRows = rows.Skip(1).ToList();
        var keys = dataRows.Select(row => Value(row, keyIndex)).Where(key => !string.IsNullOrWhiteSpace(key)).Distinct().ToList();

        // Carga en bloque (evita 2 consultas por fila).
        var materials = await _db.Materials.Where(x => keys.Contains(x.SourceKey)).ToDictionaryAsync(x => x.SourceKey, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var materialIds = materials.Values.Select(x => x.Id).ToList();
        var stocks = await _db.WarehouseStocks.Where(x => materialIds.Contains(x.MaterialId))
            .ToDictionaryAsync(x => (x.MaterialId, x.WarehouseId), cancellationToken);
        var warehouses = (await _db.Warehouses.Where(x => x.IsActive).Select(x => x.Id).ToListAsync(cancellationToken)).ToHashSet();

        var updated = 0; var stockRows = 0; var ignored = 0;
        var warnings = new List<string>();
        var now = DateTime.UtcNow;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        for (var index = 0; index < dataRows.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = dataRows[index];
            var excelRow = index + 2;
            var key = Value(row, keyIndex);
            if (string.IsNullOrWhiteSpace(key)) { ignored++; continue; }
            if (!materials.TryGetValue(key, out var material)) { ignored++; AddWarning(warnings, $"Fila {excelRow}: la clave '{key}' no existe en el catálogo."); continue; }

            material.PartNumber = Text(row, headers, "númerodeparte", "partnumber") ?? material.PartNumber;
            material.Description = Text(row, headers, "descripción", "descripcion", "description") ?? material.Description;
            material.Brand = Text(row, headers, "marca", "brand") ?? material.Brand;
            material.Group = Text(row, headers, "grupo", "group") ?? material.Group;
            material.UnitOfMeasure = Text(row, headers, "unidad", "unitofmeasure") ?? material.UnitOfMeasure;
            material.WeightKg = NonNegative(Decimal(row, headers, "peso", "pesokg", "weightkg")) ?? material.WeightKg;
            material.UnitCost = NonNegative(Decimal(row, headers, "costounitario", "unitcost")) ?? material.UnitCost;
            material.MinimumStock = NonNegative(Decimal(row, headers, "mínimo", "minimo", "minimumstock")) ?? material.MinimumStock;
            material.ReorderPoint = NonNegative(Decimal(row, headers, "puntodereposición", "puntodereposicion", "reorderpoint")) ?? material.ReorderPoint;
            material.MaximumStock = NonNegative(Decimal(row, headers, "máximo", "maximo", "maximumstock")) ?? material.MaximumStock;
            material.UpdatedAtUtc = now; updated++;

            var quantity = Decimal(row, headers, "existencia", "cantidad", "quantityonhand");
            var warehouse = Integer(row, headers, "almacén", "almacen", "warehouseid");
            if (!quantity.HasValue || !warehouse.HasValue) continue;

            if (quantity.Value < 0) { AddWarning(warnings, $"Fila {excelRow}: la existencia no puede ser negativa; no se modificó."); continue; }
            if (!warehouses.Contains(warehouse.Value)) { AddWarning(warnings, $"Fila {excelRow}: el almacén {warehouse.Value} no existe o está inactivo; no se modificó la existencia."); continue; }

            if (!stocks.TryGetValue((material.Id, warehouse.Value), out var stock))
            {
                stock = new WarehouseStock { MaterialId = material.Id, WarehouseId = warehouse.Value, AverageUnitCost = material.UnitCost };
                _db.WarehouseStocks.Add(stock);
                stocks[(material.Id, warehouse.Value)] = stock;
            }

            if (quantity.Value < stock.QuantityReserved)
            {
                AddWarning(warnings, $"Fila {excelRow}: la existencia ({quantity.Value:0.###}) es menor a lo reservado ({stock.QuantityReserved:0.###}); no se modificó.");
                continue;
            }

            var delta = quantity.Value - stock.QuantityOnHand;
            var previous = stock.QuantityOnHand;
            stock.QuantityOnHand = quantity.Value;
            stock.AverageUnitCost = material.UnitCost;
            stock.UpdatedAtUtc = now;
            stockRows++;

            if (delta != 0)
            {
                // Toda variación de existencia deja rastro en el kardex.
                _db.InventoryMovements.Add(new InventoryMovement
                {
                    WarehouseId = warehouse.Value,
                    MaterialId = material.Id,
                    MovementType = delta > 0 ? InventoryMovementType.AdjustmentIncrease : InventoryMovementType.AdjustmentDecrease,
                    Quantity = delta,
                    UnitCost = material.UnitCost,
                    PreviousBalance = previous,
                    NewBalance = quantity.Value,
                    ReferenceType = "ExcelImport",
                    ReferenceId = Path.GetFileName(file.FileName) is { Length: > 0 } name ? name[..Math.Min(name.Length, 100)] : null,
                    UserId = userId,
                    Notes = $"Importación de Excel, fila {excelRow}"
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { message = "Importación completada.", updated, stocks = stockRows, ignored, warnings });
    }

    private static void AddWarning(List<string> warnings, string warning)
    {
        if (warnings.Count < 100) warnings.Add(warning);
    }

    private static decimal? NonNegative(decimal? value) => value is < 0 ? null : value;

    private static string? Text(IReadOnlyList<string> row, IReadOnlyList<string> headers, params string[] names) { var i = Find(headers, names); return i >= 0 && i < row.Count && !string.IsNullOrWhiteSpace(row[i]) ? row[i].Trim() : null; }
    private static decimal? Decimal(IReadOnlyList<string> row, IReadOnlyList<string> headers, params string[] names) { var value = Text(row, headers, names); return System.Decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result) || System.Decimal.TryParse(value, NumberStyles.Any, CultureInfo.GetCultureInfo("es-MX"), out result) ? result : null; }
    private static int? Integer(IReadOnlyList<string> row, IReadOnlyList<string> headers, params string[] names) { var value = Text(row, headers, names); return int.TryParse(value, out var result) ? result : null; }
    private static int Find(IReadOnlyList<string> headers, params string[] names) => Array.FindIndex(headers.ToArray(), h => names.Any(name => h == Normalize(name)));
    private static string Value(IReadOnlyList<string> row, int index) => index >= 0 && index < row.Count ? row[index].Trim() : string.Empty;
    private static string Normalize(string value) => new string(value.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD).Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)).ToArray());

    private static List<List<string>> ReadXlsx(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
        var shared = new List<string>();
        var sharedEntry = archive.GetEntry("xl/sharedStrings.xml");
        if (sharedEntry is { Length: > MaxUncompressedEntryBytes }) throw new InvalidDataException("sharedStrings demasiado grande.");
        if (sharedEntry is not null) using (var reader = new StreamReader(sharedEntry.Open())) { var xml = XDocument.Parse(reader.ReadToEnd()); shared.AddRange(xml.Descendants().Where(x => x.Name.LocalName == "si").Select(x => string.Concat(x.Descendants().Where(t => t.Name.LocalName == "t").Select(t => t.Value)))); }
        var sheet = archive.GetEntry("xl/worksheets/sheet1.xml") ?? throw new InvalidDataException("No se encontró la primera hoja del Excel.");
        if (sheet.Length > MaxUncompressedEntryBytes) throw new InvalidDataException("La hoja es demasiado grande.");
        using var sheetReader = new StreamReader(sheet.Open()); var document = XDocument.Parse(sheetReader.ReadToEnd()); var result = new List<List<string>>();
        foreach (var row in document.Descendants().Where(x => x.Name.LocalName == "row"))
        {
            var cells = new Dictionary<int, string>();
            foreach (var cell in row.Elements().Where(x => x.Name.LocalName == "c"))
            {
                var reference = cell.Attribute("r")?.Value ?? "A1"; var column = 0;
                foreach (var ch in reference.TakeWhile(char.IsLetter)) column = column * 26 + char.ToUpperInvariant(ch) - 'A' + 1;
                var value = cell.Elements().FirstOrDefault(x => x.Name.LocalName == "v")?.Value ?? cell.Elements().FirstOrDefault(x => x.Name.LocalName == "is")?.Descendants().FirstOrDefault(x => x.Name.LocalName == "t")?.Value ?? string.Empty;
                if (cell.Attribute("t")?.Value == "s" && int.TryParse(value, out var sharedIndex) && sharedIndex < shared.Count) value = shared[sharedIndex];
                cells[column - 1] = value;
            }
            var width = cells.Keys.DefaultIfEmpty(-1).Max() + 1; var values = Enumerable.Range(0, width).Select(i => cells.GetValueOrDefault(i, string.Empty)).ToList(); result.Add(values);
        }
        return result;
    }
}
