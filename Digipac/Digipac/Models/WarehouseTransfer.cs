namespace Digipac.Models;

public enum WarehouseTransferStatus
{
    Requested = 1,
    Approved = 2,
    InTransit = 3,
    Received = 4,
    Cancelled = 5
}

public static class WarehouseTransferKinds
{
    /// <summary>Mercancía del inventario comercial (kárdex).</summary>
    public const string Inventory = "Inventory";

    /// <summary>Insumos internos de oficina (EXISTENCIASINSUMOS).</summary>
    public const string OfficeSupply = "OfficeSupply";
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

    public int? DeliveryOrderId { get; set; }

    /// <summary>Inventory u OfficeSupply.</summary>
    public string Kind { get; set; } = WarehouseTransferKinds.Inventory;

    public string? Notes { get; set; }

    /// <summary>Salida del almacén origen: desde aquí el material es inventario del destino «en tránsito».</summary>
    public string? ShippedByUserId { get; set; }
    public DateTime? ShippedAtUtc { get; set; }

    public string? CancelledByUserId { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    /// <summary>La entrada confirmada no coincidió con lo despachado (hay hallazgo ligado).</summary>
    public bool HasDiscrepancies { get; set; }

    public List<WarehouseTransferLine> Lines { get; set; } = [];
}
