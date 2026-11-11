using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Único punto que modifica existencias (<see cref="WarehouseStock"/>) y deja su rastro en el kardex.
/// No guarda cambios: el llamador confirma todo en su transacción. La concurrencia sobre una misma
/// existencia la protege el RowVersion de WAREHOUSESTOCKS (DbUpdateConcurrencyException → 409).
/// <para>
/// Convención de <see cref="InventoryMovement.Quantity"/>: cambio con signo de la existencia física
/// (entradas positivas, salidas negativas). Las reservas y liberaciones no mueven existencia física
/// y registran la cantidad reservada/liberada en positivo.
/// </para>
/// </summary>
public sealed class InventoryPostingService(AppDbContext db)
{
    /// <summary>Existencia ya rastreada en este contexto o leída de la base (con tracking).</summary>
    public async Task<WarehouseStock?> FindStockAsync(int warehouseId, int materialId, CancellationToken cancellationToken)
        => db.WarehouseStocks.Local.FirstOrDefault(item => item.WarehouseId == warehouseId && item.MaterialId == materialId)
           ?? await db.WarehouseStocks.FirstOrDefaultAsync(
               item => item.WarehouseId == warehouseId && item.MaterialId == materialId, cancellationToken);

    public async Task<WarehouseStock> GetOrCreateStockAsync(int warehouseId, int materialId, decimal initialUnitCost, CancellationToken cancellationToken)
    {
        var stock = await FindStockAsync(warehouseId, materialId, cancellationToken);

        if (stock is not null)
        {
            return stock;
        }

        stock = new WarehouseStock
        {
            WarehouseId = warehouseId,
            MaterialId = materialId,
            AverageUnitCost = initialUnitCost,
            UpdatedAtUtc = DateTime.UtcNow
        };

        db.WarehouseStocks.Add(stock);
        return stock;
    }

    /// <summary>
    /// Material de una línea de compra o traspaso: por <paramref name="materialId"/> o, en líneas
    /// antiguas, por número de parte cuando es inequívoco.
    /// </summary>
    public async Task<Material> ResolveMaterialAsync(int? materialId, string partNumber, string lineLabel, CancellationToken cancellationToken)
    {
        if (materialId is { } id)
        {
            return await db.Materials.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                   ?? throw new BusinessRuleException($"El material de la {lineLabel} ya no existe en el catálogo.", "inventory.material_not_found");
        }

        var normalized = partNumber.Trim();
        var matches = string.IsNullOrEmpty(normalized)
            ? []
            : await db.Materials.AsNoTracking().Where(item => item.PartNumber == normalized).Take(2).ToListAsync(cancellationToken);

        return matches.Count == 1
            ? matches[0]
            : throw new BusinessRuleException(
                $"No se pudo identificar el material de la {lineLabel} (número de parte \"{normalized}\" " +
                (matches.Count == 0 ? "inexistente" : "repetido en el catálogo") + ").",
                "inventory.material_ambiguous");
    }

    /// <summary>Entrada física (recepción de compra, traspaso de llegada). Recalcula el costo promedio ponderado.</summary>
    public void Receive(WarehouseStock stock, decimal quantity, decimal unitCost, InventoryMovementType type, MovementReference reference)
    {
        EnsurePositive(quantity);

        var previous = stock.QuantityOnHand;
        var newOnHand = previous + quantity;

        stock.AverageUnitCost = newOnHand <= 0
            ? unitCost
            : Math.Round(((Math.Max(previous, 0m) * stock.AverageUnitCost) + (quantity * unitCost)) / newOnHand, 4);
        stock.QuantityOnHand = newOnHand;
        stock.UpdatedAtUtc = DateTime.UtcNow;

        AddMovement(stock, type, quantity, unitCost, previous, reference);
    }

    /// <summary>
    /// Salida física valuada al costo promedio vigente. Con <paramref name="fromReserved"/> la salida
    /// consume la reserva (entrega de una venta); sin él solo puede tomar existencia libre.
    /// </summary>
    public void Issue(WarehouseStock stock, decimal quantity, InventoryMovementType type, bool fromReserved, MovementReference reference)
    {
        EnsurePositive(quantity);

        if (fromReserved)
        {
            if (quantity > stock.QuantityReserved || quantity > stock.QuantityOnHand)
            {
                throw new BusinessRuleException(
                    $"La existencia del material {stock.MaterialId} en el almacén {stock.WarehouseId} no cubre la salida " +
                    $"de {quantity:0.###} (existencia {stock.QuantityOnHand:0.###}, reservado {stock.QuantityReserved:0.###}). " +
                    "Corrige el inventario antes de confirmar la entrega.",
                    "inventory.dispatch_insufficient_stock");
            }

            stock.QuantityReserved -= quantity;
        }
        else if (quantity > stock.AvailableQuantity)
        {
            throw new BusinessRuleException(
                $"Existencia libre insuficiente del material {stock.MaterialId} en el almacén {stock.WarehouseId}: " +
                $"disponible {stock.AvailableQuantity:0.###}, se requieren {quantity:0.###}.",
                "inventory.insufficient_stock");
        }

        var previous = stock.QuantityOnHand;
        stock.QuantityOnHand -= quantity;
        stock.UpdatedAtUtc = DateTime.UtcNow;

        AddMovement(stock, type, -quantity, stock.AverageUnitCost, previous, reference);
    }

    /// <summary>Aparta existencia libre (no cambia la existencia física).</summary>
    public void Reserve(WarehouseStock stock, decimal quantity, MovementReference reference)
    {
        EnsurePositive(quantity);

        if (quantity > stock.AvailableQuantity)
        {
            throw new ConflictException(
                $"Inventario insuficiente. Disponible: {stock.AvailableQuantity:0.###}.", "inventory.insufficient_stock");
        }

        stock.QuantityReserved += quantity;
        stock.UpdatedAtUtc = DateTime.UtcNow;

        AddMovement(stock, InventoryMovementType.SaleReservation, quantity, stock.AverageUnitCost, stock.QuantityOnHand, reference);
    }

    /// <summary>Libera una reserva (no cambia la existencia física).</summary>
    public void ReleaseReservation(WarehouseStock stock, decimal quantity, MovementReference reference)
    {
        EnsurePositive(quantity);

        var release = Math.Min(quantity, stock.QuantityReserved);

        if (release <= 0)
        {
            return;
        }

        stock.QuantityReserved -= release;
        stock.UpdatedAtUtc = DateTime.UtcNow;

        AddMovement(stock, InventoryMovementType.ReservationRelease, release, stock.AverageUnitCost, stock.QuantityOnHand, reference);
    }

    private void AddMovement(
        WarehouseStock stock,
        InventoryMovementType type,
        decimal signedQuantity,
        decimal unitCost,
        decimal previousBalance,
        MovementReference reference)
    {
        db.InventoryMovements.Add(new InventoryMovement
        {
            WarehouseId = stock.WarehouseId,
            MaterialId = stock.MaterialId,
            MovementType = type,
            Quantity = signedQuantity,
            UnitCost = unitCost,
            PreviousBalance = previousBalance,
            NewBalance = stock.QuantityOnHand,
            ReferenceType = reference.Type,
            ReferenceId = reference.Id,
            UserId = reference.UserId,
            Notes = Truncate(reference.Notes, 500),
            CreatedAtUtc = DateTime.UtcNow
        });
    }

    private static void EnsurePositive(decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new BadRequestException("La cantidad del movimiento debe ser mayor a cero.", "inventory.invalid_quantity");
        }
    }

    private static string? Truncate(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length <= max ? value : value[..max];
}

/// <summary>Documento que origina un movimiento de kardex.</summary>
public sealed record MovementReference(string Type, string Id, string UserId, string? Notes)
{
    public const string DeliveryOrderType = "DeliveryOrder";
    public const string PurchaseOrderType = "PurchaseOrder";
    public const string WarehouseTransferType = "WarehouseTransfer";

    public static MovementReference ForOrder(int orderId, string userId, string? notes) =>
        new(DeliveryOrderType, orderId.ToString(), userId, notes);

    public static MovementReference ForPurchase(int purchaseOrderId, string userId, string? notes) =>
        new(PurchaseOrderType, purchaseOrderId.ToString(), userId, notes);

    public static MovementReference ForTransfer(int transferId, string userId, string? notes) =>
        new(WarehouseTransferType, transferId.ToString(), userId, notes);
}
