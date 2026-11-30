namespace Digipac.Models;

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
    ReservationRelease = 9,

    /// <summary>Destino: entra «en tránsito» lo despachado (no cambia la existencia física).</summary>
    TransferInTransit = 10,

    /// <summary>Destino: se cierra el tránsito al confirmar la entrada (no cambia la existencia física).</summary>
    TransferInTransitClose = 11,

    /// <summary>Salida por devolución a proveedor (DEVOLUCIONESPROVEEDOR), al costo de la recepción.</summary>
    SupplierReturn = 12
}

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

    /// <summary>Prefijo del almacén al momento del movimiento (se congela: un cambio de prefijo no reescribe el kárdex).</summary>
    public string? WarehousePrefix { get; set; }

    /// <summary>Folio del documento que originó el movimiento (venta, compra, traspaso…), para auditoría.</summary>
    public string? DocumentFolio { get; set; }

    /// <summary>Folio propio del movimiento: MER-MOV-000981 (no se guarda, se deriva del Id).</summary>
    public string Folio => Digipac.Services.Folios.Build(WarehousePrefix, Digipac.Services.FolioTypes.Movement, Id);
}
