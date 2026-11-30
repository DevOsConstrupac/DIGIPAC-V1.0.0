using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed record SupplierSummary(
    int Id,
    string SupplierCode,
    string LegalName,
    string TaxId,
    string ContactName,
    string Phone,
    string Email,
    bool IsActive,
    bool IsForeign = false,
    string DefaultCurrency = "MXN",
    int CreditDays = 0,
    string? Category = null);

/// <summary>Ficha del proveedor. La cuenta bancaria solo se expone enmascarada (últimos 4 dígitos).</summary>
public sealed record SupplierDetail(
    int Id,
    string SupplierCode,
    string LegalName,
    string? TradeName,
    string TaxId,
    bool IsForeign,
    string Country,
    string? FiscalRegime,
    string? PostalCode,
    string? Address,
    string ContactName,
    string Phone,
    string Email,
    string DefaultCurrency,
    int CreditDays,
    decimal CreditLimit,
    string? BankName,
    string? MaskedBankAccount,
    string? Category,
    string? Notes,
    bool IsActive,
    string? DeactivationReason,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    string? UpdatedByUserId);

public sealed class UpsertSupplierRequest
{
    [Required(ErrorMessage = "Captura la clave del proveedor."), StringLength(50, MinimumLength = 2)]
    public string SupplierCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Captura la razón social."), StringLength(250, MinimumLength = 3)]
    public string LegalName { get; set; } = string.Empty;

    [StringLength(250)]
    public string? TradeName { get; set; }

    [Required(ErrorMessage = "Captura el RFC o la identificación fiscal."), StringLength(50, MinimumLength = 3)]
    public string TaxId { get; set; } = string.Empty;

    public bool IsForeign { get; set; }

    [StringLength(2, MinimumLength = 2)]
    public string? Country { get; set; }

    [StringLength(10)]
    public string? FiscalRegime { get; set; }

    [StringLength(10)]
    public string? PostalCode { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(200)]
    public string? ContactName { get; set; }

    [StringLength(50)]
    public string? Phone { get; set; }

    [StringLength(200), EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string? Email { get; set; }

    [StringLength(3)]
    public string? DefaultCurrency { get; set; }

    [Range(0, 365, ErrorMessage = "Los días de crédito van de 0 a 365.")]
    public int CreditDays { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El límite de crédito no puede ser negativo.")]
    public decimal CreditLimit { get; set; }

    [StringLength(100)]
    public string? BankName { get; set; }

    /// <summary>Null o vacío al editar: se conserva la cuenta registrada (la respuesta nunca la devuelve completa).</summary>
    [StringLength(34)]
    public string? BankAccount { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public sealed class DeactivateSupplierRequest
{
    [Required(ErrorMessage = "Indica el motivo de la baja."), StringLength(500, MinimumLength = 5, ErrorMessage = "Describe el motivo (mínimo 5 caracteres).")]
    public string Reason { get; set; } = string.Empty;
}

public sealed record PurchaseReceiptLineResponse(
    int Id,
    int PurchaseOrderLineId,
    int LineNumber,
    int? MaterialId,
    string PartNumber,
    string Description,
    decimal DeliveredQuantity,
    decimal AcceptedQuantity,
    decimal RejectedQuantity,
    string? RejectionReason,
    decimal OrderedUnitCost,
    decimal UnitCost,
    decimal UnitCostMxn,
    decimal TotalCostMxn,
    decimal CostVariancePercent,
    decimal? PreviousAverageCost,
    decimal? NewAverageCost,
    bool IsInventoryTracked,
    long? InventoryMovementId);

public sealed record PurchaseReceiptResponse(
    int Id,
    string Folio,
    int PurchaseOrderId,
    string PurchaseOrderFolio,
    int? SupplierId,
    string? SupplierName,
    int WarehouseId,
    string? WarehouseName,
    string? SupplierDocument,
    string Currency,
    decimal ExchangeRate,
    string ExchangeRateSource,
    decimal Subtotal,
    decimal SubtotalMxn,
    string? CostVarianceReason,
    string? Notes,
    string ReceivedByUserId,
    DateTime ReceivedAtUtc,
    string? AccountingEntryFolio,
    IReadOnlyList<PurchaseReceiptLineResponse> Lines,
    bool CostsHidden = false);

/// <summary>Una entrada del historial de costos (una partida aceptada de una recepción).</summary>
public sealed record MaterialCostHistoryEntry(
    int ReceiptId,
    string ReceiptFolio,
    string PurchaseOrderFolio,
    int? SupplierId,
    string? SupplierName,
    int WarehouseId,
    int MaterialId,
    string PartNumber,
    string Description,
    DateTime ReceivedAtUtc,
    decimal Quantity,
    string Currency,
    decimal ExchangeRate,
    decimal UnitCost,
    decimal UnitCostMxn,
    decimal OrderedUnitCost,
    decimal CostVariancePercent,
    decimal? PreviousAverageCost,
    decimal? NewAverageCost);

/// <summary>Último costo por proveedor de un material (resumen del historial).</summary>
public sealed record SupplierLastCost(
    int? SupplierId,
    string? SupplierName,
    DateTime LastReceivedAtUtc,
    string Currency,
    decimal LastUnitCost,
    decimal LastUnitCostMxn,
    decimal MinUnitCostMxn,
    decimal MaxUnitCostMxn,
    int Receipts);

public sealed record MaterialCostHistoryResponse(
    int MaterialId,
    IReadOnlyList<SupplierLastCost> BySupplier,
    IReadOnlyList<MaterialCostHistoryEntry> Entries);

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
    IReadOnlyList<string>? AvailableActions = null,
    bool CostsHidden = false,
    string Currency = "MXN",
    decimal ExchangeRate = 1m,
    int ReceiptsCount = 0);

public sealed record WarehouseTransferLineResponse(
    int Id,
    int? MaterialId,
    string PartNumber,
    string Description,
    decimal Quantity,
    int? OfficeSupplyId = null,
    decimal? ShippedQuantity = null,
    decimal? ReceivedQuantity = null,
    string? DiscrepancyNotes = null);

/// <summary>Hallazgo ligado (diferencia al confirmar la entrada de un traspaso).</summary>
public sealed record InventoryFindingSummary(
    int Id, string Folio, int WarehouseId, string Scope, string Severity, string Status, string Title,
    decimal? ExpectedQuantity, decimal? ActualQuantity, decimal? Difference, DateTime CreatedAtUtc);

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
    IReadOnlyList<WarehouseTransferLineResponse> Lines,
    string Kind = "Inventory",
    string? Notes = null,
    string? ShippedByUserId = null,
    DateTime? ShippedAtUtc = null,
    string? CancelledByUserId = null,
    DateTime? CancelledAtUtc = null,
    string? CancellationReason = null,
    bool HasDiscrepancies = false,
    IReadOnlyList<string>? AvailableActions = null,
    IReadOnlyList<InventoryFindingSummary>? Findings = null);

public sealed class CreateWarehouseTransferLineRequest
{
    /// <summary>Material (Kind = Inventory).</summary>
    [Range(1, int.MaxValue)]
    public int? MaterialId { get; set; }

    /// <summary>Insumo de oficina (Kind = OfficeSupply).</summary>
    [Range(1, int.MaxValue)]
    public int? OfficeSupplyId { get; set; }

    [Range(typeof(decimal), "0.001", "100000000", ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Quantity { get; set; }
}

public sealed class CreateWarehouseTransferRequest
{
    [Required, RegularExpression("^(Inventory|OfficeSupply)$", ErrorMessage = "El tipo debe ser Inventory u OfficeSupply.")]
    public string Kind { get; set; } = "Inventory";

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén origen.")]
    public int SourceWarehouseId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén destino.")]
    public int DestinationWarehouseId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [MinLength(1, ErrorMessage = "Agrega al menos una partida.")]
    public List<CreateWarehouseTransferLineRequest> Lines { get; set; } = [];
}

public sealed class ReceiveWarehouseTransferLineRequest
{
    [Range(1, int.MaxValue)]
    public int LineId { get; set; }

    /// <summary>Cantidad real que llegó (puede ser 0 si no llegó nada de la partida).</summary>
    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "La cantidad recibida no puede ser negativa.")]
    public decimal ReceivedQuantity { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class ReceiveWarehouseTransferRequest
{
    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>Sin partidas: se confirma todo lo despachado tal cual.</summary>
    public List<ReceiveWarehouseTransferLineRequest>? Lines { get; set; }
}

public sealed class CancelWarehouseTransferRequest
{
    [Required(ErrorMessage = "Indica el motivo de la cancelación."), StringLength(500, MinimumLength = 5, ErrorMessage = "Describe el motivo (mínimo 5 caracteres).")]
    public string Reason { get; set; } = string.Empty;
}

public sealed class ReceivePurchaseOrderRequest
{
    /// <summary>Sin partidas: se acepta todo lo pendiente al costo de la OC.</summary>
    public List<ReceivePurchaseLineRequest>? Lines { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>Remisión o factura que acompaña a la mercancía.</summary>
    [StringLength(100)]
    public string? SupplierDocument { get; set; }

    /// <summary>Tipo de cambio del día (solo OC en USD). Vacío: se usa el estimado de la OC.</summary>
    [Range(typeof(decimal), "0.0001", "1000", ErrorMessage = "El tipo de cambio debe ser mayor que cero.")]
    public decimal? ExchangeRate { get; set; }

    /// <summary>Obligatorio si algún costo real supera la tolerancia contra el de la OC.</summary>
    [StringLength(500)]
    public string? CostVarianceReason { get; set; }
}

public sealed class ReceivePurchaseLineRequest
{
    [Range(1, int.MaxValue)]
    public int LineId { get; set; }

    /// <summary>Cantidad aceptada: entra al almacén y abona a lo recibido de la OC.</summary>
    [Range(typeof(decimal), "0", "999999999999")]
    public decimal Quantity { get; set; }

    /// <summary>Cantidad rechazada en el andén (no entra al inventario y sigue pendiente).</summary>
    [Range(typeof(decimal), "0", "999999999999")]
    public decimal RejectedQuantity { get; set; }

    [StringLength(500)]
    public string? RejectionReason { get; set; }

    /// <summary>Costo unitario real en la moneda de la OC. Vacío: el pactado. Almacén no puede capturarlo.</summary>
    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? UnitCost { get; set; }
}

public sealed class ProcurementNotesRequest
{
    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class CreatePurchaseRequestRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén destino.")]
    public int DestinationWarehouseId { get; set; }

    [Range(1, int.MaxValue)]
    public int? SupplierId { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    /// <summary>MXN o USD. Vacío: la moneda habitual del proveedor (o MXN sin proveedor).</summary>
    [StringLength(3)]
    public string? Currency { get; set; }

    /// <summary>Tipo de cambio estimado (obligatorio en USD).</summary>
    [Range(typeof(decimal), "0.0001", "1000", ErrorMessage = "El tipo de cambio debe ser mayor que cero.")]
    public decimal? ExchangeRate { get; set; }

    [MinLength(1, ErrorMessage = "Agrega al menos una partida."), MaxLength(200, ErrorMessage = "Una solicitud admite hasta 200 partidas.")]
    public List<PurchaseRequestLineRequest> Lines { get; set; } = [];
}

public sealed class PurchaseRequestLineRequest
{
    [Range(1, int.MaxValue)]
    public int MaterialId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999", ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Quantity { get; set; }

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

public static class PurchaseActions
{
    public const string LinkSupplier = "linkSupplier";
    public const string Convert = "convert";
    public const string Approve = "approve";
    public const string Receive = "receive";
    public const string Cancel = "cancel";
}
