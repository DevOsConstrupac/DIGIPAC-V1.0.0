using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

// ---- Crédito

public sealed class CreditEvaluationRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el cliente.")]
    public int CustomerId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El monto a financiar debe ser mayor que cero.")]
    public decimal RequestedAmount { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? DeclaredMonthlyIncome { get; set; }
}

/// <summary>
/// Historial crediticio entregado por el cliente (multipart: estos campos + «attachment» PDF opcional).
/// El score es opcional; el dictamen es obligatorio y, si es desfavorable, requiere notas.
/// </summary>
public sealed class RecordCreditHistoryRequest
{
    public Digipac.Models.CreditHistoryDocumentType? DocumentType { get; set; }
    [StringLength(100)] public string? DocumentReference { get; set; }
    public DateTime? ReportDate { get; set; }
    public int? Score { get; set; }
    [Range(typeof(decimal), "0", "999999999999")] public decimal? ExternalMonthlyDebt { get; set; }
    public Digipac.Models.CreditHistoryVerdict? Verdict { get; set; }
    [StringLength(1000)] public string? Notes { get; set; }
}

public sealed record CreditHistoryResponse(
    int Id,
    int CustomerId,
    string DocumentType,
    string DocumentTypeLabel,
    string DocumentReference,
    DateTime ReportDate,
    int? Score,
    string? ScoreBand,
    decimal ExternalMonthlyDebt,
    string Verdict,
    string VerdictLabel,
    string? Notes,
    bool HasAttachment,
    string? AttachmentFileName,
    long? AttachmentSizeBytes,
    string ReviewedByUserId,
    DateTime ReviewedAtUtc,
    DateTime ExpiresAtUtc,
    bool IsCurrent,
    /// <summary>Usuario que revisó el documento (nombre de acceso, no el id interno).</summary>
    string? ReviewedByUsername = null);

public sealed record CreditEvaluationResponse(
    int Id,
    int CustomerId,
    string CustomerName,
    decimal RequestedAmount,
    decimal DeclaredMonthlyIncome,
    int Score,
    string ScoreBand,
    int MinimumScore,
    int ScoreMin,
    int ScoreMax,
    decimal PaymentCapacity,
    decimal CurrentOpenBalance,
    decimal ExternalDebt,
    decimal MaxApprovedAmount,
    string Decision,
    IReadOnlyList<string> Reasons,
    string BureauProvider,
    string BureauReference,
    DateTime EvaluatedAtUtc,
    DateTime ExpiresAtUtc,
    int CreditDays,
    /// <summary>false cuando el historial no traía score: la decisión se tomó con el dictamen y la capacidad de pago.</summary>
    bool ScoreProvided = true,
    int? CreditHistoryReviewId = null);

// ---- Clientes con perfil fiscal

public sealed class UpsertFiscalCustomerRequest
{
    [StringLength(50)] public string? CustomerCode { get; set; }

    [Required(ErrorMessage = "La razón social es obligatoria."), StringLength(250)]
    public string LegalName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El RFC es obligatorio."), StringLength(13, MinimumLength = 12, ErrorMessage = "El RFC tiene 12 o 13 caracteres.")]
    public string TaxId { get; set; } = string.Empty;

    [Required, StringLength(3, MinimumLength = 3)] public string FiscalRegime { get; set; } = string.Empty;
    [Required, StringLength(4, MinimumLength = 3)] public string CfdiUse { get; set; } = "G03";

    [Required, RegularExpression(@"^\d{5}$", ErrorMessage = "El código postal fiscal debe tener 5 dígitos.")]
    public string FiscalPostalCode { get; set; } = string.Empty;

    [StringLength(200)] public string? ContactName { get; set; }
    [StringLength(50)] public string? Phone { get; set; }
    [StringLength(200), EmailAddress] public string? Email { get; set; }
    [StringLength(500)] public string? DefaultDeliveryAddress { get; set; }

    public bool IsCreditCandidate { get; set; }
    [Range(typeof(decimal), "0", "999999999999")] public decimal? CreditLimit { get; set; }
    [Range(1, 180, ErrorMessage = "Los días de crédito van de 1 a 180.")] public int CreditDays { get; set; } = 30;
    [Range(typeof(decimal), "0", "999999999999")] public decimal? DeclaredMonthlyIncome { get; set; }
}

public sealed record FiscalCustomerResponse(
    int Id,
    string CustomerCode,
    string LegalName,
    string? TaxId,
    string? FiscalRegime,
    string? CfdiUse,
    string? FiscalPostalCode,
    string ContactName,
    string Phone,
    string Email,
    string DefaultDeliveryAddress,
    bool IsCreditCandidate,
    decimal? CreditLimit,
    int CreditDays,
    decimal? DeclaredMonthlyIncome,
    decimal OpenBalance,
    decimal OverdueBalance,
    IReadOnlyList<string> FiscalProblems,
    bool IsActive);

// ---- CFDI

public sealed record CfdiInvoiceResponse(
    int Id,
    string Type,
    string Serie,
    string Folio,
    int? DeliveryOrderId,
    string? OrderFolio,
    int? RelatedInvoiceId,
    string? PaymentMethodCode,
    string? PaymentFormCode,
    string ReceiverRfc,
    string ReceiverName,
    string ReceiverFiscalRegime,
    string ReceiverPostalCode,
    string CfdiUse,
    decimal Subtotal,
    decimal Discount,
    decimal IvaAmount,
    decimal IepsAmount,
    decimal Total,
    string Status,
    string? Uuid,
    DateTime? StampedAtUtc,
    string? PacProvider,
    bool IsSandbox,
    int StampAttempts,
    string ErrorKind,
    string? LastError,
    DateTime CreatedAtUtc,
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    int? WarehouseId,
    bool OrderCancelled = false,
    /// <summary>Clave con la que se timbró ante el PAC (SHA-256): permite auditar que un reintento no duplica el CFDI.</summary>
    string? IdempotencyKey = null);

public sealed record CfdiStatusCounts(int Stamped, int Pending, int Error, int Cancelled);

public sealed record CfdiInvoicePage(IReadOnlyList<CfdiInvoiceResponse> Items, int Total, CfdiStatusCounts Counts);

/// <summary>Corrección opcional de los datos del receptor antes de reintentar el timbrado.</summary>
public sealed class StampInvoiceRequest
{
    [StringLength(13, MinimumLength = 12)] public string? ReceiverRfc { get; set; }
    [StringLength(300)] public string? ReceiverName { get; set; }
    [StringLength(3, MinimumLength = 3)] public string? ReceiverFiscalRegime { get; set; }
    [RegularExpression(@"^\d{5}$")] public string? ReceiverPostalCode { get; set; }
    [StringLength(4, MinimumLength = 3)] public string? CfdiUse { get; set; }

    /// <summary>Guarda la corrección también en el perfil del cliente.</summary>
    public bool UpdateCustomerProfile { get; set; }
}

public sealed class CancelInvoiceRequest
{
    [Required, RegularExpression("^0[1-4]$", ErrorMessage = "El motivo de cancelación es 01, 02, 03 o 04.")]
    public string Reason { get; set; } = "02";

    [RegularExpression("^[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}$", ErrorMessage = "UUID de sustitución inválido.")]
    public string? ReplacementUuid { get; set; }
}

// ---- Cuentas por cobrar

public sealed record CreditPaymentResponse(
    int Id,
    int PartialityNumber,
    decimal Amount,
    decimal PreviousBalance,
    decimal NewBalance,
    string Instrument,
    string PaymentFormCode,
    string? Reference,
    DateTime PaidAtUtc,
    int? ComplementInvoiceId,
    string? ComplementStatus,
    string? ComplementUuid,
    string? ComplementError);

public sealed record ReceivableResponse(
    int Id,
    int DeliveryOrderId,
    string? OrderFolio,
    int? CustomerId,
    string CustomerName,
    string? CustomerRfc,
    int? WarehouseId,
    decimal OriginalAmount,
    decimal PaidAmount,
    decimal Balance,
    DateTime IssuedAtUtc,
    DateTime DueDate,
    int CreditDays,
    int DaysToDue,
    int DaysOverdue,
    string Semaphore,
    string AgingBucket,
    string Status,
    int? InvoiceId,
    string? InvoiceUuid,
    string? InvoiceStatus,
    IReadOnlyList<CreditPaymentResponse> Payments);

public sealed record ReceivablesSummary(decimal TotalBalance, decimal Current, decimal DueSoon, decimal Overdue, int Accounts, int OverdueAccounts);

public sealed record ReceivablePage(IReadOnlyList<ReceivableResponse> Items, ReceivablesSummary Summary);

// ---- Corte de caja

public sealed record CashCutResponse(
    int Id,
    int WarehouseId,
    string WarehouseName,
    DateTime BusinessDate,
    int Sequence,
    string Status,
    decimal Cash,
    decimal CreditCard,
    decimal DebitCard,
    decimal Transfer,
    decimal Wallet,
    decimal Total,
    int PaymentsCount,
    decimal? CountedCash,
    decimal? CashDifference,
    DateTime OpenedAtUtc,
    DateTime? ClosedAtUtc,
    string? ClosedByUserId,
    string? Notes);

public sealed record CashTotals(decimal Cash, decimal CreditCard, decimal DebitCard, decimal Transfer, decimal Wallet, decimal Total, int PaymentsCount);

public sealed record DailyCashSummary(DateTime From, DateTime To, IReadOnlyList<CashCutResponse> Cuts, CashTotals Totals);

public sealed class CloseCashCutRequest
{
    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El efectivo contado no puede ser negativo.")]
    public decimal CountedCash { get; set; }

    [StringLength(500)] public string? Notes { get; set; }
}

// ---- Pólizas

public sealed record AccountingEntryLineResponse(int LineNumber, string AccountCode, string AccountName, decimal Debit, decimal Credit, string? Description);

public sealed record AccountingEntryResponse(
    int Id,
    string Folio,
    string Type,
    DateTime EntryDate,
    string Concept,
    string SourceType,
    string SourceId,
    int? DeliveryOrderId,
    int? WarehouseId,
    decimal TotalDebit,
    decimal TotalCredit,
    bool IsBalanced,
    IReadOnlyList<AccountingEntryLineResponse> Lines);

// ---- Resumen fiscal de una venta

public sealed record SalesFiscalSummary(
    int? InvoiceId,
    string? InvoiceSerie,
    string? InvoiceFolio,
    string? InvoiceStatus,
    string? InvoiceUuid,
    string? PaymentMethodCode,
    string? InvoiceError,
    int? ReceivableId,
    DateTime? DueDate,
    decimal? ReceivableBalance,
    IReadOnlyList<CreditPaymentResponse> Complements);

// ---- Reporte contable y fiscal

public sealed record FiscalReportHeader(
    string LegalName,
    string Rfc,
    string FiscalRegime,
    string FiscalRegimeLabel,
    string Branch,
    DateTime From,
    DateTime To,
    DateTime GeneratedAtUtc,
    string GeneratedBy,
    bool IsSandbox);

public sealed record IncomeSummarySection(
    int Orders,
    decimal GrossSales,
    decimal Discounts,
    decimal NetSales,
    decimal DeliveryCharges,
    decimal Iva,
    decimal Ieps,
    decimal Total,
    decimal CashSales,
    decimal CreditSales);

public sealed record CfdiReportRow(string Serie, string Folio, DateTime CreatedAtUtc, string Type, string? Method, string ReceiverRfc, string ReceiverName, decimal Total, string Status, string? Uuid);

public sealed record CfdiControlSection(
    int Issued,
    int StampedPue,
    int StampedPpd,
    int Cancelled,
    int Pending,
    int Errors,
    decimal StampedAmount,
    int PaymentComplements,
    IReadOnlyList<CfdiReportRow> Invoices);

public sealed record AgingRow(
    int? CustomerId,
    string CustomerName,
    string? Rfc,
    int OpenInvoices,
    decimal Current,
    decimal Days1To30,
    decimal Days31To60,
    decimal Days61To90,
    decimal Over90,
    decimal Total,
    int MaxDaysOverdue,
    string Risk);

public sealed record AgingTotals(decimal Current, decimal Days1To30, decimal Days31To60, decimal Days61To90, decimal Over90, decimal Total);

public sealed record ReceivablesAgingSection(DateTime AsOf, IReadOnlyList<AgingRow> Customers, AgingTotals Totals);

public sealed record CollectionsSection(CashTotals Totals, IReadOnlyList<CashCutResponse> Cuts);

public sealed record PaymentComplementRow(
    DateTime PaidAtUtc,
    string CustomerName,
    string? CustomerRfc,
    string? InvoiceFolio,
    string? InvoiceUuid,
    int PartialityNumber,
    decimal PreviousBalance,
    decimal Amount,
    decimal NewBalance,
    string PaymentForm,
    string? ComplementFolio,
    string? ComplementUuid,
    string? ComplementStatus);

public sealed record FiscalReport(
    FiscalReportHeader Header,
    IncomeSummarySection Income,
    CfdiControlSection Cfdi,
    ReceivablesAgingSection Aging,
    CollectionsSection Collections,
    IReadOnlyList<PaymentComplementRow> Complements);
