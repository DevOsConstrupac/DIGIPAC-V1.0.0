namespace Digipac.Models;

public enum PurchaseOrderStatus
{
    Draft = 1,
    PendingApproval = 2,
    Approved = 3,
    PartiallyReceived = 4,
    Received = 5,
    Cancelled = 6
}

public sealed class PurchaseOrder
{
    public int Id { get; set; }

    public string Folio { get; set; } = string.Empty;

    public int? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    public string? Notes { get; set; }

    public string? RequestFolio { get; set; }

    public string? ConvertedByUserId { get; set; }

    public DateTime? ConvertedAtUtc { get; set; }

    public string? CancelledByUserId { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public string? CancellationReason { get; set; }

    public int DestinationWarehouseId { get; set; }

    public PurchaseOrderStatus Status { get; set; }

    public string CreatedByUserId { get; set; } = string.Empty;

    public string? ApprovedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ApprovedAtUtc { get; set; }

    public decimal TotalAmount { get; set; }

    public int? DeliveryOrderId { get; set; }

    /// <summary>Moneda de los costos de la orden (MXN o USD). TotalAmount y UnitCost están en esta moneda.</summary>
    public string Currency { get; set; } = Currencies.Mxn;

    /// <summary>Tipo de cambio estimado al emitir la orden (1 en MXN). La recepción registra el suyo.</summary>
    public decimal ExchangeRate { get; set; } = 1m;

    public List<PurchaseOrderLine> Lines { get; set; } = [];

    public List<PurchaseReceipt> Receipts { get; set; } = [];
}
