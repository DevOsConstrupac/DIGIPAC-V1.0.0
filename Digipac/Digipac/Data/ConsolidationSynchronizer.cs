using Digipac.Errors;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Data;

/// <summary>
/// Antes de cada SaveChanges mantiene los consolidados alineados con las cargas, sin importar quién arme la carga
/// (asignación manual o planeador automático):
/// <list type="bullet">
/// <item>al subir un pedido consolidado a una carga, el consolidado completo debe ir en esa misma carga y queda enlazado;</item>
/// <item>si todos sus pedidos salen de la carga antes de despachar, el consolidado se desenlaza y vuelve a quedar abierto.</item>
/// </list>
/// </summary>
public static class ConsolidationSynchronizer
{
    public static async Task SyncAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var entries = db.ChangeTracker.Entries<LoadOrder>().Where(entry => entry.State is EntityState.Added or EntityState.Deleted).ToList();
        if (entries.Count == 0) return;

        var orderIds = entries.Select(entry => entry.Entity.OrderId).Distinct().ToList();
        var consolidations = await db.Consolidations
            .Include(item => item.Orders)
            .Where(item => item.Status == ConsolidationStatus.Open &&
                           item.Orders.Any(member => member.RemovedAtUtc == null && orderIds.Contains(member.OrderId)))
            .ToListAsync(cancellationToken);
        if (consolidations.Count == 0) return;

        var memberOrderIds = consolidations.SelectMany(item => item.Orders).Where(member => member.RemovedAtUtc == null)
            .Select(member => member.OrderId).Distinct().ToList();
        var routable = (await db.DeliveryOrders.AsNoTracking()
                .Where(order => memberOrderIds.Contains(order.Id) && order.Status == OrderStatus.PendingRouting)
                .Select(order => order.Id).ToListAsync(cancellationToken)).ToHashSet();
        var deleted = entries.Where(entry => entry.State == EntityState.Deleted).Select(entry => entry.Entity).ToList();

        foreach (var consolidation in consolidations)
        {
            var memberIds = consolidation.Orders.Where(member => member.RemovedAtUtc == null).Select(member => member.OrderId).ToHashSet();

            foreach (var group in entries.Where(entry => entry.State == EntityState.Added && memberIds.Contains(entry.Entity.OrderId))
                         .GroupBy(entry => LoadOf(db, entry.Entity)))
            {
                var load = group.Key;
                var onLoad = load?.Orders.Select(item => item.OrderId).ToHashSet()
                             ?? group.Select(entry => entry.Entity.OrderId).ToHashSet();
                // Solo se exigen los pedidos que hoy se pueden rutear; un pedido cancelado no detiene al resto.
                var missing = memberIds.Where(id => routable.Contains(id) && !onLoad.Contains(id)).Order().ToList();
                if (missing.Count > 0)
                {
                    throw new BusinessRuleException(
                        $"El consolidado {consolidation.Folio} debe ir completo en la misma carga: faltan los pedidos " +
                        $"{string.Join(", ", missing.Select(id => $"#{id}"))}. Agrégalos o sácalos antes del consolidado.",
                        "consolidation.incomplete_load");
                }

                if (load is not null) consolidation.Load = load;
                else consolidation.LoadId = group.First().Entity.LoadId;
            }

            // Si todos sus pedidos salieron de la carga (replaneación, carga cancelada), el consolidado vuelve a quedar abierto.
            if (consolidation.LoadId is { } linked && deleted.Any(item => item.LoadId == linked && memberIds.Contains(item.OrderId)))
            {
                var leaving = deleted.Where(item => item.LoadId == linked).Select(item => item.OrderId).ToHashSet();
                var stillOnLoad = await db.LoadOrders.AsNoTracking()
                    .Where(item => item.LoadId == linked && memberIds.Contains(item.OrderId))
                    .Select(item => item.OrderId).ToListAsync(cancellationToken);
                if (stillOnLoad.All(leaving.Contains))
                {
                    consolidation.Load = null;
                    consolidation.LoadId = null;
                }
            }
        }
    }

    private static Load? LoadOf(AppDbContext db, LoadOrder item) =>
        db.Entry(item).Reference(x => x.Load).CurrentValue
        ?? db.Loads.Local.FirstOrDefault(load => load.Orders.Contains(item) || (item.LoadId != 0 && load.Id == item.LoadId));
}
