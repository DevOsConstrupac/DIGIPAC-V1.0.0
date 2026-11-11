using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>Cantidad que sigue reservada para un pedido en un almacén.</summary>
public sealed record ReservationBalance(int WarehouseId, int MaterialId, decimal Pending);

/// <summary>
/// Ciclo de la reserva de inventario de un pedido de venta. Una reserva se identifica por los
/// movimientos de kardex con ReferenceType = "DeliveryOrder" y ReferenceId = Id del pedido:
/// <list type="bullet">
/// <item>SaleReservation (+): se aparta existencia (venta, traspaso o compra recibidos).</item>
/// <item>ReservationRelease (+): se libera (pedido cancelado o reserva trasladada a otro almacén).</item>
/// <item>SaleDispatch (−): sale físicamente del almacén al entregarse.</item>
/// </list>
/// Pendiente = reservado − liberado − despachado. Todas las operaciones son idempotentes y
/// consideran también los movimientos aún no guardados del contexto. Ninguna guarda cambios.
/// </summary>
public sealed class SalesReservationService(AppDbContext db, InventoryPostingService posting)
{
    public const string ReferenceType = MovementReference.DeliveryOrderType;

    private static readonly InventoryMovementType[] LedgerTypes =
    [
        InventoryMovementType.SaleReservation,
        InventoryMovementType.ReservationRelease,
        InventoryMovementType.SaleDispatch
    ];

    public async Task<IReadOnlyList<ReservationBalance>> GetPendingAsync(int orderId, CancellationToken cancellationToken)
    {
        var reference = orderId.ToString();

        var persisted = await db.InventoryMovements.AsNoTracking()
            .Where(item => item.ReferenceType == ReferenceType && item.ReferenceId == reference &&
                           (item.MovementType == InventoryMovementType.SaleReservation ||
                            item.MovementType == InventoryMovementType.ReservationRelease ||
                            item.MovementType == InventoryMovementType.SaleDispatch))
            .Select(item => new LedgerRow(item.WarehouseId, item.MaterialId, item.MovementType, item.Quantity))
            .ToListAsync(cancellationToken);

        var unsaved = db.ChangeTracker.Entries<InventoryMovement>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .Where(item => item.ReferenceType == ReferenceType && item.ReferenceId == reference && LedgerTypes.Contains(item.MovementType))
            .Select(item => new LedgerRow(item.WarehouseId, item.MaterialId, item.MovementType, item.Quantity));

        return persisted.Concat(unsaved)
            .GroupBy(row => new { row.WarehouseId, row.MaterialId })
            .Select(group => new ReservationBalance(
                group.Key.WarehouseId,
                group.Key.MaterialId,
                group.Sum(row => row.Type == InventoryMovementType.SaleReservation ? Math.Abs(row.Quantity) : -Math.Abs(row.Quantity))))
            .Where(balance => balance.Pending > 0)
            .ToList();
    }

    /// <summary>Aparta existencia libre para el pedido.</summary>
    public void Reserve(WarehouseStock stock, decimal quantity, int orderId, string userId, string notes) =>
        posting.Reserve(stock, quantity, MovementReference.ForOrder(orderId, userId, notes));

    /// <summary>Libera todo lo que siga reservado para el pedido (pedido cancelado).</summary>
    public async Task ReleaseForOrderAsync(int orderId, string userId, string reason, CancellationToken cancellationToken)
    {
        foreach (var balance in await GetPendingAsync(orderId, cancellationToken))
        {
            var stock = await posting.FindStockAsync(balance.WarehouseId, balance.MaterialId, cancellationToken);

            if (stock is not null)
            {
                posting.ReleaseReservation(stock, balance.Pending, MovementReference.ForOrder(orderId, userId, reason));
            }
        }
    }

    /// <summary>
    /// Registra la salida física (SaleDispatch) de lo reservado para el pedido.
    /// <paramref name="fraction"/> = 1 despacha todo lo pendiente (entrega completa); un valor menor
    /// despacha esa proporción de lo pendiente en cada almacén (entrega parcial por peso).
    /// </summary>
    public async Task DispatchForOrderAsync(int orderId, decimal fraction, string userId, string notes, CancellationToken cancellationToken)
    {
        if (fraction <= 0)
        {
            return;
        }

        foreach (var balance in await GetPendingAsync(orderId, cancellationToken))
        {
            var quantity = fraction >= 1
                ? balance.Pending
                : Math.Min(balance.Pending, Math.Round(balance.Pending * fraction, 3, MidpointRounding.AwayFromZero));

            if (quantity <= 0)
            {
                continue;
            }

            var stock = await posting.FindStockAsync(balance.WarehouseId, balance.MaterialId, cancellationToken)
                ?? throw new BusinessRuleException(
                    $"No existe el registro de existencia del material {balance.MaterialId} en el almacén {balance.WarehouseId} " +
                    "para descontar la entrega. Revisa el inventario.",
                    "inventory.stock_not_found");

            posting.Issue(stock, quantity, InventoryMovementType.SaleDispatch, fromReserved: true,
                MovementReference.ForOrder(orderId, userId, notes));
        }
    }

    private sealed record LedgerRow(int WarehouseId, int MaterialId, InventoryMovementType Type, decimal Quantity);
}
