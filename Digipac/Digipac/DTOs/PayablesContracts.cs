using System.ComponentModel.DataAnnotations;
using Digipac.Models;

namespace Digipac.DTOs;

/// <summary>
/// Alta de factura de proveedor. Con Xml se toman del CFDI los importes, la moneda y el UUID. Sin Xml (captura manual:
/// proveedor extranjero o excepción) se exigen los importes y una justificación, y la factura queda por autorizar.
/// </summary>
public sealed class CreateSupplierInvoiceRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un proveedor.")]
    public int SupplierId { get; set; }

    /// <summary>Recepciones (REC) que cubre la factura; deben ser del proveedor y no estar facturadas.</summary>
    [MaxLength(100)]
    public List<int> ReceiptIds { get; set; } = [];

    /// <summary>Obligatorio si no hay recepciones; con recepciones se toma su almacén.</summary>
    public int? WarehouseId { get; set; }

    [StringLength(SupplierCfdiLimits.MaxXmlLength)]
    public string? Xml { get; set; }

    [StringLength(1000)]
    public string? ManualJustification { get; set; }

    [StringLength(25)]
    public string? Series { get; set; }

    [StringLength(40)]
    public string? SupplierFolio { get; set; }

    public DateTime? IssueDate { get; set; }

    /// <summary>Por omisión: fecha de emisión + días de crédito del proveedor.</summary>
    public DateTime? DueDate { get; set; }

    [StringLength(3)]
    public string? Currency { get; set; }

    [Range(typeof(decimal), "0.0001", "1000", ErrorMessage = "El tipo de cambio debe ser mayor que cero.")]
    public decimal? ExchangeRate { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? Subtotal { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? Discount { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? TaxAmount { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? WithheldVat { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? WithheldIsr { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public static class SupplierCfdiLimits
{
    public const int MaxXmlLength = Services.Accounting.SupplierCfdiReader.MaxCharacters;
}

public sealed class ReviewSupplierInvoiceRequest
{
    [Required(ErrorMessage = "Indica el motivo de la decisión."), StringLength(500, MinimumLength = 10, ErrorMessage = "El motivo debe tener entre 10 y 500 caracteres.")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class CancelPayablesDocumentRequest
{
    [Required(ErrorMessage = "Indica el motivo de la cancelación."), StringLength(500, MinimumLength = 10, ErrorMessage = "El motivo debe tener entre 10 y 500 caracteres.")]
    public string Reason { get; set; } = string.Empty;
}

public sealed class CreateSupplierPaymentRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un proveedor.")]
    public int SupplierId { get; set; }

    /// <summary>Sucursal que paga; por omisión la de la primera factura.</summary>
    public int? WarehouseId { get; set; }

    public DateTime? PaymentDate { get; set; }

    public SupplierPaymentMethod Method { get; set; } = SupplierPaymentMethod.Transfer;

    [StringLength(3)]
    public string? Currency { get; set; }

    [Range(typeof(decimal), "0.0001", "1000", ErrorMessage = "El tipo de cambio debe ser mayor que cero.")]
    public decimal? ExchangeRate { get; set; }

    [StringLength(60)]
    public string? Reference { get; set; }

    [StringLength(60)]
    public string? SourceAccount { get; set; }

    /// <summary>Cuenta de tesorería de la que sale el pago (registra la salida en su libro). Opcional por compatibilidad.</summary>
    public int? TreasuryAccountId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [MinLength(1, ErrorMessage = "Aplica el pago al menos a una factura."), MaxLength(100)]
    public List<SupplierPaymentApplicationRequest> Applications { get; set; } = [];
}

public sealed class SupplierPaymentApplicationRequest
{
    [Range(1, int.MaxValue)]
    public int InvoiceId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El importe aplicado debe ser mayor que cero.")]
    public decimal Amount { get; set; }
}

public sealed record SupplierInvoiceReceiptResponse(
    int PurchaseReceiptId,
    string ReceiptFolio,
    string? PurchaseOrderFolio,
    DateTime ReceivedAtUtc,
    decimal OrderedAmount,
    decimal ReceivedAmount,
    decimal ReceivedAmountMxn,
    bool IsActive);

public sealed record SupplierPaymentApplicationResponse(
    int PaymentId,
    string PaymentFolio,
    int InvoiceId,
    string InvoiceFolio,
    DateTime PaymentDate,
    decimal Amount,
    decimal PreviousBalance,
    decimal NewBalance,
    decimal AmountMxnAtInvoiceRate,
    decimal AmountMxnAtPaymentRate,
    decimal ExchangeDifferenceMxn,
    bool IsCancelled);

public sealed record SupplierInvoiceResponse(
    int Id,
    string Folio,
    int SupplierId,
    string SupplierName,
    int WarehouseId,
    string? WarehouseName,
    string CaptureMode,
    string? Uuid,
    string? Series,
    string SupplierFolio,
    string IssuerRfc,
    DateTime IssueDate,
    DateTime DueDate,
    string? PaymentMethodCode,
    string Currency,
    decimal ExchangeRate,
    decimal Subtotal,
    decimal Discount,
    decimal TaxAmount,
    decimal WithheldVat,
    decimal WithheldIsr,
    decimal Total,
    decimal TotalMxn,
    decimal Balance,
    decimal BalanceMxn,
    string MatchStatus,
    decimal OrderedAmount,
    decimal ReceivedAmount,
    decimal MatchVariance,
    decimal MatchVariancePercent,
    string? ManualJustification,
    string? AuthorizationReason,
    string? ReviewedByUserId,
    DateTime? ReviewedAtUtc,
    string? ReviewNotes,
    string Status,
    int DaysOverdue,
    string AgingBucket,
    string? AccountingEntryFolio,
    bool HasXml,
    string? Notes,
    string CreatedByUserId,
    DateTime CreatedAtUtc,
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    IReadOnlyList<SupplierInvoiceReceiptResponse> Receipts,
    IReadOnlyList<SupplierPaymentApplicationResponse> Payments,
    IReadOnlyList<string> AvailableActions);

public sealed record SupplierPaymentResponse(
    int Id,
    string Folio,
    int SupplierId,
    string SupplierName,
    int WarehouseId,
    DateTime PaymentDate,
    string Method,
    string Currency,
    decimal ExchangeRate,
    decimal Amount,
    decimal AmountMxn,
    decimal ExchangeDifferenceMxn,
    string? Reference,
    string? SourceAccount,
    string? Notes,
    string Status,
    string? AccountingEntryFolio,
    string CreatedByUserId,
    DateTime CreatedAtUtc,
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    IReadOnlyList<SupplierPaymentApplicationResponse> Applications,
    int? TreasuryAccountId = null,
    string? TreasuryAccountName = null);

/// <summary>Antigüedad de saldos por proveedor, en MXN al tipo de cambio de cada factura.</summary>
public sealed record PayablesAgingRow(
    int SupplierId,
    string SupplierName,
    int OpenInvoices,
    decimal Current,
    decimal Days1To30,
    decimal Days31To60,
    decimal Days61To90,
    decimal Over90,
    decimal TotalMxn,
    decimal UsdBalance,
    DateTime? NextDueDate);

public sealed record PayablesAgingResponse(
    DateTime AsOf,
    IReadOnlyList<PayablesAgingRow> Rows,
    PayablesAgingRow Totals,
    int PendingAuthorization,
    decimal DueNext7DaysMxn);

/// <summary>Recepción aún no facturada: lo que forma el saldo de 201.02 «Recepciones por facturar».</summary>
public sealed record UninvoicedReceiptResponse(
    int PurchaseReceiptId,
    string ReceiptFolio,
    string? PurchaseOrderFolio,
    int SupplierId,
    string SupplierName,
    int WarehouseId,
    string Currency,
    decimal ExchangeRate,
    decimal Subtotal,
    decimal SubtotalMxn,
    decimal OrderedAmount,
    DateTime ReceivedAtUtc,
    int AgeDays);

public sealed record UninvoicedReceiptsResponse(
    IReadOnlyList<UninvoicedReceiptResponse> Items,
    decimal TotalMxn,
    decimal LedgerBalanceMxn);
