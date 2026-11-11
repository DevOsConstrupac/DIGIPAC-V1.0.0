using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services.Imports;

/// <summary>
/// Carga masiva de precios y escalas por volumen: una fila = (lista, material, cantidad mínima, precio).
/// Si la lista no existe se crea como lista general (requiere <c>ListaNombre</c>). Las partidas existentes con
/// el mismo material y cantidad mínima se actualizan; las demás partidas de la lista no se tocan.
/// Todo o nada: con un solo error no se guarda ninguna fila.
/// </summary>
public sealed class PriceListImportService(AppDbContext db, ICurrentUser currentUser, IBusinessClock clock, ILogger<PriceListImportService> logger)
{
    public const string Kind = "price-lists";

    /// <summary>Mismo tope que la edición manual de una lista.</summary>
    public const int MaxItemsPerList = 2000;

    public static readonly IReadOnlyList<(string Header, string[] Aliases)> Columns =
    [
        ("ListaClave", ["listaclave", "clavelista", "lista", "codigolista", "pricelist"]),
        ("ListaNombre", ["listanombre", "nombrelista", "nombredelalista"]),
        ("Moneda", ["moneda", "currency"]),
        ("ClaveMaterial", ["clavematerial", "material", "clave", "sourcekey"]),
        ("Precio", ["precio", "preciounitario", "unitprice"]),
        ("CantidadMinima", ["cantidadminima", "minimo", "desde", "apartirde", "minquantity", "escala"]),
    ];

    public async Task<ImportReport> ImportAsync(Stream content, string fileName, bool dryRun, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var table = SpreadsheetReader.Read(content, fileName);
        var map = Columns.ToDictionary(column => column.Header, column => table.Column(column.Aliases));

        var missing = new[] { "ListaClave", "ClaveMaterial", "Precio" }.Where(column => map[column] < 0).ToList();
        if (missing.Count > 0)
        {
            throw new BadRequestException(
                $"Faltan columnas obligatorias: {string.Join(", ", missing)}. Descarga la plantilla para ver el formato esperado.",
                "import.missing_columns");
        }

        string Cell(SpreadsheetRow row, string column) =>
            map[column] is var index and >= 0 && index < row.Cells.Count ? row.Cells[index].Trim() : string.Empty;

        var codes = table.Rows.Select(row => Cell(row, "ListaClave").ToUpperInvariant()).Where(code => code.Length > 0).Distinct().ToList();
        var materialKeys = table.Rows.Select(row => Cell(row, "ClaveMaterial")).Where(key => key.Length > 0).Distinct().ToList();

        var lists = await db.PriceLists.Include(list => list.Items)
            .Where(list => codes.Contains(list.Code))
            .ToDictionaryAsync(list => list.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var materials = await db.Materials.AsNoTracking()
            .Where(material => materialKeys.Contains(material.SourceKey))
            .Select(material => new { material.Id, material.SourceKey, material.IsObsolete, material.IsActive })
            .ToDictionaryAsync(material => material.SourceKey, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var errors = new ImportErrorList();
        var seen = new Dictionary<(string Code, int MaterialId, decimal MinQuantity), int>();
        int created = 0, updated = 0, unchanged = 0;
        var now = clock.UtcNow;

        foreach (var row in table.Rows)
        {
            var errorsBefore = errors.Count;
            var code = Cell(row, "ListaClave").ToUpperInvariant();
            var materialKey = Cell(row, "ClaveMaterial");
            var priceText = Cell(row, "Precio");
            var minText = Cell(row, "CantidadMinima");

            if (code.Length is < 2 or > 50) errors.Add(row.RowNumber, "ListaClave", "La clave de la lista debe tener entre 2 y 50 caracteres.");

            var material = materialKey.Length == 0 ? null : materials.GetValueOrDefault(materialKey);
            if (materialKey.Length == 0) errors.Add(row.RowNumber, "ClaveMaterial", "La clave del material es obligatoria.");
            else if (material is null) errors.Add(row.RowNumber, "ClaveMaterial", $"El material '{materialKey}' no existe en el catálogo.");
            else if (material.IsObsolete) errors.Add(row.RowNumber, "ClaveMaterial", $"El material '{materialKey}' está obsoleto; reincorpóralo antes de asignarle precio.");

            if (!SpreadsheetReader.TryParseDecimal(priceText, out var price)) errors.Add(row.RowNumber, "Precio", priceText.Length == 0 ? "El precio es obligatorio." : $"'{priceText}' no es un precio válido.");
            else if (price < 0) errors.Add(row.RowNumber, "Precio", "El precio no puede ser negativo.");

            var minQuantity = 1m;
            if (minText.Length > 0 && (!SpreadsheetReader.TryParseDecimal(minText, out minQuantity) || minQuantity <= 0))
            {
                errors.Add(row.RowNumber, "CantidadMinima", "La cantidad mínima debe ser un número mayor que cero.");
            }

            if (errors.Count > errorsBefore) continue;

            var key = (code, material!.Id, minQuantity);
            if (seen.TryGetValue(key, out var firstRow))
            {
                errors.Add(row.RowNumber, "CantidadMinima", $"Escala repetida: mismo material y cantidad mínima que la fila {firstRow}.");
                continue;
            }
            seen[key] = row.RowNumber;

            if (!lists.TryGetValue(code, out var list))
            {
                var name = Cell(row, "ListaNombre");
                if (name.Length is < 3 or > 150)
                {
                    errors.Add(row.RowNumber, "ListaNombre", $"La lista '{code}' no existe: indica su nombre (3 a 150 caracteres) para crearla.");
                    continue;
                }

                var currency = Cell(row, "Moneda").ToUpperInvariant();
                list = new PriceList
                {
                    Code = code,
                    Name = name,
                    Currency = currency.Length is > 0 and <= 10 ? currency : "MXN",
                    IsActive = true,
                    CreatedByUserId = userId,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now,
                };
                db.PriceLists.Add(list);
                lists[code] = list;
            }

            var rounded = Math.Round(price, 4);
            var item = list.Items.FirstOrDefault(candidate => candidate.MaterialId == material.Id && candidate.MinQuantity == minQuantity);
            if (item is null)
            {
                if (list.Items.Count >= MaxItemsPerList)
                {
                    errors.Add(row.RowNumber, "ListaClave", $"La lista '{code}' alcanzaría más de {MaxItemsPerList} partidas.");
                    continue;
                }

                list.Items.Add(new PriceListItem { MaterialId = material.Id, UnitPrice = rounded, MinQuantity = minQuantity });
                list.UpdatedAtUtc = now;
                created++;
            }
            else if (item.UnitPrice != rounded)
            {
                item.UnitPrice = rounded;
                list.UpdatedAtUtc = now;
                updated++;
            }
            else
            {
                unchanged++;
            }
        }

        var applied = !dryRun && errors.Count == 0;
        if (applied)
        {
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Importación de precios {File} por {UserId}: {Created} partidas nuevas, {Updated} actualizadas, {Unchanged} sin cambios",
                fileName, userId, created, updated, unchanged);
        }
        else
        {
            db.ChangeTracker.Clear();
        }

        return new ImportReport(Kind, Path.GetFileName(fileName), dryRun, applied, table.Rows.Count, created, updated, unchanged,
            errors.Count, errors.Items, map.Where(pair => pair.Value >= 0).Select(pair => pair.Key).ToList());
    }

    /// <summary>Ejemplo de escala por volumen (1+ y 100+ piezas), en el orden de <see cref="Columns"/>.</summary>
    private static readonly string[][] SampleRows =
    [
        ["MAYOREO", "Lista de mayoreo", "MXN", "CEM-50", "219.00", "1"],
        ["MAYOREO", "Lista de mayoreo", "MXN", "CEM-50", "205.50", "100"],
    ];

    /// <summary>Plantilla CSV con un ejemplo de escala por volumen (1+ y 100+ piezas).</summary>
    public static string TemplateCsv() =>
        "﻿" + string.Join(',', Columns.Select(column => column.Header)) + "\r\n" +
        string.Concat(SampleRows.Select(row => string.Join(',', row) + "\r\n"));

    /// <summary>Plantilla Excel con formato corporativo; encabezados idénticos a <see cref="Columns"/>.</summary>
    public static byte[] TemplateXlsx()
    {
        var guide = new Dictionary<string, TemplateColumn>
        {
            ["ListaClave"] = new("ListaClave", "Clave de la lista (2 a 50 caracteres). Si no existe, se crea como lista general.", true, Width: 14),
            ["ListaNombre"] = new("ListaNombre", "Nombre de la lista. Obligatorio solo cuando la lista es nueva (3 a 150 caracteres).", Width: 26),
            ["Moneda"] = new("Moneda", "Moneda de la lista nueva (MXN, USD). Vacío = MXN.", Width: 10),
            ["ClaveMaterial"] = new("ClaveMaterial", "Clave del material tal como está en el catálogo (no obsoleto).", true, Width: 16),
            ["Precio"] = new("Precio", "Precio unitario sin IVA. Solo números, sin signo $.", true, TemplateColumnKind.Number, 12),
            ["CantidadMinima"] = new("CantidadMinima", "Desde cuántas unidades aplica el precio (escala). Vacío = 1.", Kind: TemplateColumnKind.Number, Width: 16),
        };

        return XlsxTemplateWriter.Build(new XlsxTemplate(
            "Plantilla de listas de precios",
            "Construpac · LOGAPI-CON — Una fila por material y escala. Captura en la hoja «Datos».",
            Columns.Select(column => guide[column.Header]).ToList(),
            SampleRows,
            [
                "No cambies ni reordenes los encabezados de la hoja «Datos»: la importación los usa para reconocer cada columna.",
                "Encabezado azul = obligatoria; marino = opcional.",
                "Para escalas por volumen repite el material con otra CantidadMinima (ej. 1 y 100). No repitas la misma escala.",
                "Las filas sombreadas son ejemplos: reemplázalas o bórralas antes de importar.",
                "Las partidas existentes con el mismo material y cantidad mínima se actualizan; las demás de la lista no se tocan.",
                "Usa primero «Validar» en el sistema. Con un solo error no se guarda ninguna fila.",
            ]));
    }
}
