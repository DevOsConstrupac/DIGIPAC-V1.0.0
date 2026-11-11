namespace LOGAPI_CON.Models;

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

    /// <summary>
    /// Proveedor. Una solicitud (Draft) puede nacer sin él; es obligatorio para convertirla en orden de compra.
    /// </summary>
    public int? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    /// <summary>Justificación o comentarios de la solicitud.</summary>
    public string? Notes { get; set; }

    /// <summary>Folio de la solicitud original (SOL-…) cuando se convirtió en orden de compra.</summary>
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

    /// <summary>Pedido de venta que originó la compra (abastecimiento "Purchase"). Lo recibido se le reserva.</summary>
    public int? DeliveryOrderId { get; set; }

    public List<PurchaseOrderLine> Lines { get; set; } = [];
}
