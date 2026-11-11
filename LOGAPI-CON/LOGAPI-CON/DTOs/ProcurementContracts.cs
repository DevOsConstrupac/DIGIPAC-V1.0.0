using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

public sealed record SupplierSummary(
    int Id,
    string SupplierCode,
    string LegalName,
    string TaxId,
    string ContactName,
    string Phone,
    string Email,
    bool IsActive);

public sealed record PurchaseOrderLineResponse(
    int Id,
    int LineNumber,
    int? MaterialId,
    string PartNumber,
    string Description,
    decimal Quantity,
    decimal ReceivedQuantity,
    decimal PendingQuantity,
    decimal UnitCost,
    decimal TotalCost);

public sealed record PurchaseOrderResponse(
    int Id,
    string Folio,
    int? SupplierId,
    string? SupplierName,
    int DestinationWarehouseId,
    string? DestinationWarehouseName,
    string Status,
    int? DeliveryOrderId,
    decimal TotalAmount,
    string CreatedByUserId,
    DateTime CreatedAtUtc,
    string? ApprovedByUserId,
    DateTime? ApprovedAtUtc,
    IReadOnlyList<PurchaseOrderLineResponse> Lines,
    string? Notes = null,
    string? RequestFolio = null,
    DateTime? ConvertedAtUtc = null,
    DateTime? CancelledAtUtc = null,
    string? CancellationReason = null,
    // Acciones válidas en el estado actual (la UI no las adivina).
    IReadOnlyList<string>? AvailableActions = null);

public sealed record WarehouseTransferLineResponse(
    int Id,
    int? MaterialId,
    string PartNumber,
    string Description,
    decimal Quantity);

public sealed record WarehouseTransferResponse(
    int Id,
    string Folio,
    int SourceWarehouseId,
    string? SourceWarehouseName,
    int DestinationWarehouseId,
    string? DestinationWarehouseName,
    string Status,
    int? DeliveryOrderId,
    string RequestedByUserId,
    DateTime CreatedAtUtc,
    string? ApprovedByUserId,
    DateTime? ApprovedAtUtc,
    string? ReceivedByUserId,
    DateTime? ReceivedAtUtc,
    IReadOnlyList<WarehouseTransferLineResponse> Lines);

/// <summary>Recepción de una orden de compra. Sin líneas se recibe todo lo pendiente.</summary>
public sealed class ReceivePurchaseOrderRequest
{
    public List<ReceivePurchaseLineRequest>? Lines { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class ReceivePurchaseLineRequest
{
    [Range(1, int.MaxValue)]
    public int LineId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999")]
    public decimal Quantity { get; set; }
}

public sealed class ProcurementNotesRequest
{
    [StringLength(500)]
    public string? Notes { get; set; }
}

/// <summary>Solicitud de compra (Draft). El proveedor es opcional hasta convertirla en orden de compra.</summary>
public sealed class CreatePurchaseRequestRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén destino.")]
    public int DestinationWarehouseId { get; set; }

    [Range(1, int.MaxValue)]
    public int? SupplierId { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [MinLength(1, ErrorMessage = "Agrega al menos una partida."), MaxLength(200, ErrorMessage = "Una solicitud admite hasta 200 partidas.")]
    public List<PurchaseRequestLineRequest> Lines { get; set; } = [];
}

public sealed class PurchaseRequestLineRequest
{
    [Range(1, int.MaxValue)]
    public int MaterialId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999", ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Quantity { get; set; }

    /// <summary>Costo pactado; si se omite se usa el costo del catálogo.</summary>
    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? UnitCost { get; set; }
}

public sealed class LinkPurchaseSupplierRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un proveedor.")]
    public int SupplierId { get; set; }
}

public sealed class CancelPurchaseOrderRequest
{
    [Required(ErrorMessage = "Indica el motivo de la cancelación."), StringLength(500, MinimumLength = 5, ErrorMessage = "El motivo debe tener entre 5 y 500 caracteres.")]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Nombres de las acciones del flujo de compras (<see cref="PurchaseOrderResponse.AvailableActions"/>).</summary>
public static class PurchaseActions
{
    public const string LinkSupplier = "linkSupplier";
    public const string Convert = "convert";
    public const string Approve = "approve";
    public const string Receive = "receive";
    public const string Cancel = "cancel";
}
