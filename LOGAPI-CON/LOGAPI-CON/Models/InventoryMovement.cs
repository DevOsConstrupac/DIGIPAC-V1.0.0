namespace LOGAPI_CON.Models;

public enum InventoryMovementType
{
    PurchaseReceipt = 1,
    SaleReservation = 2,
    SaleDispatch = 3,
    TransferOut = 4,
    TransferIn = 5,
    AdjustmentIncrease = 6,
    AdjustmentDecrease = 7,
    Return = 8,
    /// <summary>Liberación de una reserva de venta (pedido cancelado).</summary>
    ReservationRelease = 9
}

/// <summary>
/// Movimiento inmutable del kardex de inventario.
/// </summary>
public sealed class InventoryMovement
{
    public long Id { get; set; }
    public int WarehouseId { get; set; }
    public int MaterialId { get; set; }
    public InventoryMovementType MovementType { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal PreviousBalance { get; set; }
    public decimal NewBalance { get; set; }
    public string? ReferenceType { get; set; }
    public string? ReferenceId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
