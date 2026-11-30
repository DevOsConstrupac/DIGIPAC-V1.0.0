using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Imports;

/// <summary>
/// Etapa 6 · Carga masiva de sucursales y almacenes por Excel/CSV, todo o nada, con «Validar» (dryRun) previo. Cada fila
/// se busca por Clave: si existe se actualiza, si no se crea (reimportar no duplica). Las columnas vacías no borran datos.
/// </summary>
public sealed class BranchImportService(AppDbContext db, ICurrentUser currentUser, ILogger<BranchImportService> logger)
{
    public const string Kind = "branches";

    public static readonly IReadOnlyList<(string Header, string[] Aliases)> Columns =
    [
        ("Clave", ["Clave", "Codigo", "Code"]),
        ("Nombre", ["Nombre", "Name"]),
        ("Tipo", ["Tipo", "Type"]),
        ("Prefijo", ["Prefijo", "PrefijoFolio", "FolioPrefix"]),
        ("Direccion", ["Direccion", "Domicilio", "Address"]),
        ("Ciudad", ["Ciudad", "City"]),
        ("Estado", ["Estado", "State"]),
        ("CP", ["CP", "CodigoPostal", "PostalCode"]),
        ("Latitud", ["Latitud", "Lat", "Latitude"]),
        ("Longitud", ["Longitud", "Lng", "Longitude"]),
        ("SerieFiscal", ["SerieFiscal", "Serie", "InvoiceSerie"]),
        ("AlmacenPrincipal", ["AlmacenPrincipal", "MainWarehouse"]),
        ("Activo", ["Activo", "Active"]),
    ];

    private static readonly string[][] SampleRows =
    [
        ["SUC-NTE", "Sucursal Norte", "Sucursal", "NTE", "Calle 60 #500, Col. Centro", "Mérida", "Yucatán", "97000", "21.0450", "-89.6250", "NTE", "SUC-NTE-ALM", "Sí"],
        ["SUC-NTE-ALM", "Almacén Sucursal Norte", "Almacén", "NTEA", "Calle 60 #500, Col. Centro", "Mérida", "Yucatán", "97000", "21.0451", "-89.6251", "", "", "Sí"],
    ];

    private sealed record Row(int Number, string Code, string Name, string Type, string? Prefix, string? Address, string? City, string? State,
        string? PostalCode, decimal? Latitude, decimal? Longitude, string? Serie, string? MainCode, bool? Active);

    public async Task<ImportReport> ImportAsync(Stream content, string fileName, bool dryRun, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var table = SpreadsheetReader.Read(content, fileName);
        var map = Columns.ToDictionary(column => column.Header, column => table.Column(column.Aliases));
        if (map["Clave"] < 0 || map["Nombre"] < 0)
        {
            throw new BadRequestException("Faltan las columnas obligatorias Clave y Nombre. Descarga la plantilla para ver el formato.", "import.missing_columns");
        }

        string Cell(SpreadsheetRow row, string column) =>
            map[column] is var index and >= 0 && index < row.Cells.Count ? row.Cells[index].Trim() : string.Empty;
        static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        var errors = new ImportErrorList();
        var rows = new List<Row>();
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var sheetRow in table.Rows)
        {
            var code = Cell(sheetRow, "Clave").ToUpperInvariant();
            var name = Cell(sheetRow, "Nombre");
            if (code.Length is < 2 or > 50) errors.Add(sheetRow.RowNumber, "Clave", "La clave debe tener entre 2 y 50 caracteres.");
            if (name.Length is < 3 or > 150) errors.Add(sheetRow.RowNumber, "Nombre", "El nombre debe tener entre 3 y 150 caracteres.");
            if (code.Length > 0 && seen.TryGetValue(code, out var first)) errors.Add(sheetRow.RowNumber, "Clave", $"La clave {code} se repite (fila {first}).");
            else if (code.Length > 0) seen[code] = sheetRow.RowNumber;

            var typeText = SpreadsheetReader.NormalizeHeader(Cell(sheetRow, "Tipo"));
            var type = typeText switch
            {
                "" or "sucursal" or "branch" => WarehouseTypes.Branch,
                "almacen" or "warehouse" or "bodega" => WarehouseTypes.Warehouse,
                _ => null,
            };
            if (type is null) errors.Add(sheetRow.RowNumber, "Tipo", "Usa Sucursal o Almacén.");

            string? prefix = null;
            try { prefix = Folios.NormalizePrefix(Blank(Cell(sheetRow, "Prefijo"))); }
            catch (BadRequestException exception) { errors.Add(sheetRow.RowNumber, "Prefijo", exception.Message); }

            decimal? Coordinate(string column, decimal limit)
            {
                var text = Cell(sheetRow, column);
                if (text.Length == 0) return null;
                if (SpreadsheetReader.TryParseDecimal(text, out var value) && Math.Abs(value) <= limit) return Math.Round(value, 8);
                errors.Add(sheetRow.RowNumber, column, $"'{text}' no es una coordenada válida.");
                return null;
            }

            var latitude = Coordinate("Latitud", 90m);
            var longitude = Coordinate("Longitud", 180m);
            var postal = Blank(Cell(sheetRow, "CP"));
            if (postal is not null && !System.Text.RegularExpressions.Regex.IsMatch(postal, @"^\d{5}$")) errors.Add(sheetRow.RowNumber, "CP", "El código postal debe tener 5 dígitos.");

            var serie = Blank(Cell(sheetRow, "SerieFiscal"))?.ToUpperInvariant();
            if (serie is not null && !System.Text.RegularExpressions.Regex.IsMatch(serie, "^[A-Z0-9-]{1,25}$")) errors.Add(sheetRow.RowNumber, "SerieFiscal", "La serie admite letras, dígitos y guion (máx. 25).");

            bool? active = null;
            try { active = SpreadsheetReader.ParseBoolean(Cell(sheetRow, "Activo")); }
            catch (FormatException) { errors.Add(sheetRow.RowNumber, "Activo", "Usa Sí o No."); }

            rows.Add(new Row(sheetRow.RowNumber, code, name, type ?? WarehouseTypes.Branch, prefix, Blank(Cell(sheetRow, "Direccion")), Blank(Cell(sheetRow, "Ciudad")),
                Blank(Cell(sheetRow, "Estado")), postal, latitude, longitude, serie, Blank(Cell(sheetRow, "AlmacenPrincipal"))?.ToUpperInvariant(), active));
        }

        var existing = await db.Warehouses.ToListAsync(cancellationToken);
        var byCode = existing.ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);
        var fileCodes = rows.Select(row => row.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Prefijos y series únicos contra la base (sin contar la propia fila) y dentro del archivo.
        var prefixOwners = existing.Where(item => item.FolioPrefix != null).ToDictionary(item => item.FolioPrefix!, item => item.Code, StringComparer.Ordinal);
        var serieOwners = existing.Where(item => item.InvoiceSerie != null).GroupBy(item => item.InvoiceSerie!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Code, StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (row.Prefix is { } prefix)
            {
                if (prefixOwners.TryGetValue(prefix, out var owner) && !string.Equals(owner, row.Code, StringComparison.OrdinalIgnoreCase))
                    errors.Add(row.Number, "Prefijo", $"El prefijo {prefix} ya lo usa {owner}.");
                else prefixOwners[prefix] = row.Code;
            }

            if (row.Serie is { } serie)
            {
                if (serieOwners.TryGetValue(serie, out var owner) && !string.Equals(owner, row.Code, StringComparison.OrdinalIgnoreCase))
                    errors.Add(row.Number, "SerieFiscal", $"La serie {serie} ya la usa {owner}.");
                else serieOwners[serie] = row.Code;
            }

            var current = byCode.GetValueOrDefault(row.Code);
            if (current is null && row.Address is null) errors.Add(row.Number, "Direccion", "La dirección es obligatoria para dar de alta.");
            if (row.Address is { Length: < 5 }) errors.Add(row.Number, "Direccion", "La dirección debe tener al menos 5 caracteres.");
            if (row.Type == WarehouseTypes.Branch &&
                GeoSanity.Problem(row.Latitude ?? current?.Latitude, row.Longitude ?? current?.Longitude) is { } problem)
            {
                errors.Add(row.Number, "Latitud", $"Ubica la sucursal: {problem}.");
            }

            if (row.MainCode is { } main && !byCode.ContainsKey(main) && !fileCodes.Contains(main))
                errors.Add(row.Number, "AlmacenPrincipal", $"No existe el almacén {main} ni viene en el archivo.");
            if (row.MainCode is { } self && string.Equals(self, row.Code, StringComparison.OrdinalIgnoreCase))
                errors.Add(row.Number, "AlmacenPrincipal", "Una sucursal no puede ser su propio almacén principal.");
        }

        int created = 0, updated = 0, unchanged = 0;
        if (errors.Count == 0)
        {
            foreach (var row in rows)
            {
                var warehouse = byCode.GetValueOrDefault(row.Code);
                var isNew = warehouse is null;
                warehouse ??= new Warehouse { Code = row.Code, Address = row.Address!, IsActive = true };
                var before = (warehouse.Name, warehouse.Type, warehouse.FolioPrefix, warehouse.Address, warehouse.City, warehouse.State, warehouse.PostalCode,
                    warehouse.Latitude, warehouse.Longitude, warehouse.InvoiceSerie, warehouse.IsActive);

                warehouse.Name = row.Name;
                warehouse.Type = row.Type;
                warehouse.FolioPrefix = row.Prefix ?? warehouse.FolioPrefix;
                warehouse.Address = row.Address ?? warehouse.Address;
                warehouse.City = row.City ?? warehouse.City;
                warehouse.State = row.State ?? warehouse.State;
                warehouse.PostalCode = row.PostalCode ?? warehouse.PostalCode;
                warehouse.Latitude = row.Latitude ?? warehouse.Latitude;
                warehouse.Longitude = row.Longitude ?? warehouse.Longitude;
                warehouse.InvoiceSerie = row.Serie ?? warehouse.InvoiceSerie;
                warehouse.IsActive = row.Active ?? warehouse.IsActive;

                if (isNew) { db.Warehouses.Add(warehouse); byCode[row.Code] = warehouse; created++; }
                else if (before != (warehouse.Name, warehouse.Type, warehouse.FolioPrefix, warehouse.Address, warehouse.City, warehouse.State,
                             warehouse.PostalCode, warehouse.Latitude, warehouse.Longitude, warehouse.InvoiceSerie, warehouse.IsActive)) updated++;
                else unchanged++;
            }
        }

        var applied = !dryRun && errors.Count == 0;
        if (!applied)
        {
            // «Validar» (o con errores) no deja nada pendiente en el contexto: un guardado posterior no debe arrastrarlo.
            db.ChangeTracker.Clear();
        }
        else
        {
            await db.SaveChangesAsync(cancellationToken);

            // Almacén principal: se resuelve después de guardar (puede venir en el mismo archivo).
            var mains = 0;
            foreach (var row in rows.Where(row => row.MainCode is not null))
            {
                var branch = byCode[row.Code];
                var main = byCode[row.MainCode!];
                if (branch.MainWarehouseId != main.Id) { branch.MainWarehouseId = main.Id; mains++; }
            }

            if (mains > 0) await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Importación de sucursales {File} por {UserId}: {Created} nuevas, {Updated} actualizadas", fileName, userId, created, updated);
        }

        return new ImportReport(Kind, fileName, dryRun, applied, rows.Count, created, updated, unchanged, errors.Count, errors.Items,
            Columns.Where(column => map[column.Header] >= 0).Select(column => column.Header).ToList());
    }

    public static string TemplateCsv() =>
        "﻿" + string.Join(',', Columns.Select(column => column.Header)) + "\r\n" +
        string.Concat(SampleRows.Select(row => string.Join(',', row.Select(cell => cell.Contains(',') ? $"\"{cell}\"" : cell)) + "\r\n"));

    public static byte[] TemplateXlsx() => XlsxTemplateWriter.Build(new XlsxTemplate(
        "Plantilla de sucursales y almacenes",
        "Construpac · Digipac — Una fila por sucursal o almacén. Captura en la hoja «Datos».",
        [
            new("Clave", "Clave única. Si ya existe se actualiza; si no, se da de alta.", true, Width: 14),
            new("Nombre", "Nombre (3 a 150).", true, Width: 28),
            new("Tipo", "Sucursal o Almacén. Vacío = Sucursal.", Width: 11),
            new("Prefijo", "Prefijo de folios (2–5, empieza con letra). Vacío = se conserva o se sugiere uno.", Width: 9),
            new("Direccion", "Dirección (obligatoria al dar de alta).", Width: 32),
            new("Ciudad", "Ciudad.", Width: 14),
            new("Estado", "Estado.", Width: 12),
            new("CP", "Código postal (5 dígitos).", Width: 8),
            new("Latitud", "Coordenada (obligatoria para sucursales: salida y regreso de rutas).", Kind: TemplateColumnKind.Number, Width: 11),
            new("Longitud", "Coordenada (obligatoria para sucursales).", Kind: TemplateColumnKind.Number, Width: 11),
            new("SerieFiscal", "Serie de facturas de la sucursal (única).", Width: 10),
            new("AlmacenPrincipal", "Clave del almacén principal de la sucursal (puede venir en este archivo).", Width: 16),
            new("Activo", "Sí o No. Vacío = se conserva.", Kind: TemplateColumnKind.YesNo, Width: 8),
        ],
        SampleRows,
        [
            "No cambies ni reordenes los encabezados de la hoja «Datos».",
            "Cada fila se busca por Clave: reimportar el archivo no duplica sucursales.",
            "Las columnas vacías no borran datos que ya existan en Digipac.",
            "Usa primero «Validar». Con un solo error no se guarda ninguna fila.",
        ]));
}

/// <summary>
/// Etapa 6 · Carga de inventarios de otras sucursales (conteo físico) por Excel/CSV, todo o nada, con «Validar» previo.
/// La columna Cantidad es el saldo contado: la diferencia contra el sistema se registra como ajuste en el kárdex
/// (mercancía) o en la existencia de insumos (general o por departamento), con el folio de la carga.
/// </summary>
public sealed class StockImportService(AppDbContext db, ICurrentUser currentUser, InventoryPostingService posting, IBusinessClock clock, ILogger<StockImportService> logger)
{
    public const string Kind = "stock";
    public const string ReferenceType = "StockImport";

    public static readonly IReadOnlyList<(string Header, string[] Aliases)> Columns =
    [
        ("Almacen", ["Almacen", "Sucursal", "Prefijo", "Warehouse"]),
        ("Tipo", ["Tipo", "Type"]),
        ("Clave", ["Clave", "Codigo", "NumeroParte", "Code"]),
        ("Departamento", ["Departamento", "Department"]),
        ("Cantidad", ["Cantidad", "Existencia", "Conteo", "Quantity"]),
        ("CostoUnitario", ["CostoUnitario", "Costo", "UnitCost"]),
        ("Notas", ["Notas", "Notes"]),
    ];

    private static readonly string[][] SampleRows =
    [
        ["NTE", "Material", "CEM-50", "", "120", "185.50", "Conteo inicial"],
        ["NTE", "Insumo", "PAP-500", "", "40", "", "Bodega"],
        ["NTE", "Insumo", "PAP-500", "REC", "5", "", "Recepción"],
    ];

    private sealed record Row(int Number, Warehouse Warehouse, Material? Material, OfficeSupply? Supply, Department? Department, decimal Quantity, decimal? Cost, string? Notes);

    /// <param name="warehouseIds">Almacenes que el usuario puede cargar; null = todos (alcance global).</param>
    public async Task<ImportReport> ImportAsync(Stream content, string fileName, bool dryRun, IReadOnlyCollection<int>? warehouseIds, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var table = SpreadsheetReader.Read(content, fileName);
        var map = Columns.ToDictionary(column => column.Header, column => table.Column(column.Aliases));
        if (map["Almacen"] < 0 || map["Clave"] < 0 || map["Cantidad"] < 0)
        {
            throw new BadRequestException("Faltan columnas obligatorias (Almacen, Clave, Cantidad). Descarga la plantilla.", "import.missing_columns");
        }

        string Cell(SpreadsheetRow row, string column) =>
            map[column] is var index and >= 0 && index < row.Cells.Count ? row.Cells[index].Trim() : string.Empty;

        var warehouses = await db.Warehouses.AsNoTracking().Where(item => item.IsActive).ToListAsync(cancellationToken);
        var materials = await db.Materials.AsNoTracking().Where(item => item.IsActive && item.IsInventoryTracked).ToListAsync(cancellationToken);
        var bySourceKey = materials.GroupBy(item => item.SourceKey, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var byPart = materials.Where(item => item.PartNumber.Length > 0).GroupBy(item => item.PartNumber, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1).ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var supplies = await db.OfficeSupplies.AsNoTracking().Where(item => item.IsActive).ToDictionaryAsync(item => item.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var departments = await db.Departments.AsNoTracking().Where(item => item.IsActive).ToListAsync(cancellationToken);

        var errors = new ImportErrorList();
        var rows = new List<Row>();
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var sheetRow in table.Rows)
        {
            var warehouseText = Cell(sheetRow, "Almacen");
            var warehouse = warehouses.FirstOrDefault(item => string.Equals(item.FolioPrefix, warehouseText, StringComparison.OrdinalIgnoreCase))
                            ?? warehouses.FirstOrDefault(item => string.Equals(item.Code, warehouseText, StringComparison.OrdinalIgnoreCase));
            if (warehouse is null) { errors.Add(sheetRow.RowNumber, "Almacen", $"No existe el almacén activo «{warehouseText}» (usa su prefijo o clave)."); continue; }
            if (warehouseIds is not null && !warehouseIds.Contains(warehouse.Id)) { errors.Add(sheetRow.RowNumber, "Almacen", $"{warehouse.Name} no está en tu sucursal."); continue; }

            var isSupply = SpreadsheetReader.NormalizeHeader(Cell(sheetRow, "Tipo")) is "insumo" or "insumos" or "officesupply";
            var key = Cell(sheetRow, "Clave");
            Material? material = null;
            OfficeSupply? supply = null;
            Department? department = null;

            if (isSupply)
            {
                if (!supplies.TryGetValue(key, out supply)) { errors.Add(sheetRow.RowNumber, "Clave", $"No existe el insumo activo {key}."); continue; }
                var departmentCode = Cell(sheetRow, "Departamento");
                if (departmentCode.Length > 0)
                {
                    department = departments.FirstOrDefault(item => item.WarehouseId == warehouse.Id && string.Equals(item.Code, departmentCode, StringComparison.OrdinalIgnoreCase));
                    if (department is null) { errors.Add(sheetRow.RowNumber, "Departamento", $"{warehouse.Name} no tiene el departamento {departmentCode}."); continue; }
                }
            }
            else
            {
                material = bySourceKey.GetValueOrDefault(key) ?? byPart.GetValueOrDefault(key);
                if (material is null) { errors.Add(sheetRow.RowNumber, "Clave", $"No existe el material inventariable {key} (clave o número de parte único)."); continue; }
                if (Cell(sheetRow, "Departamento").Length > 0) errors.Add(sheetRow.RowNumber, "Departamento", "El departamento solo aplica a insumos.");
            }

            var quantityText = Cell(sheetRow, "Cantidad");
            if (!SpreadsheetReader.TryParseDecimal(quantityText, out var quantity) || quantity < 0)
            {
                errors.Add(sheetRow.RowNumber, "Cantidad", $"'{quantityText}' no es una cantidad válida (saldo contado, 0 o mayor)."); continue;
            }

            decimal? cost = null;
            var costText = Cell(sheetRow, "CostoUnitario");
            if (costText.Length > 0)
            {
                if (SpreadsheetReader.TryParseDecimal(costText, out var parsed) && parsed >= 0) cost = Math.Round(parsed, 4);
                else errors.Add(sheetRow.RowNumber, "CostoUnitario", $"'{costText}' no es un costo válido.");
            }

            var identity = $"{warehouse.Id}|{(isSupply ? "S" : "M")}|{material?.Id ?? supply!.Id}|{department?.Id}";
            if (seen.TryGetValue(identity, out var first)) { errors.Add(sheetRow.RowNumber, "Clave", $"El artículo se repite para el mismo almacén (fila {first})."); continue; }
            seen[identity] = sheetRow.RowNumber;

            var notes = Cell(sheetRow, "Notas");
            rows.Add(new Row(sheetRow.RowNumber, warehouse, material, supply, department, Math.Round(quantity, 3), cost, notes.Length == 0 ? null : notes));
        }

        // Validación contra existencias: no dejar la existencia debajo de lo apartado.
        foreach (var row in rows.Where(row => row.Material is not null))
        {
            var stock = await db.WarehouseStocks.AsNoTracking().FirstOrDefaultAsync(item => item.WarehouseId == row.Warehouse.Id && item.MaterialId == row.Material!.Id, cancellationToken);
            if (stock is not null && row.Quantity < stock.QuantityReserved)
                errors.Add(row.Number, "Cantidad", $"Quedaría debajo de lo apartado ({stock.QuantityReserved:0.###}) de {row.Material!.Description}; libera o entrega antes.");
        }

        int created = 0, updated = 0, unchanged = 0;
        var applied = !dryRun && errors.Count == 0;
        var batch = clock.Now.ToString("yyyyMMddHHmmss");
        var folio = $"CARGA-INV-{batch}";

        foreach (var row in rows)
        {
            var notes = $"{folio} ({fileName}){(row.Notes is null ? string.Empty : ": " + row.Notes)}";
            if (row.Material is { } material)
            {
                var existing = await db.WarehouseStocks.AsNoTracking().FirstOrDefaultAsync(item => item.WarehouseId == row.Warehouse.Id && item.MaterialId == material.Id, cancellationToken);
                var delta = row.Quantity - (existing?.QuantityOnHand ?? 0m);
                if (existing is null) created++; else if (delta != 0) updated++; else unchanged++;
                if (!applied || delta == 0) continue;

                var stock = await posting.GetOrCreateStockAsync(row.Warehouse.Id, material.Id, row.Cost ?? material.UnitCost, cancellationToken);
                var reference = new MovementReference(ReferenceType, batch, userId, notes);
                if (delta > 0) posting.Receive(stock, delta, row.Cost ?? (stock.AverageUnitCost > 0 ? stock.AverageUnitCost : material.UnitCost), InventoryMovementType.AdjustmentIncrease, reference);
                else posting.Issue(stock, -delta, InventoryMovementType.AdjustmentDecrease, fromReserved: false, reference);
            }
            else
            {
                var supply = row.Supply!;
                var departmentId = row.Department?.Id;
                var stock = await db.OfficeSupplyStocks.FirstOrDefaultAsync(item => item.WarehouseId == row.Warehouse.Id && item.OfficeSupplyId == supply.Id &&
                                                                                    item.DepartmentId == departmentId, cancellationToken);
                var delta = row.Quantity - (stock?.Quantity ?? 0m);
                if (stock is null) created++; else if (delta != 0) updated++; else unchanged++;
                if (!applied || delta == 0) continue;

                if (stock is null)
                {
                    stock = new OfficeSupplyStock
                    {
                        OfficeSupplyId = supply.Id, WarehouseId = row.Warehouse.Id, DepartmentId = departmentId,
                        MinimumQuantity = departmentId is null ? supply.MinimumQuantity : 0m, UpdatedAtUtc = clock.UtcNow,
                    };
                    db.OfficeSupplyStocks.Add(stock);
                }

                stock.Quantity = row.Quantity;
                stock.UpdatedAtUtc = clock.UtcNow;
                var tracked = await db.OfficeSupplies.FirstAsync(item => item.Id == supply.Id, cancellationToken);
                tracked.Quantity += delta;
                tracked.UpdatedAtUtc = clock.UtcNow;
                db.OfficeSupplyMovements.Add(new OfficeSupplyMovement
                {
                    OfficeSupplyId = supply.Id, Type = OfficeSupplyMovementTypes.Adjustment, Quantity = delta, Balance = row.Quantity,
                    WarehouseId = row.Warehouse.Id, DepartmentId = departmentId, Area = row.Department?.Name,
                    Notes = notes.Length <= 300 ? notes : notes[..300], UserId = userId, CreatedAtUtc = clock.UtcNow,
                });
            }
        }

        if (applied)
        {
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Carga de inventario {Folio} ({File}) por {UserId}: {Rows} filas, {Updated} ajustadas", folio, fileName, userId, rows.Count, created + updated);
        }

        return new ImportReport(Kind, fileName, dryRun, applied, table.Rows.Count, created, updated, unchanged, errors.Count, errors.Items,
            Columns.Where(column => map[column.Header] >= 0).Select(column => column.Header).ToList());
    }

    public static string TemplateCsv() =>
        "﻿" + string.Join(',', Columns.Select(column => column.Header)) + "\r\n" +
        string.Concat(SampleRows.Select(row => string.Join(',', row.Select(cell => cell.Contains(',') ? $"\"{cell}\"" : cell)) + "\r\n"));

    public static byte[] TemplateXlsx() => XlsxTemplateWriter.Build(new XlsxTemplate(
        "Plantilla de inventario por sucursal",
        "Construpac · Digipac — Una fila por artículo y almacén con su saldo CONTADO. Captura en la hoja «Datos».",
        [
            new("Almacen", "Prefijo (NTE) o clave (SUC-NTE) del almacén o sucursal.", true, Width: 12),
            new("Tipo", "Material o Insumo. Vacío = Material.", Width: 10),
            new("Clave", "Clave o número de parte del material, o código del insumo.", true, Width: 16),
            new("Departamento", "Solo insumos: clave del departamento (vacío = existencia general de la sucursal).", Width: 14),
            new("Cantidad", "Saldo contado (0 o mayor). La diferencia contra el sistema se registra como ajuste.", true, TemplateColumnKind.Number, Width: 11),
            new("CostoUnitario", "Solo materiales: costo de lo que entra (vacío = costo promedio o de catálogo).", Kind: TemplateColumnKind.Number, Width: 13),
            new("Notas", "Observaciones del conteo.", Width: 24),
        ],
        SampleRows,
        [
            "La cantidad es el saldo físico contado, no lo que se agrega: se ajusta solo la diferencia.",
            "Los ajustes quedan en el kárdex con el folio CARGA-INV-… para su auditoría.",
            "No se permite dejar un material debajo de lo apartado para pedidos.",
            "Usa primero «Validar». Con un solo error no se guarda ninguna fila.",
        ]));
}
