using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services.Imports;

/// <summary>
/// Alta y actualización masiva del catálogo de materiales desde .xlsx/.csv (clave = <c>Clave</c>).
/// Solo se modifican las columnas presentes con valor; las celdas vacías conservan el dato actual.
/// Todo o nada: con un solo error no se guarda ninguna fila.
/// </summary>
public sealed class MaterialCatalogImportService(AppDbContext db, IBusinessClock clock, ILogger<MaterialCatalogImportService> logger)
{
    public const string Kind = "materials";

    /// <summary>Encabezados de la plantilla (en este orden) y sus alias aceptados.</summary>
    public static readonly IReadOnlyList<(string Header, string[] Aliases)> Columns =
    [
        ("Clave", ["clave", "sourcekey", "codigo", "clavematerial"]),
        ("Descripcion", ["descripcion", "description", "nombre"]),
        ("Grupo", ["grupo", "group", "familia", "linea"]),
        ("Unidad", ["unidad", "unidaddemedida", "unitofmeasure", "um"]),
        ("NumeroParte", ["numeroparte", "numerodeparte", "partnumber", "noparte"]),
        ("Marca", ["marca", "brand"]),
        ("CodigoBarras", ["codigobarras", "codigodebarras", "barcode", "ean"]),
        ("Moneda", ["moneda", "currency"]),
        ("Costo", ["costo", "costounitario", "unitcost"]),
        ("PrecioSugerido", ["preciosugerido", "precio", "suggestedprice", "precioventa"]),
        ("IVA", ["iva", "impuesto", "taxrate", "tasaiva"]),
        ("ClaveSAT", ["clavesat", "satcode", "claveprodserv"]),
        ("PesoKg", ["pesokg", "peso", "weightkg"]),
        ("Minimo", ["minimo", "stockminimo", "minimumstock"]),
        ("PuntoReposicion", ["puntoreposicion", "puntodereposicion", "reorderpoint"]),
        ("Maximo", ["maximo", "stockmaximo", "maximumstock"]),
        ("Comprable", ["comprable", "ispurchasable"]),
        ("Vendible", ["vendible", "issellable"]),
        ("Servicio", ["servicio", "isservice"]),
    ];

    public async Task<ImportReport> ImportAsync(Stream content, string fileName, bool dryRun, CancellationToken cancellationToken)
    {
        var table = SpreadsheetReader.Read(content, fileName);
        var map = Columns.ToDictionary(column => column.Header, column => table.Column(column.Aliases));

        if (map["Clave"] < 0)
        {
            throw new BadRequestException(
                "Falta la columna obligatoria 'Clave'. Descarga la plantilla para ver el formato esperado.", "import.missing_key_column");
        }

        var errors = new ImportErrorList();
        var keys = table.Rows.Select(row => Cell(row, map["Clave"])).Where(key => key.Length > 0).ToList();

        var existing = await db.Materials
            .Where(material => keys.Contains(material.SourceKey))
            .ToDictionaryAsync(material => material.SourceKey, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int created = 0, updated = 0, unchanged = 0;
        var now = clock.UtcNow;

        foreach (var row in table.Rows)
        {
            var key = Cell(row, map["Clave"]);
            if (key.Length == 0) { errors.Add(row.RowNumber, "Clave", "La clave es obligatoria."); continue; }
            if (key.Length > 100) { errors.Add(row.RowNumber, "Clave", "La clave admite hasta 100 caracteres."); continue; }
            if (seen.TryGetValue(key, out var firstRow)) { errors.Add(row.RowNumber, "Clave", $"La clave '{key}' se repite (ya aparece en la fila {firstRow})."); continue; }
            seen[key] = row.RowNumber;

            var errorsBefore = errors.Count;
            var values = new RowValues(row, map, errors);

            var isNew = !existing.TryGetValue(key, out var material);

            // Se leen todas las columnas para reportar todos los errores de la fila de una sola vez.
            var description = values.Text("Descripcion", 500);
            var group = values.Text("Grupo", 150);
            var unit = values.Text("Unidad", 50);
            var partNumber = values.Text("NumeroParte", 100);
            var brand = values.Text("Marca", 150);
            var barcode = values.Text("CodigoBarras", 100);
            var currency = values.Text("Moneda", 10)?.ToUpperInvariant();
            var cost = values.Decimal("Costo");
            var price = values.Decimal("PrecioSugerido");
            var tax = values.Decimal("IVA", max: 100m);
            var satCode = values.Text("ClaveSAT", 50);
            var weight = values.Decimal("PesoKg");
            var minimum = values.Decimal("Minimo");
            var reorder = values.Decimal("PuntoReposicion");
            var maximum = values.Decimal("Maximo");
            var purchasable = values.Boolean("Comprable");
            var sellable = values.Boolean("Vendible");
            var service = values.Boolean("Servicio");

            if (isNew && errors.Count == errorsBefore)
            {
                if (description is null) errors.Add(row.RowNumber, "Descripcion", "Obligatoria para dar de alta un material nuevo.");
                if (group is null) errors.Add(row.RowNumber, "Grupo", "Obligatorio para dar de alta un material nuevo.");
                if (unit is null) errors.Add(row.RowNumber, "Unidad", "Obligatoria para dar de alta un material nuevo.");
            }

            if (errors.Count > errorsBefore) continue;

            material ??= new Material
            {
                SourceKey = key,
                Currency = "MXN",
                TaxRate = 16m,
                IsActive = true,
                IsPurchasable = true,
                IsSellable = true,
                IsInventoryTracked = true,
                CreatedAtUtc = now,
            };

            var effectiveMin = minimum ?? material.MinimumStock;
            var effectiveReorder = reorder ?? material.ReorderPoint;
            var effectiveMax = maximum ?? material.MaximumStock;
            if (effectiveMax > 0 && effectiveMin > effectiveMax)
            {
                errors.Add(row.RowNumber, "Minimo", $"El mínimo ({effectiveMin:0.###}) no puede ser mayor que el máximo ({effectiveMax:0.###}).");
                continue;
            }

            if (effectiveMax > 0 && effectiveReorder > effectiveMax)
            {
                errors.Add(row.RowNumber, "PuntoReposicion", $"El punto de reposición ({effectiveReorder:0.###}) no puede ser mayor que el máximo ({effectiveMax:0.###}).");
                continue;
            }

            var changed = false;
            void Set<T>(T? value, Func<T> get, Action<T> set) where T : notnull
            {
                if (value is null || EqualityComparer<T>.Default.Equals(get(), value)) return;
                set(value);
                changed = true;
            }

            Set(description, () => material.Description, v => material.Description = v);
            Set(group, () => material.Group, v => material.Group = v);
            Set(unit, () => material.UnitOfMeasure, v => material.UnitOfMeasure = v);
            Set(partNumber, () => material.PartNumber, v => material.PartNumber = v);
            Set(brand, () => material.Brand ?? string.Empty, v => material.Brand = v);
            Set(barcode, () => material.Barcode ?? string.Empty, v => material.Barcode = v);
            Set(currency, () => material.Currency, v => material.Currency = v);
            Set(satCode, () => material.SatCode ?? string.Empty, v => material.SatCode = v);
            SetDecimal(cost, () => material.UnitCost, v => material.UnitCost = v, ref changed);
            SetDecimal(price, () => material.SuggestedPrice, v => material.SuggestedPrice = v, ref changed);
            SetDecimal(tax, () => material.TaxRate, v => material.TaxRate = v, ref changed);
            SetDecimal(weight, () => material.WeightKg ?? -1m, v => material.WeightKg = v, ref changed);
            SetDecimal(minimum, () => material.MinimumStock, v => material.MinimumStock = v, ref changed);
            SetDecimal(reorder, () => material.ReorderPoint, v => material.ReorderPoint = v, ref changed);
            SetDecimal(maximum, () => material.MaximumStock, v => material.MaximumStock = v, ref changed);
            SetBool(purchasable, () => material.IsPurchasable, v => material.IsPurchasable = v, ref changed);
            SetBool(sellable, () => material.IsSellable, v => material.IsSellable = v, ref changed);
            if (service is { } isService && material.IsService != isService)
            {
                material.IsService = isService;
                // Un servicio no lleva existencias.
                material.IsInventoryTracked = !isService;
                changed = true;
            }

            if (isNew)
            {
                material.UpdatedAtUtc = now;
                db.Materials.Add(material);
                existing[key] = material;
                created++;
            }
            else if (changed)
            {
                material.UpdatedAtUtc = now;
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
            logger.LogInformation("Importación de catálogo {File}: {Created} altas, {Updated} actualizaciones, {Unchanged} sin cambios",
                fileName, created, updated, unchanged);
        }
        else
        {
            // Nada de lo validado debe llegar a la base de datos.
            db.ChangeTracker.Clear();
        }

        return new ImportReport(Kind, Path.GetFileName(fileName), dryRun, applied, table.Rows.Count, created, updated, unchanged,
            errors.Count, errors.Items, map.Where(pair => pair.Value >= 0).Select(pair => pair.Key).ToList());
    }

    /// <summary>Fila de ejemplo, en el mismo orden que <see cref="Columns"/> (compartida por CSV y Excel).</summary>
    private static readonly string[] SampleRow =
        ["CEM-50", "Cemento gris 50 kg", "Cementos", "BULTO", "CPC-30R", "Cemex", "7501234567890", "MXN", "185.50", "229.00",
         "16", "30111601", "50", "20", "40", "200", "Si", "Si", "No"];

    /// <summary>Plantilla CSV (UTF-8 con BOM para que Excel respete los acentos) con una fila de ejemplo.</summary>
    public static string TemplateCsv() =>
        "﻿" + string.Join(',', Columns.Select(column => column.Header)) + "\r\n" + string.Join(',', SampleRow) + "\r\n";

    /// <summary>
    /// Plantilla Excel con formato corporativo. Los encabezados salen de <see cref="Columns"/> (los mismos que lee
    /// la importación); aquí solo se agrega la presentación: uso, descripción, tipo de dato y ancho de cada columna.
    /// </summary>
    public static byte[] TemplateXlsx()
    {
        var guide = new Dictionary<string, TemplateColumn>
        {
            ["Clave"] = new("Clave", "Clave única del material. Si ya existe se actualiza; si no, se da de alta.", true, Width: 14),
            ["Descripcion"] = new("Descripcion", "Nombre del material. Obligatoria para altas; en actualizaciones puede quedar vacía.", true, Width: 34),
            ["Grupo"] = new("Grupo", "Familia o línea (Cementos, Aceros, Agregados…). Obligatorio para altas.", true, Width: 18),
            ["Unidad"] = new("Unidad", "Unidad de venta: BULTO, PZA, KG, M3, ML… Obligatoria para altas.", true, Width: 11),
            ["NumeroParte"] = new("NumeroParte", "Número de parte del fabricante.", Width: 15),
            ["Marca"] = new("Marca", "Marca comercial.", Width: 14),
            ["CodigoBarras"] = new("CodigoBarras", "EAN/UPC. Se guarda como texto para conservar ceros a la izquierda.", Width: 17),
            ["Moneda"] = new("Moneda", "Código de moneda (MXN, USD). Vacío = MXN en altas.", Width: 10),
            ["Costo"] = new("Costo", "Costo unitario sin IVA. Solo números, sin signo $.", Kind: TemplateColumnKind.Number, Width: 12),
            ["PrecioSugerido"] = new("PrecioSugerido", "Precio de venta sugerido sin IVA.", Kind: TemplateColumnKind.Number, Width: 15),
            ["IVA"] = new("IVA", "Tasa de IVA en porcentaje: 16, 8 o 0 (no 0.16).", Kind: TemplateColumnKind.Number, Width: 8),
            ["ClaveSAT"] = new("ClaveSAT", "Clave de producto o servicio del SAT (8 dígitos).", Width: 13),
            ["PesoKg"] = new("PesoKg", "Peso por unidad en kilogramos (para la capacidad de las unidades).", Kind: TemplateColumnKind.Number, Width: 10),
            ["Minimo"] = new("Minimo", "Existencia mínima. No puede ser mayor que el máximo.", Kind: TemplateColumnKind.Number, Width: 10),
            ["PuntoReposicion"] = new("PuntoReposicion", "Existencia en la que se sugiere comprar. No puede ser mayor que el máximo.", Kind: TemplateColumnKind.Number, Width: 16),
            ["Maximo"] = new("Maximo", "Existencia máxima recomendada.", Kind: TemplateColumnKind.Number, Width: 10),
            ["Comprable"] = new("Comprable", "Si o No: aparece en compras.", Kind: TemplateColumnKind.YesNo, Width: 12),
            ["Vendible"] = new("Vendible", "Si o No: aparece en ventas.", Kind: TemplateColumnKind.YesNo, Width: 11),
            ["Servicio"] = new("Servicio", "Si o No: es un servicio (no lleva inventario).", Kind: TemplateColumnKind.YesNo, Width: 11),
        };

        return XlsxTemplateWriter.Build(new XlsxTemplate(
            "Plantilla de catálogo de materiales",
            "Construpac · LOGAPI-CON — Captura en la hoja «Datos» y súbela en Inventario › Importar.",
            Columns.Select(column => guide[column.Header]).ToList(),
            [SampleRow],
            [
                "No cambies ni reordenes los encabezados de la hoja «Datos»: la importación los usa para reconocer cada columna.",
                "Encabezado azul = obligatoria (para altas); marino = opcional. Las celdas vacías conservan el dato actual.",
                "La fila sombreada es un ejemplo: reemplázala o bórrala antes de importar, o se cargará como un material más.",
                "Usa primero «Validar» en el sistema: revisa todo sin guardar. Con un solo error no se guarda ninguna fila.",
                $"Máximo {SpreadsheetReader.MaxDataRows:N0} filas y 10 MB por archivo.",
            ]));
    }

    private static void SetDecimal(decimal? value, Func<decimal> get, Action<decimal> set, ref bool changed)
    {
        if (value is not { } v || get() == v) return;
        set(v);
        changed = true;
    }

    private static void SetBool(bool? value, Func<bool> get, Action<bool> set, ref bool changed)
    {
        if (value is not { } v || get() == v) return;
        set(v);
        changed = true;
    }

    private static string Cell(SpreadsheetRow row, int index) => index >= 0 && index < row.Cells.Count ? row.Cells[index].Trim() : string.Empty;

    /// <summary>Lectura tipada de una fila, registrando errores por columna.</summary>
    private sealed class RowValues(SpreadsheetRow row, IReadOnlyDictionary<string, int> map, ImportErrorList errors)
    {
        private string Raw(string column) => map.TryGetValue(column, out var index) ? Cell(row, index) : string.Empty;

        public string? Text(string column, int maxLength)
        {
            var value = Raw(column);
            if (value.Length == 0) return null;
            if (value.Length > maxLength)
            {
                errors.Add(row.RowNumber, column, $"Admite hasta {maxLength} caracteres.");
                return null;
            }
            return value;
        }

        public decimal? Decimal(string column, decimal max = 999_999_999_999m)
        {
            var value = Raw(column);
            if (value.Length == 0) return null;
            if (!SpreadsheetReader.TryParseDecimal(value, out var number))
            {
                errors.Add(row.RowNumber, column, $"'{value}' no es un número válido.");
                return null;
            }
            if (number < 0 || number > max)
            {
                errors.Add(row.RowNumber, column, max < 1_000m ? $"Debe estar entre 0 y {max:0.##}." : "No puede ser negativo.");
                return null;
            }
            return number;
        }

        public bool? Boolean(string column)
        {
            var value = Raw(column);
            try
            {
                return SpreadsheetReader.ParseBoolean(value);
            }
            catch (FormatException)
            {
                errors.Add(row.RowNumber, column, $"'{value}' no es válido; usa Si o No.");
                return null;
            }
        }
    }
}
