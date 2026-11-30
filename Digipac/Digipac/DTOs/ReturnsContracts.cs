using System.ComponentModel.DataAnnotations;
using Digipac.Models;

namespace Digipac.DTOs;

public sealed class SupplierReturnLineRequest
{
    [Range(1, int.MaxValue)]
    public int PurchaseReceiptLineId { get; set; }

    [Range(typeof(decimal), "0.001", "1000000", ErrorMessage = "La cantidad a devolver debe ser mayor que cero.")]
    public decimal Quantity { get; set; }
}

public sealed class CreateSupplierReturnRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la recepción.")]
    public int PurchaseReceiptId { get; set; }

    [Required(ErrorMessage = "Indica el motivo."), StringLength(500, MinimumLength = 10, ErrorMessage = "Describe el motivo (mínimo 10 caracteres).")]
    public string Reason { get; set; } = string.Empty;

    [MinLength(1, ErrorMessage = "Indica al menos una partida."), MaxLength(100)]
    public List<SupplierReturnLineRequest> Lines { get; set; } = [];
}

public sealed class SettleSupplierReturnRequest
{
    public SupplierReturnSettlementKind Kind { get; set; } = SupplierReturnSettlementKind.ApplyToInvoice;

    /// <summary>ApplyToInvoice: factura por pagar del mismo proveedor.</summary>
    public int? SupplierInvoiceId { get; set; }

    /// <summary>Refund: cuenta de tesorería que recibe el dinero.</summary>
    public int? TreasuryAccountId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "El importe debe ser mayor que cero.")]
    public decimal Amount { get; set; }

    /// <summary>Folio/UUID de la nota de crédito del proveedor o referencia del depósito.</summary>
    [Required(ErrorMessage = "Indica la nota de crédito o la referencia del depósito."), StringLength(60, MinimumLength = 3)]
    public string Reference { get; set; } = string.Empty;
}

public sealed class ResolveQuarantineRequest
{
    /// <summary>Restocked, WrittenOff o ReturnedToSupplier.</summary>
    public QuarantineStatus Resolution { get; set; } = QuarantineStatus.Restocked;

    [Required(ErrorMessage = "Indica el resultado de la revisión."), StringLength(500, MinimumLength = 10, ErrorMessage = "Describe la revisión (mínimo 10 caracteres).")]
    public string Notes { get; set; } = string.Empty;
}

public sealed record ReturnableReceiptLine(int PurchaseReceiptLineId, int MaterialId, string PartNumber, string Description, decimal AcceptedQuantity,
    decimal ReturnedQuantity, decimal ReturnableQuantity, decimal AvailableStock, decimal UnitCostMxn);

public sealed record ReturnableReceipt(int PurchaseReceiptId, string ReceiptFolio, int SupplierId, string SupplierName, int WarehouseId, string Currency,
    string? InvoiceFolio, IReadOnlyList<ReturnableReceiptLine> Lines);

public sealed record SupplierReturnLineResponse(int Id, int PurchaseReceiptLineId, int MaterialId, string PartNumber, string Description, decimal Quantity,
    decimal UnitCostMxn, decimal TotalMxn);

public sealed record SupplierReturnSettlementResponse(int Id, string Kind, int? SupplierInvoiceId, string? InvoiceFolio, string? TreasuryMovementFolio,
    decimal Amount, string? Reference, string CreatedByUserId, DateTime CreatedAtUtc);

public sealed record SupplierReturnResponse(
    int Id,
    string Folio,
    int SupplierId,
    string SupplierName,
    int WarehouseId,
    int PurchaseReceiptId,
    string ReceiptFolio,
    string Reason,
    string Status,
    decimal CreditAmount,
    decimal SettledAmount,
    decimal OpenCredit,
    string RequestedByUserId,
    DateTime RequestedAtUtc,
    string? ApprovedByUserId,
    DateTime? ApprovedAtUtc,
    string? CancellationReason,
    string? AccountingEntryFolio,
    IReadOnlyList<SupplierReturnLineResponse> Lines,
    IReadOnlyList<SupplierReturnSettlementResponse> Settlements,
    IReadOnlyList<string> AvailableActions,
    int? SourceInvoiceId = null,
    string? SourceInvoiceFolio = null,
    string? SourceInvoiceStatus = null,
    decimal TaxRate = 0m,
    decimal OpenCreditVat = 0m);

/// <summary>Recepción facturada con algo por devolver (buscador de la pantalla de devoluciones).</summary>
public sealed record ReturnableReceiptSummary(int PurchaseReceiptId, string ReceiptFolio, int SupplierId, string SupplierName, int WarehouseId,
    string? SupplierDocument, DateTime ReceivedAtUtc, int InvoiceId, string InvoiceFolio, string SupplierInvoiceFolio, decimal InventoryValueMxn,
    decimal PendingQuantity);

/// <summary>Factura por pagar del proveedor a la que puede aplicarse la nota de crédito.</summary>
public sealed record CreditTargetInvoice(int Id, string Folio, string SupplierFolio, string? Uuid, DateTime IssueDate, DateTime DueDate, decimal Total,
    decimal Balance, bool IsSourceInvoice);

public sealed record QuarantineItemResponse(int Id, int WarehouseId, string? WarehouseName, int MaterialId, string? PartNumber, string? MaterialName,
    decimal Quantity, decimal UnitCost, string Reason, string Status, string? ResolutionNotes, string? ResolvedByUserId, DateTime? ResolvedAtUtc,
    DateTime CreatedAtUtc);
