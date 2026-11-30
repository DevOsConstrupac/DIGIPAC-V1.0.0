using Digipac.Models;
using Digipac.Services;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Data;

/// <summary>
/// Trazabilidad para auditoría (migración 007), aplicada en cada guardado sin depender de cada servicio:
/// <list type="bullet">
/// <item>Almacén nuevo sin prefijo → se le asigna uno libre derivado de la clave.</item>
/// <item>Cotización, devolución y carga nuevas → congelan el prefijo de su almacén.</item>
/// <item>Movimiento de kárdex nuevo → congela el prefijo del almacén y el folio del documento que lo originó.</item>
/// </list>
/// Nunca toca registros existentes: un cambio de prefijo no reescribe folios ya emitidos.
/// </summary>
internal static class TraceabilityStamper
{
    private const string TemporaryFolio = "TMP-";

    public static async Task StampAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var tracker = db.ChangeTracker;
        if (!tracker.HasChanges()) return;

        var added = tracker.Entries().Where(entry => entry.State == EntityState.Added).Select(entry => entry.Entity).ToList();
        if (added.Count == 0) return;

        await StampWarehousesAsync(db, added.OfType<Warehouse>().Where(item => item.FolioPrefix is null).ToList(), cancellationToken);

        var quotes = added.OfType<Quote>().Where(item => item.FolioPrefix is null).ToList();
        var returns = added.OfType<SalesReturn>().Where(item => item.FolioPrefix is null).ToList();
        var loads = added.OfType<Load>().Where(item => item.FolioPrefix is null && item.OriginWarehouseId is not null).ToList();
        var movements = added.OfType<InventoryMovement>().ToList();
        var holds = added.OfType<MaterialHold>().Where(item => item.FolioPrefix is null).ToList();
        var findings = added.OfType<InventoryFinding>().Where(item => item.FolioPrefix is null).ToList();
        var supplyRequests = added.OfType<OfficeSupplyRequest>().Where(item => item.FolioPrefix is null).ToList();
        var audits = added.OfType<InventoryAuditOrder>().Where(item => item.FolioPrefix is null).ToList();
        var consolidations = added.OfType<Consolidation>().Where(item => item.FolioPrefix is null && item.WarehouseId is not null).ToList();
        var extraordinary = added.OfType<ExtraordinaryRoute>().Where(item => item.FolioPrefix is null && item.WarehouseId is not null).ToList();
        var incidents = added.OfType<LogisticsIncident>().Where(item => item.FolioPrefix is null && item.WarehouseId is not null).ToList();

        var warehouseIds = quotes.Select(item => item.WarehouseId)
            .Concat(returns.Select(item => item.WarehouseId))
            .Concat(loads.Select(item => item.OriginWarehouseId!.Value))
            .Concat(holds.Select(item => item.WarehouseId))
            .Concat(findings.Select(item => item.WarehouseId))
            .Concat(supplyRequests.Select(item => item.WarehouseId))
            .Concat(audits.Select(item => item.WarehouseId))
            .Concat(consolidations.Select(item => item.WarehouseId!.Value))
            .Concat(extraordinary.Select(item => item.WarehouseId!.Value))
            .Concat(incidents.Select(item => item.WarehouseId!.Value))
            .Concat(movements.Where(item => item.WarehousePrefix is null).Select(item => item.WarehouseId))
            .Distinct().ToList();

        if (warehouseIds.Count > 0)
        {
            var prefixes = await PrefixesAsync(db, warehouseIds, cancellationToken);
            foreach (var quote in quotes) quote.FolioPrefix = prefixes.GetValueOrDefault(quote.WarehouseId);
            foreach (var item in returns) item.FolioPrefix = prefixes.GetValueOrDefault(item.WarehouseId);
            foreach (var load in loads) load.FolioPrefix = prefixes.GetValueOrDefault(load.OriginWarehouseId!.Value);
            foreach (var hold in holds) hold.FolioPrefix = prefixes.GetValueOrDefault(hold.WarehouseId);
            foreach (var finding in findings) finding.FolioPrefix = prefixes.GetValueOrDefault(finding.WarehouseId);
            foreach (var request in supplyRequests) request.FolioPrefix = prefixes.GetValueOrDefault(request.WarehouseId);
            foreach (var audit in audits) audit.FolioPrefix = prefixes.GetValueOrDefault(audit.WarehouseId);
            foreach (var item in consolidations) item.FolioPrefix = prefixes.GetValueOrDefault(item.WarehouseId!.Value);
            foreach (var item in extraordinary) item.FolioPrefix = prefixes.GetValueOrDefault(item.WarehouseId!.Value);
            foreach (var item in incidents) item.FolioPrefix = prefixes.GetValueOrDefault(item.WarehouseId!.Value);
            foreach (var movement in movements.Where(item => item.WarehousePrefix is null))
                movement.WarehousePrefix = prefixes.GetValueOrDefault(movement.WarehouseId);
        }

        await StampDocumentFoliosAsync(db, movements.Where(item => item.DocumentFolio is null && item.ReferenceId is not null).ToList(), cancellationToken);
    }

    private static async Task StampWarehousesAsync(AppDbContext db, IReadOnlyList<Warehouse> pending, CancellationToken cancellationToken)
    {
        if (pending.Count == 0) return;

        var taken = (await db.Warehouses.AsNoTracking().Where(item => item.FolioPrefix != null)
                .Select(item => item.FolioPrefix!).ToListAsync(cancellationToken))
            .Concat(db.Warehouses.Local.Where(item => item.FolioPrefix != null).Select(item => item.FolioPrefix!))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var warehouse in pending)
        {
            var prefix = Folios.Candidates(warehouse.Code).FirstOrDefault(candidate => !taken.Contains(candidate));
            if (prefix is null) continue; // Sin candidato libre: queda sin prefijo y los folios usan el formato histórico.
            warehouse.FolioPrefix = prefix;
            taken.Add(prefix);
        }
    }

    private static async Task<Dictionary<int, string?>> PrefixesAsync(AppDbContext db, IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        var result = db.Warehouses.Local.Where(item => ids.Contains(item.Id)).ToDictionary(item => item.Id, item => item.FolioPrefix);
        var missing = ids.Where(id => !result.ContainsKey(id)).ToList();

        if (missing.Count > 0)
        {
            foreach (var row in await db.Warehouses.AsNoTracking().Where(item => missing.Contains(item.Id))
                         .Select(item => new { item.Id, item.FolioPrefix }).ToListAsync(cancellationToken))
            {
                result[row.Id] = row.FolioPrefix;
            }
        }

        return result;
    }

    private static async Task StampDocumentFoliosAsync(AppDbContext db, IReadOnlyList<InventoryMovement> movements, CancellationToken cancellationToken)
    {
        if (movements.Count == 0) return;

        foreach (var group in movements.GroupBy(item => item.ReferenceType))
        {
            var ids = group.Select(item => int.TryParse(item.ReferenceId, out var id) ? id : (int?)null)
                .Where(id => id is not null).Select(id => id!.Value).Distinct().ToList();
            if (ids.Count == 0) continue;

            var folios = group.Key switch
            {
                MovementReference.DeliveryOrderType => await FoliosAsync(
                    db.DeliveryOrders.Local.Where(item => ids.Contains(item.Id)).Select(item => (item.Id, item.ExternalFolio)),
                    missing => db.DeliveryOrders.AsNoTracking().Where(item => missing.Contains(item.Id))
                        .Select(item => new FolioRow(item.Id, item.ExternalFolio)), ids, cancellationToken),
                MovementReference.PurchaseOrderType => await FoliosAsync(
                    db.PurchaseOrders.Local.Where(item => ids.Contains(item.Id)).Select(item => (item.Id, (string?)item.Folio)),
                    missing => db.PurchaseOrders.AsNoTracking().Where(item => missing.Contains(item.Id))
                        .Select(item => new FolioRow(item.Id, item.Folio)), ids, cancellationToken),
                MovementReference.WarehouseTransferType => await FoliosAsync(
                    db.WarehouseTransfers.Local.Where(item => ids.Contains(item.Id)).Select(item => (item.Id, (string?)item.Folio)),
                    missing => db.WarehouseTransfers.AsNoTracking().Where(item => missing.Contains(item.Id))
                        .Select(item => new FolioRow(item.Id, item.Folio)), ids, cancellationToken),
                MovementReference.InventoryAuditType => await AuditFoliosAsync(db, ids, cancellationToken),
                _ => null,
            };

            if (folios is null) continue;

            foreach (var movement in group)
            {
                if (int.TryParse(movement.ReferenceId, out var id) && folios.TryGetValue(id, out var folio) &&
                    !string.IsNullOrWhiteSpace(folio) && !folio.StartsWith(TemporaryFolio, StringComparison.Ordinal))
                {
                    var document = group.Key == MovementReference.DeliveryOrderType ? Folios.SaleCore(folio) : folio;
                    movement.DocumentFolio = document.Length <= 100 ? document : document[..100];
                }
            }
        }
    }

    private static async Task<Dictionary<int, string?>> FoliosAsync(
        IEnumerable<(int Id, string? Folio)> local,
        Func<List<int>, IQueryable<FolioRow>> query,
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, string?>();
        foreach (var (id, folio) in local) result[id] = folio;

        var missing = ids.Where(id => !result.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            foreach (var row in await query(missing).ToListAsync(cancellationToken)) result[row.Id] = row.Folio;
        }

        return result;
    }

    /// <summary>El folio de la auditoría se deriva del prefijo congelado y el Id (no es columna).</summary>
    private static async Task<Dictionary<int, string?>> AuditFoliosAsync(AppDbContext db, IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        var result = db.InventoryAuditOrders.Local.Where(item => ids.Contains(item.Id)).ToDictionary(item => item.Id, item => (string?)item.Folio);
        var missing = ids.Where(id => !result.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            foreach (var row in await db.InventoryAuditOrders.AsNoTracking().Where(item => missing.Contains(item.Id))
                         .Select(item => new { item.Id, item.FolioPrefix }).ToListAsync(cancellationToken))
            {
                result[row.Id] = Folios.Build(row.FolioPrefix, FolioTypes.Audit, row.Id);
            }
        }

        return result;
    }

    private sealed record FolioRow(int Id, string? Folio);
}
