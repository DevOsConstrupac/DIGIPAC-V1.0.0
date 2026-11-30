using Digipac.Models;
using Digipac.Services;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Data;

/// <summary>
/// Etapa 2 (migración 008): mantiene el apartado físico alineado con el kárdex en cada guardado. Para cada
/// pedido × almacén × material tocado por un movimiento de reserva, liberación o salida, la cantidad de los apartados
/// abiertos debe ser igual a la reserva pendiente:
/// <list type="bullet">
/// <item>Si la reserva crece → se abre (o crece) un apartado «Por apartar».</item>
/// <item>Si baja por entrega → se cierran como «Entregado», primero los verificados.</item>
/// <item>Si baja por traspaso (hay salida TransferOut del mismo material y almacén) → «Traspasado».</item>
/// <item>Si baja por cancelación, devolución o ajuste → «Liberado», primero los que aún no se apartaban.</item>
/// </list>
/// Un cierre parcial divide el apartado: la parte cerrada queda como registro propio y la abierta conserva su estatus.
/// </summary>
internal static class MaterialHoldSynchronizer
{
    private static readonly InventoryMovementType[] LedgerTypes =
    [
        InventoryMovementType.SaleReservation,
        InventoryMovementType.ReservationRelease,
        InventoryMovementType.SaleDispatch,
    ];

    private static readonly WarehouseTransferStatus[] ActiveTransfer =
    [
        WarehouseTransferStatus.Requested,
        WarehouseTransferStatus.Approved,
        WarehouseTransferStatus.InTransit,
    ];

    private sealed record LedgerRow(string ReferenceId, int WarehouseId, int MaterialId, InventoryMovementType Type, decimal Quantity);

    public static async Task SyncAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var added = db.ChangeTracker.Entries<InventoryMovement>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .ToList();
        if (added.Count == 0) return;

        var ledger = added
            .Where(item => item.ReferenceType == MovementReference.DeliveryOrderType && LedgerTypes.Contains(item.MovementType) &&
                           int.TryParse(item.ReferenceId, out _))
            .ToList();
        if (ledger.Count == 0) return;

        var orderIds = ledger.Select(item => int.Parse(item.ReferenceId!)).Distinct().ToList();
        var references = orderIds.Select(id => id.ToString()).ToList();

        var persisted = await db.InventoryMovements.AsNoTracking()
            .Where(item => item.ReferenceType == MovementReference.DeliveryOrderType && references.Contains(item.ReferenceId!) &&
                           (item.MovementType == InventoryMovementType.SaleReservation ||
                            item.MovementType == InventoryMovementType.ReservationRelease ||
                            item.MovementType == InventoryMovementType.SaleDispatch))
            .Select(item => new LedgerRow(item.ReferenceId!, item.WarehouseId, item.MaterialId, item.MovementType, item.Quantity))
            .ToListAsync(cancellationToken);

        await db.MaterialHolds.Where(item => orderIds.Contains(item.DeliveryOrderId) && item.ClosedAtUtc == null).LoadAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var transferOuts = added.Where(item => item.MovementType == InventoryMovementType.TransferOut).ToList();
        var keys = ledger.Select(item => (OrderId: int.Parse(item.ReferenceId!), item.WarehouseId, item.MaterialId)).Distinct().ToList();

        foreach (var key in keys)
        {
            var reference = key.OrderId.ToString();
            var keyMovements = ledger
                .Where(item => item.ReferenceId == reference && item.WarehouseId == key.WarehouseId && item.MaterialId == key.MaterialId)
                .ToList();
            var rows = persisted
                .Where(item => item.ReferenceId == reference && item.WarehouseId == key.WarehouseId && item.MaterialId == key.MaterialId)
                .Select(item => (item.Type, item.Quantity))
                .Concat(keyMovements.Select(item => (Type: item.MovementType, item.Quantity)));
            var pending = Math.Max(0m, rows.Sum(row =>
                row.Type == InventoryMovementType.SaleReservation ? Math.Abs(row.Quantity) : -Math.Abs(row.Quantity)));

            var open = db.MaterialHolds.Local
                .Where(item => item.IsOpen && item.DeliveryOrderId == key.OrderId && item.WarehouseId == key.WarehouseId &&
                               item.MaterialId == key.MaterialId)
                .ToList();
            var openQuantity = open.Sum(item => item.Quantity);
            var userId = keyMovements[0].UserId;

            if (pending > openQuantity)
            {
                await OpenAsync(db, key, pending - openQuantity, open, userId, now, cancellationToken);
            }
            else if (pending < openQuantity)
            {
                var dispatched = keyMovements.Where(item => item.MovementType == InventoryMovementType.SaleDispatch)
                    .Sum(item => Math.Abs(item.Quantity));
                var transferred = transferOuts.Any(item => item.WarehouseId == key.WarehouseId && item.MaterialId == key.MaterialId);

                var reduce = openQuantity - pending;
                var delivered = Math.Min(reduce, dispatched);

                // Salen primero los verificados; se liberan primero los que aún no se separaban.
                reduce -= Close(db, open.OrderByDescending(item => item.Status).ThenBy(item => item.Id), delivered,
                    MaterialHoldStatus.Delivered, userId, now, "Salida por entrega del pedido");
                Close(db, open.Where(item => item.IsOpen).OrderBy(item => item.Status).ThenByDescending(item => item.Id), reduce,
                    transferred ? MaterialHoldStatus.Transferred : MaterialHoldStatus.Released, userId, now,
                    transferred ? "Salida por traspaso a otro almacén" : "Reserva liberada");
            }
        }
    }

    private static async Task OpenAsync(
        AppDbContext db, (int OrderId, int WarehouseId, int MaterialId) key, decimal quantity, IReadOnlyList<MaterialHold> open,
        string userId, DateTime now, CancellationToken cancellationToken)
    {
        var transfer = await ActiveTransferAsync(db, key.OrderId, key.WarehouseId, cancellationToken);
        var source = transfer is null ? MaterialHoldSources.Sale : MaterialHoldSources.Transfer;

        var pending = open.FirstOrDefault(item => item.Status == MaterialHoldStatus.Pending && item.Source == source &&
                                                  (transfer is null || item.WarehouseTransferId == transfer.Id ||
                                                   ReferenceEquals(item.WarehouseTransfer, transfer)));
        if (pending is not null)
        {
            pending.Events.Add(Event(pending, MaterialHoldStatus.Pending, quantity, userId, now, "Aumenta la reserva"));
            pending.Quantity += quantity;
            pending.UpdatedAtUtc = now;
            return;
        }

        var hold = new MaterialHold
        {
            WarehouseId = key.WarehouseId,
            MaterialId = key.MaterialId,
            DeliveryOrderId = key.OrderId,
            Source = source,
            Quantity = quantity,
            Status = MaterialHoldStatus.Pending,
            DocumentFolio = await OrderFolioAsync(db, key.OrderId, cancellationToken),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        if (transfer is not null)
        {
            // Navegación: si el traspaso se crea en este mismo guardado, EF fija la llave al insertarlo.
            if (transfer.Id == 0) hold.WarehouseTransfer = transfer;
            else hold.WarehouseTransferId = transfer.Id;
        }

        hold.Events.Add(new MaterialHoldEvent
        {
            FromStatus = null, ToStatus = MaterialHoldStatus.Pending, Quantity = quantity, UserId = userId, CreatedAtUtc = now,
            Notes = source == MaterialHoldSources.Transfer ? "Reserva para traspaso: separar en el almacén origen" : "Reserva de venta: separar en almacén",
        });
        db.MaterialHolds.Add(hold);
    }

    /// <summary>Cierra <paramref name="amount"/> de los apartados en el orden dado; devuelve lo que alcanzó a cerrar.</summary>
    private static decimal Close(
        AppDbContext db, IEnumerable<MaterialHold> holds, decimal amount, MaterialHoldStatus closeStatus, string userId, DateTime now, string notes)
    {
        var remaining = amount;
        foreach (var hold in holds.ToList())
        {
            if (remaining <= 0) break;
            if (!hold.IsOpen || hold.Quantity <= 0) continue;

            if (remaining >= hold.Quantity)
            {
                remaining -= hold.Quantity;
                hold.Events.Add(Event(hold, closeStatus, hold.Quantity, userId, now, notes));
                hold.Status = closeStatus;
                hold.ClosedAtUtc = now;
                hold.UpdatedAtUtc = now;
                continue;
            }

            // Cierre parcial: la parte que sale queda como apartado cerrado propio.
            var part = new MaterialHold
            {
                WarehouseId = hold.WarehouseId, MaterialId = hold.MaterialId, DeliveryOrderId = hold.DeliveryOrderId,
                Source = hold.Source, WarehouseTransferId = hold.WarehouseTransferId, WarehouseTransfer = hold.WarehouseTransfer,
                Quantity = remaining, Status = closeStatus, Location = hold.Location, ResponsibleUserId = hold.ResponsibleUserId,
                DocumentFolio = hold.DocumentFolio, FolioPrefix = hold.FolioPrefix,
                Notes = hold.Id == 0 ? "Parte de un apartado del mismo pedido" : $"Parte de {hold.Folio}",
                CreatedAtUtc = now, UpdatedAtUtc = now, HeldAtUtc = hold.HeldAtUtc, ReadyAtUtc = hold.ReadyAtUtc,
                VerifiedAtUtc = hold.VerifiedAtUtc, ClosedAtUtc = now,
            };
            part.Events.Add(new MaterialHoldEvent
            {
                FromStatus = hold.Status, ToStatus = closeStatus, Quantity = remaining, Location = hold.Location, UserId = userId,
                CreatedAtUtc = now, Notes = $"{notes} (cierre parcial)",
            });
            db.MaterialHolds.Add(part);

            hold.Quantity -= remaining;
            hold.UpdatedAtUtc = now;
            hold.Events.Add(Event(hold, hold.Status, -remaining, userId, now, $"{notes}: salen {remaining:0.###}, quedan {hold.Quantity:0.###}"));
            remaining = 0;
        }

        return amount - remaining;
    }

    private static MaterialHoldEvent Event(MaterialHold hold, MaterialHoldStatus to, decimal quantity, string userId, DateTime now, string notes) => new()
    {
        FromStatus = hold.Status, ToStatus = to, Quantity = quantity, Location = hold.Location, UserId = userId, CreatedAtUtc = now, Notes = notes,
    };

    private static async Task<WarehouseTransfer?> ActiveTransferAsync(AppDbContext db, int orderId, int sourceWarehouseId, CancellationToken cancellationToken)
    {
        var local = db.WarehouseTransfers.Local.FirstOrDefault(item =>
            item.DeliveryOrderId == orderId && item.SourceWarehouseId == sourceWarehouseId && ActiveTransfer.Contains(item.Status));
        if (local is not null) return local;

        return await db.WarehouseTransfers
            .Where(item => item.DeliveryOrderId == orderId && item.SourceWarehouseId == sourceWarehouseId && ActiveTransfer.Contains(item.Status))
            .OrderByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static async Task<string?> OrderFolioAsync(AppDbContext db, int orderId, CancellationToken cancellationToken)
    {
        var folio = db.DeliveryOrders.Local.FirstOrDefault(item => item.Id == orderId)?.ExternalFolio
                    ?? await db.DeliveryOrders.AsNoTracking().Where(item => item.Id == orderId)
                        .Select(item => item.ExternalFolio).FirstOrDefaultAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(folio) || folio.StartsWith("TMP-", StringComparison.Ordinal)) return null;
        var core = Folios.SaleCore(folio);
        return core.Length <= 100 ? core : core[..100];
    }
}
