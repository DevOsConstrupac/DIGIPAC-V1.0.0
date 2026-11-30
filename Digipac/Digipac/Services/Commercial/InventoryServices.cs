using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Reports;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Commercial;

/// <summary>
/// Baja masiva de materiales para cargar un catálogo limpio. Nunca borra historia: un material con movimientos, ventas,
/// compras, cotizaciones o precios se da de baja (inactivo y obsoleto); solo se elimina físicamente el que no tiene ninguna
/// referencia. Un material con existencia o reservas se bloquea.
/// </summary>
public sealed class MaterialBulkService(AppDbContext db, IBusinessClock clock, ICurrentUser currentUser, ILogger<MaterialBulkService> logger)
{
    public const string ConfirmationWord = "ELIMINAR";

    public async Task<BulkDeleteMaterialsResponse> DeleteAsync(BulkDeleteMaterialsRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!request.DryRun && !string.Equals(request.Confirmation?.Trim(), ConfirmationWord, StringComparison.Ordinal))
        {
            throw new BadRequestException($"Escribe {ConfirmationWord} para confirmar la baja masiva.", "materials.bulk_confirmation_required");
        }

        var query = db.Materials.AsQueryable();
        if (request.AllMaterials) { }
        else if (!string.IsNullOrWhiteSpace(request.Group)) query = query.Where(item => item.Group == request.Group.Trim());
        else if (request.MaterialIds.Count > 0) query = query.Where(item => request.MaterialIds.Contains(item.Id));
        else throw new BadRequestException("Indica los materiales, un grupo o «todos».", "materials.bulk_scope_required");

        var materials = await query.ToListAsync(cancellationToken);
        var ids = materials.Select(item => item.Id).ToList();
        var stocked = await db.WarehouseStocks.Where(item => ids.Contains(item.MaterialId) && (item.QuantityOnHand != 0 || item.QuantityReserved != 0))
            .Select(item => item.MaterialId).Distinct().ToListAsync(cancellationToken);
        var referenced = new HashSet<int>();
        referenced.UnionWith(await db.InventoryMovements.Where(item => ids.Contains(item.MaterialId)).Select(item => item.MaterialId).Distinct().ToListAsync(cancellationToken));
        referenced.UnionWith(await db.SalesOrderLines.Where(item => ids.Contains(item.MaterialId)).Select(item => item.MaterialId).Distinct().ToListAsync(cancellationToken));
        referenced.UnionWith(await db.PurchaseOrderLines.Where(item => item.MaterialId != null && ids.Contains(item.MaterialId.Value)).Select(item => item.MaterialId!.Value).Distinct().ToListAsync(cancellationToken));
        referenced.UnionWith(await db.QuoteLines.Where(item => ids.Contains(item.MaterialId)).Select(item => item.MaterialId).Distinct().ToListAsync(cancellationToken));
        referenced.UnionWith(await db.PriceListItems.Where(item => ids.Contains(item.MaterialId)).Select(item => item.MaterialId).Distinct().ToListAsync(cancellationToken));
        referenced.UnionWith(await db.WarehouseTransferLines.Where(item => item.MaterialId != null && ids.Contains(item.MaterialId.Value)).Select(item => item.MaterialId!.Value).Distinct().ToListAsync(cancellationToken));

        var blocked = materials.Where(item => stocked.Contains(item.Id))
            .Select(item => new BulkDeleteBlockedItem(item.Id, item.SourceKey, "Tiene existencia o reservas: ajusta el inventario a cero antes de darlo de baja."))
            .ToList();
        var toDeactivate = materials.Where(item => !stocked.Contains(item.Id) && referenced.Contains(item.Id)).ToList();
        var toDelete = materials.Where(item => !stocked.Contains(item.Id) && !referenced.Contains(item.Id)).ToList();

        if (!request.DryRun)
        {
            var now = clock.UtcNow;
            foreach (var material in toDeactivate)
            {
                material.IsActive = false;
                material.IsObsolete = true;
                material.ObsoletedAtUtc = now;
                material.ObsoletedByUserId = userId;
                material.ObsoleteReason = "Baja masiva para carga de catálogo nuevo";
                material.UpdatedAtUtc = now;
            }

            var deleteIds = toDelete.Select(item => item.Id).ToList();
            db.WarehouseStocks.RemoveRange(await db.WarehouseStocks.Where(item => deleteIds.Contains(item.MaterialId)).ToListAsync(cancellationToken));
            db.Materials.RemoveRange(toDelete);
            await db.SaveChangesAsync(cancellationToken);
            logger.LogWarning("Baja masiva de materiales por {UserId}: {Deleted} eliminados, {Deactivated} dados de baja, {Blocked} bloqueados",
                userId, toDelete.Count, toDeactivate.Count, blocked.Count);
        }

        return new BulkDeleteMaterialsResponse(materials.Count, toDelete.Count, toDeactivate.Count, blocked.Count, request.DryRun, blocked.Take(100).ToList());
    }
}

/// <summary>Reporte para auditoría: estatus actual de cada existencia y su trazabilidad (kárdex) en el periodo.</summary>
public sealed class InventoryAuditService(AppDbContext db, IBusinessClock clock)
{
    public async Task<InventoryAuditResponse> BuildAsync(int? warehouseId, DateTime? from, DateTime? to, bool onlyFindings, CancellationToken cancellationToken)
    {
        var end = (to ?? clock.Today).Date;
        var start = (from ?? end.AddDays(-30)).Date;
        var startUtc = Accounting.CfdiService.BusinessDayStartUtc(start, clock);
        var endUtc = Accounting.CfdiService.BusinessDayStartUtc(end.AddDays(1), clock);

        var stocks = await db.WarehouseStocks.AsNoTracking().Include(item => item.Material)
            .Where(item => warehouseId == null || item.WarehouseId == warehouseId).ToListAsync(cancellationToken);
        var names = await db.Warehouses.AsNoTracking().ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var movements = await db.InventoryMovements.AsNoTracking()
            .Where(item => warehouseId == null || item.WarehouseId == warehouseId)
            .Select(item => new { item.WarehouseId, item.MaterialId, item.MovementType, item.PreviousBalance, item.NewBalance, item.UserId, item.CreatedAtUtc, item.Id })
            .ToListAsync(cancellationToken);
        var byKey = movements.GroupBy(item => (item.WarehouseId, item.MaterialId)).ToDictionary(group => group.Key, group => group.OrderBy(item => item.Id).ToList());

        var rows = stocks.Select(stock =>
        {
            var history = byKey.GetValueOrDefault((stock.WarehouseId, stock.MaterialId)) ?? [];
            var last = history.LastOrDefault();
            var inPeriod = history.Where(item => item.CreatedAtUtc >= startUtc && item.CreatedAtUtc < endUtc).ToList();
            var findings = new List<string>();
            if (stock.QuantityOnHand < 0) findings.Add("Existencia negativa");
            if (stock.QuantityReserved > stock.QuantityOnHand) findings.Add("Reservado mayor que la existencia");
            if (stock.QuantityReserved < 0) findings.Add("Reserva negativa");
            if (stock.Material.MinimumStock > 0 && stock.QuantityOnHand - stock.QuantityReserved < stock.Material.MinimumStock) findings.Add("Debajo del mínimo");
            if (last is not null && last.NewBalance != stock.QuantityOnHand) findings.Add("El kárdex no coincide con la existencia");
            if (last is null && stock.QuantityOnHand != 0) findings.Add("Existencia sin movimientos que la respalden");
            if (last is not null && last.CreatedAtUtc < clock.UtcNow.AddDays(-90) && stock.QuantityOnHand > 0) findings.Add("Sin movimientos en 90 días");

            return new InventoryAuditRow(
                stock.WarehouseId, names.GetValueOrDefault(stock.WarehouseId, $"Almacén {stock.WarehouseId}"), stock.MaterialId, stock.Material.SourceKey,
                stock.Material.Description, stock.Material.UnitOfMeasure, stock.QuantityOnHand, stock.QuantityReserved, stock.QuantityOnHand - stock.QuantityReserved,
                stock.Material.MinimumStock, stock.AverageUnitCost, Math.Round(stock.QuantityOnHand * stock.AverageUnitCost, 2), last?.CreatedAtUtc,
                last?.MovementType.ToString(), last?.UserId, inPeriod.Count,
                inPeriod.Where(item => item.NewBalance > item.PreviousBalance).Sum(item => item.NewBalance - item.PreviousBalance),
                inPeriod.Where(item => item.NewBalance < item.PreviousBalance).Sum(item => item.PreviousBalance - item.NewBalance),
                last?.NewBalance, findings);
        })
        .Where(row => !onlyFindings || row.Findings.Count > 0)
        .OrderByDescending(row => row.Findings.Count).ThenBy(row => row.WarehouseName).ThenBy(row => row.SourceKey)
        .ToList();

        return new InventoryAuditResponse(start, end, clock.UtcNow, rows.Count, rows.Count(row => row.Findings.Count > 0), rows.Sum(row => row.StockValue), rows);
    }

    public static byte[] ToXlsx(InventoryAuditResponse report)
    {
        var sheet = new XlsxSheet("Auditoría de inventario", 18, 14, 40, 10, 12, 12, 12, 12, 14, 16, 20, 16, 10, 12, 12, 14, 50) { FreezeAfterRow = 3 };
        sheet.Row(XlsxCell.Text("Auditoría de inventario", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Periodo {report.From:dd/MM/yyyy} – {report.To:dd/MM/yyyy} · {report.Items} existencias · {report.ItemsWithFindings} con hallazgos", XlsxStyle.Muted))
            .Row(new[] { "Almacén", "Clave", "Descripción", "Unidad", "Existencia", "Reservado", "Disponible", "Mínimo", "Costo prom.", "Valor",
                         "Último movimiento", "Tipo", "Usuario", "Movs. periodo", "Entradas", "Salidas", "Hallazgos" }
                .Select(label => XlsxCell.Text(label, XlsxStyle.Header)).ToArray());
        foreach (var row in report.Rows)
        {
            sheet.Row(XlsxCell.Text(row.WarehouseName), XlsxCell.Text(row.SourceKey), XlsxCell.Text(row.Description), XlsxCell.Text(row.UnitOfMeasure),
                new XlsxCell(row.OnHand), new XlsxCell(row.Reserved), new XlsxCell(row.Available), new XlsxCell(row.MinimumStock),
                XlsxCell.Money(row.AverageUnitCost), XlsxCell.Money(row.StockValue),
                XlsxCell.Text(row.LastMovementAtUtc?.ToString("yyyy-MM-dd HH:mm") ?? "—"), XlsxCell.Text(row.LastMovementType ?? ""),
                XlsxCell.Text(row.LastMovementUserId ?? ""), XlsxCell.Int(row.MovementsInPeriod), new XlsxCell(row.EntriesInPeriod),
                new XlsxCell(row.ExitsInPeriod), XlsxCell.Text(row.Findings.Count == 0 ? "OK" : string.Join("; ", row.Findings)));
        }

        sheet.Row(XlsxCell.Text("Valor total", XlsxStyle.Bold), XlsxCell.Text(""), XlsxCell.Text(""), XlsxCell.Text(""), XlsxCell.Text(""), XlsxCell.Text(""),
            XlsxCell.Text(""), XlsxCell.Text(""), XlsxCell.Text(""), XlsxCell.Money(report.TotalValue, bold: true));
        return XlsxWorkbookWriter.Build("Auditoría de inventario", [sheet]);
    }
}

/// <summary>Insumos internos (papelería, limpieza, consumibles): entradas, salidas por área y ajustes con kárdex propio.</summary>
public sealed class OfficeSupplyService(AppDbContext db, IBusinessClock clock, ICurrentUser currentUser)
{
    /// <param name="warehouseId">Con almacén: cantidad, mínimo y alerta de ese almacén. Sin él: el total.</param>
    public async Task<IReadOnlyList<OfficeSupplyResponse>> ListAsync(string? search, bool lowOnly, CancellationToken cancellationToken, int? warehouseId = null)
    {
        var query = db.OfficeSupplies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Name.Contains(term) || item.Code.Contains(term) || item.Category.Contains(term));
        }

        var supplies = await query.OrderBy(item => item.Category).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        var ids = supplies.Select(item => item.Id).ToList();
        var stocks = await db.OfficeSupplyStocks.AsNoTracking().Where(item => ids.Contains(item.OfficeSupplyId)).ToListAsync(cancellationToken);
        var names = await WarehouseNamesAsync(stocks.Select(item => item.WarehouseId), cancellationToken);

        var items = supplies.Select(item => ToResponse(item, stocks.Where(stock => stock.OfficeSupplyId == item.Id).ToList(), names, warehouseId));
        return (lowOnly ? items.Where(item => item.IsLow) : items).ToList();
    }

    public async Task<OfficeSupplyResponse> UpsertAsync(int? id, UpsertOfficeSupplyRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.OfficeSupplies.AnyAsync(item => item.Code == code && item.Id != id, cancellationToken))
        {
            throw new ConflictException($"Ya existe el insumo {code}.", "office_supply.duplicated_code");
        }

        OfficeSupply supply;
        if (id is { } existing)
        {
            supply = await db.OfficeSupplies.FirstOrDefaultAsync(item => item.Id == existing, cancellationToken)
                     ?? throw new NotFoundException($"No existe el insumo #{existing}.", "office_supply.not_found");
        }
        else
        {
            supply = new OfficeSupply();
            db.OfficeSupplies.Add(supply);
        }

        supply.Code = code;
        supply.Name = request.Name.Trim();
        supply.Category = string.IsNullOrWhiteSpace(request.Category) ? "Papelería" : request.Category.Trim();
        supply.UnitOfMeasure = string.IsNullOrWhiteSpace(request.UnitOfMeasure) ? "PZA" : request.UnitOfMeasure.Trim().ToUpperInvariant();
        supply.MinimumQuantity = request.MinimumQuantity;
        supply.Location = string.IsNullOrWhiteSpace(request.Location) ? null : request.Location.Trim();
        supply.IsActive = request.IsActive;
        supply.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(supply.Id, cancellationToken);
    }

    /// <summary>
    /// Entrada, salida por área o ajuste. Con almacén afecta su existencia; sin almacén, la parte sin asignar (como antes de la
    /// Etapa 3). El total del insumo es siempre sin asignar + existencias de los almacenes (incluido lo que viaja).
    /// </summary>
    public async Task<OfficeSupplyResponse> MoveAsync(int id, OfficeSupplyMovementRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var supply = await db.OfficeSupplies.FirstOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken)
                     ?? throw new NotFoundException($"No existe el insumo #{id} o está inactivo.", "office_supply.not_found");
        var quantity = Math.Round(request.Quantity, 3);

        if (request.Type == OfficeSupplyMovementTypes.Issue && string.IsNullOrWhiteSpace(request.Area))
        {
            throw new BadRequestException("Indica el área que recibe el insumo.", "office_supply.area_required");
        }

        OfficeSupplyStock? stock = null;
        decimal current;
        if (request.WarehouseId is { } warehouseId)
        {
            if (!await db.Warehouses.AnyAsync(item => item.Id == warehouseId && item.IsActive, cancellationToken))
            {
                throw new BadRequestException("El almacén no existe o está inactivo.", "office_supply.invalid_warehouse");
            }

            stock = await db.OfficeSupplyStocks.FirstOrDefaultAsync(
                item => item.OfficeSupplyId == id && item.WarehouseId == warehouseId && item.DepartmentId == null, cancellationToken);
            if (stock is null)
            {
                stock = new OfficeSupplyStock
                {
                    OfficeSupplyId = id, WarehouseId = warehouseId, MinimumQuantity = supply.MinimumQuantity, Location = supply.Location, UpdatedAtUtc = clock.UtcNow,
                };
                db.OfficeSupplyStocks.Add(stock);
            }

            current = stock.Quantity;
        }
        else
        {
            current = supply.Quantity - await AssignedAsync(id, cancellationToken);
        }

        var balance = request.Type switch
        {
            OfficeSupplyMovementTypes.Entry when quantity > 0 => current + quantity,
            OfficeSupplyMovementTypes.Issue when quantity > 0 && quantity <= current => current - quantity,
            OfficeSupplyMovementTypes.Issue when quantity > current => throw new BusinessRuleException(
                $"Solo hay {current:0.###} {supply.UnitOfMeasure} de {supply.Name}" + (stock is null ? "." : " en ese almacén."), "office_supply.insufficient"),
            OfficeSupplyMovementTypes.Adjustment => quantity,
            _ => throw new BadRequestException("La cantidad debe ser mayor que cero.", "office_supply.invalid_quantity"),
        };

        db.OfficeSupplyMovements.Add(new OfficeSupplyMovement
        {
            OfficeSupplyId = supply.Id, Type = request.Type, Quantity = request.Type == OfficeSupplyMovementTypes.Adjustment ? quantity - current : quantity,
            Balance = balance, Area = request.Area?.Trim(), Notes = request.Notes?.Trim(), UserId = userId, CreatedAtUtc = clock.UtcNow,
            WarehouseId = stock?.WarehouseId,
        });

        if (stock is not null)
        {
            stock.Quantity = balance;
            stock.UpdatedAtUtc = clock.UtcNow;
        }

        supply.Quantity += balance - current;
        supply.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(supply.Id, cancellationToken, stock?.WarehouseId);
    }

    public async Task<IReadOnlyList<OfficeSupplyMovementResponse>> MovementsAsync(int id, CancellationToken cancellationToken) =>
        await db.OfficeSupplyMovements.AsNoTracking().Where(item => item.OfficeSupplyId == id).OrderByDescending(item => item.Id).Take(200)
            .Select(item => new OfficeSupplyMovementResponse(item.Id, item.Type, item.Quantity, item.Balance, item.Area, item.Notes, item.UserId, item.CreatedAtUtc, item.WarehouseId))
            .ToListAsync(cancellationToken);

    private async Task<OfficeSupplyResponse> GetAsync(int id, CancellationToken cancellationToken, int? warehouseId = null)
    {
        var supply = await db.OfficeSupplies.AsNoTracking().FirstAsync(item => item.Id == id, cancellationToken);
        var stocks = await db.OfficeSupplyStocks.AsNoTracking().Where(item => item.OfficeSupplyId == id).ToListAsync(cancellationToken);
        return ToResponse(supply, stocks, await WarehouseNamesAsync(stocks.Select(item => item.WarehouseId), cancellationToken), warehouseId);
    }

    private async Task<decimal> AssignedAsync(int supplyId, CancellationToken cancellationToken) =>
        await db.OfficeSupplyStocks.Where(item => item.OfficeSupplyId == supplyId)
            .SumAsync(item => (decimal?)(item.Quantity + item.QuantityInTransit), cancellationToken) ?? 0m;

    private async Task<Dictionary<int, string>> WarehouseNamesAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var list = ids.Distinct().ToList();
        return list.Count == 0
            ? []
            : await db.Warehouses.AsNoTracking().Where(item => list.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
    }

    private static OfficeSupplyResponse ToResponse(
        OfficeSupply item, IReadOnlyList<OfficeSupplyStock> stocks, IReadOnlyDictionary<int, string> names, int? warehouseId)
    {
        // Existencia general por sucursal; la de departamentos se consulta en su propia pantalla (Etapa 4).
        var rows = stocks.Where(stock => stock.DepartmentId == null).OrderBy(stock => names.GetValueOrDefault(stock.WarehouseId)).Select(stock => new OfficeSupplyStockResponse(
            stock.WarehouseId, names.GetValueOrDefault(stock.WarehouseId), stock.Quantity, stock.QuantityInTransit, stock.MinimumQuantity,
            stock.Location, item.IsActive && stock.Quantity <= stock.MinimumQuantity)).ToList();
        var unassigned = item.Quantity - stocks.Sum(stock => stock.Quantity + stock.QuantityInTransit);

        if (warehouseId is { } id)
        {
            var row = rows.FirstOrDefault(stock => stock.WarehouseId == id);
            var quantity = row?.Quantity ?? 0m;
            var minimum = row?.MinimumQuantity ?? item.MinimumQuantity;
            return new OfficeSupplyResponse(item.Id, item.Code, item.Name, item.Category, item.UnitOfMeasure, quantity, minimum,
                row?.Location ?? item.Location, item.IsActive, item.IsActive && quantity <= minimum, item.UpdatedAtUtc, unassigned, rows);
        }

        return new OfficeSupplyResponse(item.Id, item.Code, item.Name, item.Category, item.UnitOfMeasure, item.Quantity, item.MinimumQuantity,
            item.Location, item.IsActive, item.IsActive && item.Quantity <= item.MinimumQuantity, item.UpdatedAtUtc, unassigned, rows);
    }
}
