using Digipac.Data;
using Digipac.Errors;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public sealed record ReservationBalance(int WarehouseId, int MaterialId, decimal Pending);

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

    public void Reserve(WarehouseStock stock, decimal quantity, int orderId, string userId, string notes) =>
        posting.Reserve(stock, quantity, MovementReference.ForOrder(orderId, userId, notes));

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
