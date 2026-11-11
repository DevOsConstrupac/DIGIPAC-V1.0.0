namespace LOGAPI_CON.Models;

public enum WarehouseTransferStatus
{
    Requested = 1,
    Approved = 2,
    InTransit = 3,
    Received = 4,
    Cancelled = 5
}

public sealed class WarehouseTransfer
{
    public int Id { get; set; }

    public string Folio { get; set; } = string.Empty;

    public int SourceWarehouseId { get; set; }

    public int DestinationWarehouseId { get; set; }

    public WarehouseTransferStatus Status { get; set; }

    public string RequestedByUserId { get; set; } = string.Empty;

    public string? ReceivedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ReceivedAtUtc { get; set; }

    public string? ApprovedByUserId { get; set; }

    public DateTime? ApprovedAtUtc { get; set; }

    /// <summary>Pedido de venta que originó el traspaso. Su reserva viaja del almacén origen al destino.</summary>
    public int? DeliveryOrderId { get; set; }

    public List<WarehouseTransferLine> Lines { get; set; } = [];
}
