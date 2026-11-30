using System.Text.Json.Serialization;

namespace Digipac.Models;

[JsonConverter(typeof(JsonStringEnumConverter<CfdiStatus>))]
public enum CfdiStatus
{
    Pending = 1,
    Stamped = 2,
    Error = 3,
    Cancelled = 4,
}

/// <summary>TipoDeComprobante del SAT: I (ingreso) o P (recepción de pagos / REP).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CfdiType>))]
public enum CfdiType
{
    Income = 1,
    Payment = 2,
    /// <summary>Egreso: nota de crédito por devolución, relacionada al UUID de la factura (TipoRelacion 01).</summary>
    Egress = 3,
}

/// <summary>Validation: datos fiscales incorrectos (no se reintenta solo). Pac: falla del PAC o de red (se reintenta).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CfdiErrorKind>))]
public enum CfdiErrorKind
{
    None = 0,
    Validation = 1,
    Pac = 2,
}

[JsonConverter(typeof(JsonStringEnumConverter<CreditDecision>))]
public enum CreditDecision
{
    Approved = 1,

    /// <summary>Se aprueba un monto menor al solicitado: el resto debe cubrirse con anticipo.</summary>
    Limited = 2,

    Rejected = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<ReceivableStatus>))]
public enum ReceivableStatus
{
    Open = 1,
    Paid = 2,
    Cancelled = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<CashCutStatus>))]
public enum CashCutStatus
{
    Open = 1,
    Closed = 2,

    /// <summary>Turno contado con diferencia fuera de umbral: espera la aprobación de un Supervisor para cerrarse.</summary>
    PendingApproval = 3,
}

/// <summary>Póliza de ingreso (cobros) o de diario (ventas a crédito, reclasificaciones y cancelaciones).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AccountingEntryType>))]
public enum AccountingEntryType
{
    Income = 1,
    Journal = 2,
    /// <summary>Póliza de egreso: devoluciones y reembolsos.</summary>
    Expense = 3,
}

public static class AccountingSources
{
    public const string Sale = "Sale";
    public const string Collection = "Collection";
    public const string Cancellation = "Cancellation";
    public const string Return = "Return";

    /// <summary>Provisión de la recepción de compra (115.01 / 201.02); SourceId = Id de RECEPCIONESCOMPRA.</summary>
    public const string PurchaseReceipt = "PurchaseReceipt";

    /// <summary>Reclasificación 201.02 → 201.01 con IVA acreditable pendiente; SourceId = Id de FACTURASPROVEEDOR.</summary>
    public const string SupplierInvoice = "SupplierInvoice";

    /// <summary>Pago a proveedor (201.01 contra bancos/caja, IVA pendiente → pagado); SourceId = Id de PAGOSPROVEEDOR.</summary>
    public const string SupplierPayment = "SupplierPayment";

    /// <summary>Reversa de la póliza de una factura o pago de proveedor cancelado; SourceId = "{origen}:{Id}".</summary>
    public const string PayablesReversal = "PayablesReversal";

    /// <summary>Gasto pagado (cuenta de la categoría + IVA acreditable contra la cuenta de tesorería); SourceId = Id de GASTOS.</summary>
    public const string Expense = "Expense";

    /// <summary>Traspaso o reposición entre cuentas de tesorería, o depósito/retiro manual; SourceId = Id de MOVIMIENTOSTESORERIA.</summary>
    public const string Treasury = "Treasury";

    /// <summary>Reversa de un gasto pagado o de un movimiento manual de tesorería; SourceId = "{origen}:{Id}".</summary>
    public const string TreasuryReversal = "TreasuryReversal";

    /// <summary>Devolución a proveedor autorizada (201.01 contra 115.01); SourceId = Id de DEVOLUCIONESPROVEEDOR.</summary>
    public const string SupplierReturn = "SupplierReturn";
}

/// <summary>Tabla FACTURASCFDI. El folio es el Id: se asigna solo y nunca se repite dentro de la serie.</summary>
public sealed class CfdiInvoice
{
    public int Id { get; set; }
    public CfdiType Type { get; set; } = CfdiType.Income;
    public string Serie { get; set; } = "A";

    public int? DeliveryOrderId { get; set; }
    public int? AccountReceivableId { get; set; }
    public AccountReceivable? AccountReceivable { get; set; }

    /// <summary>En un REP, la factura PPD que se está pagando.</summary>
    public int? RelatedInvoiceId { get; set; }
    public CfdiInvoice? RelatedInvoice { get; set; }

    public int? CreditPaymentId { get; set; }
    public CreditPayment? CreditPayment { get; set; }

    public int? WarehouseId { get; set; }

    /// <summary>
    /// Clave de idempotencia (SHA-256 del emisor, serie, folio, tipo, total y receptor) que se envía al PAC. Ante un
    /// reintento se consulta primero al PAC con ella para recuperar el UUID si ya se timbró y no se alcanzó a guardar.
    /// </summary>
    public string? IdempotencyKey { get; set; }

    /// <summary>Devolución que origina la nota de crédito (solo tipo E).</summary>
    public int? SalesReturnId { get; set; }

    /// <summary>PUE o PPD. Vacío en un REP (el SAT no lo admite en tipo P).</summary>
    public string? PaymentMethodCode { get; set; }

    /// <summary>c_FormaPago: 01 efectivo, 03 transferencia, 04 crédito, 28 débito, 05 monedero, 99 por definir.</summary>
    public string? PaymentFormCode { get; set; }

    public string IssuerRfc { get; set; } = string.Empty;
    public string IssuerName { get; set; } = string.Empty;
    public string IssuerFiscalRegime { get; set; } = string.Empty;
    public string ExpeditionPostalCode { get; set; } = string.Empty;

    public string ReceiverRfc { get; set; } = string.Empty;
    public string ReceiverName { get; set; } = string.Empty;
    public string ReceiverFiscalRegime { get; set; } = string.Empty;
    public string ReceiverPostalCode { get; set; } = string.Empty;
    public string CfdiUse { get; set; } = string.Empty;

    public string Currency { get; set; } = "MXN";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal IvaAmount { get; set; }
    public decimal IepsAmount { get; set; }
    public decimal Total { get; set; }

    public CfdiStatus Status { get; set; } = CfdiStatus.Pending;
    public string? Uuid { get; set; }
    public DateTime? StampedAtUtc { get; set; }
    public string? SatCertificateNumber { get; set; }
    public string? PacProvider { get; set; }
    public int StampAttempts { get; set; }
    public DateTime? LastAttemptAtUtc { get; set; }
    public CfdiErrorKind ErrorKind { get; set; }
    public string? LastError { get; set; }

    public string? Xml { get; set; }

    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }
    public string? CancelledByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;

    public byte[] RowVersion { get; set; } = [];

    public string Folio => Id.ToString();
}

/// <summary>Tabla CUENTASPORCOBRAR: una por venta a crédito (factura PPD).</summary>
public sealed class AccountReceivable
{
    public int Id { get; set; }
    public int DeliveryOrderId { get; set; }
    public int? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerRfc { get; set; }
    public int? WarehouseId { get; set; }

    /// <summary>La factura PPD se localiza por FACTURASCFDI.AccountReceivableId (sin FK inversa para no crear un ciclo).</summary>
    public int? CreditEvaluationId { get; set; }

    /// <summary>Total de la factura PPD; el anticipo cuenta como la primera parcialidad.</summary>
    public decimal OriginalAmount { get; set; }
    public decimal Balance { get; set; }

    public DateTime IssuedAtUtc { get; set; }
    public int CreditDays { get; set; } = 30;

    /// <summary>Día de calendario de negocio (sin zona).</summary>
    public DateTime DueDate { get; set; }

    public ReceivableStatus Status { get; set; } = ReceivableStatus.Open;
    public DateTime? PaidAtUtc { get; set; }

    public List<CreditPayment> Payments { get; set; } = [];

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>Tabla ABONOSCREDITO: cada parcialidad aplicada a una cuenta por cobrar.</summary>
public sealed class CreditPayment
{
    public int Id { get; set; }
    public int AccountReceivableId { get; set; }
    public AccountReceivable AccountReceivable { get; set; } = null!;
    public int? SalesPaymentId { get; set; }
    public SalesPayment? SalesPayment { get; set; }
    public int PartialityNumber { get; set; }
    public decimal Amount { get; set; }
    public decimal PreviousBalance { get; set; }
    public decimal NewBalance { get; set; }
    public PaymentInstrument Instrument { get; set; }
    public string PaymentFormCode { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public DateTime PaidAtUtc { get; set; }
    public string ReceivedByUserId { get; set; } = string.Empty;
}

/// <summary>Tabla EVALUACIONCREDITICIA: resultado de buró + capacidad de pago, válido por tiempo limitado.</summary>
public sealed class CreditEvaluation
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public decimal RequestedAmount { get; set; }
    public decimal DeclaredMonthlyIncome { get; set; }
    public int Score { get; set; }
    public int MinimumScore { get; set; }
    public string BureauProvider { get; set; } = string.Empty;
    public string BureauReference { get; set; } = string.Empty;
    public decimal ExternalDebt { get; set; }
    public decimal CurrentOpenBalance { get; set; }
    public decimal PaymentCapacity { get; set; }
    public decimal MaxApprovedAmount { get; set; }
    public CreditDecision Decision { get; set; }
    public string Reasons { get; set; } = string.Empty;
    public string EvaluatedByUserId { get; set; } = string.Empty;
    public DateTime EvaluatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public int? ConsumedByOrderId { get; set; }
    /// <summary>Historial crediticio entregado por el cliente que respaldó esta evaluación.</summary>
    public int? CreditHistoryReviewId { get; set; }
}

/// <summary>Documento con el que el cliente acredita su historial crediticio (no se consulta el buró automáticamente).</summary>
public enum CreditHistoryDocumentType
{
    /// <summary>Reporte de Buró de Crédito obtenido por el propio cliente.</summary>
    CustomerReport = 1,
    /// <summary>Reporte de Círculo de Crédito obtenido por el propio cliente.</summary>
    CirculoReport = 2,
    CommercialReferences = 3,
    BankStatements = 4,
    Other = 5,
}

public enum CreditHistoryVerdict
{
    Favorable = 1,
    Unfavorable = 2,
}

/// <summary>
/// Tabla HISTORIALESCREDITICIOS: historial crediticio entregado por el cliente y revisado por Contabilidad o Ventas.
/// El score es opcional (referencias comerciales o estados de cuenta no lo traen); el dictamen del revisor es obligatorio.
/// La evaluación de crédito usa el historial vigente más reciente; la línea de crédito la sigue autorizando Dirección.
/// </summary>
public sealed class CreditHistoryReview
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public CreditHistoryDocumentType DocumentType { get; set; }
    public string DocumentReference { get; set; } = string.Empty;
    public DateTime ReportDate { get; set; }
    public int? Score { get; set; }
    public decimal ExternalMonthlyDebt { get; set; }
    public CreditHistoryVerdict Verdict { get; set; }
    public string? Notes { get; set; }
    /// <summary>Ruta relativa a App_Data (p. ej. credit-history/12/abc.pdf); nunca una ruta absoluta.</summary>
    public string? AttachmentPath { get; set; }
    public string? AttachmentFileName { get; set; }
    public long? AttachmentSizeBytes { get; set; }
    public string? AttachmentSha256 { get; set; }
    public string ReviewedByUserId { get; set; } = string.Empty;
    public DateTime ReviewedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

/// <summary>Tabla CORTECAJA: un corte abierto por sucursal y día; al cerrarse se congela el arqueo.</summary>
public sealed class CashRegisterCut
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }

    /// <summary>Día de calendario de negocio (sin zona).</summary>
    public DateTime BusinessDate { get; set; }

    public int Sequence { get; set; } = 1;
    public CashCutStatus Status { get; set; } = CashCutStatus.Open;
    public DateTime OpenedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public string? ClosedByUserId { get; set; }

    public decimal CashTotal { get; set; }
    public decimal CreditCardTotal { get; set; }
    public decimal DebitCardTotal { get; set; }
    public decimal TransferTotal { get; set; }
    public decimal WalletTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public int PaymentsCount { get; set; }

    public decimal? CountedCash { get; set; }
    public decimal? CashDifference { get; set; }
    public string? Notes { get; set; }

    // ---- Turno de caja (019). Null en los cortes «sucursal/día» anteriores o sin turno abierto.

    /// <summary>Cajero dueño del turno; null = corte de sucursal/día (compatibilidad con CashRegister:RequireOpenShift = false).</summary>
    public string? CashierUserId { get; set; }

    public string? OpenedByUserId { get; set; }

    /// <summary>Fondo fijo con el que abre el cajero (cambio).</summary>
    public decimal OpeningFloat { get; set; }

    /// <summary>Efectivo esperado congelado al contar: fondo + cobros − reembolsos + ingresos − retiros.</summary>
    public decimal? ExpectedCash { get; set; }

    /// <summary>Vouchers de tarjeta y comprobantes de transferencia declarados por el cajero, y su diferencia contra el sistema.</summary>
    public decimal? DeclaredCard { get; set; }
    public decimal? DeclaredTransfer { get; set; }
    public decimal? CardDifference { get; set; }
    public decimal? TransferDifference { get; set; }

    /// <summary>Explicación obligatoria cuando alguna diferencia supera el umbral.</summary>
    public string? DifferenceReason { get; set; }
    public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }

    public List<CashMovement> Movements { get; set; } = [];
    public List<CashCount> Counts { get; set; } = [];

    public byte[] RowVersion { get; set; } = [];

    public bool IsShift => CashierUserId is not null;
}

/// <summary>Tabla POLIZASCONTABLES: póliza con sus movimientos (cargo/abono) siempre cuadrados.</summary>
public sealed class AccountingEntry
{
    public int Id { get; set; }
    public AccountingEntryType Type { get; set; }

    /// <summary>Día de calendario de negocio (sin zona).</summary>
    public DateTime EntryDate { get; set; }

    public string Concept { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public string SourceId { get; set; } = string.Empty;
    public int? DeliveryOrderId { get; set; }
    public int? WarehouseId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public List<AccountingEntryLine> Lines { get; set; } = [];

    public string Folio => $"{(Type == AccountingEntryType.Income ? "PI" : "PD")}-{Id:000000}";
}

public sealed class AccountingEntryLine
{
    public int Id { get; set; }
    public int AccountingEntryId { get; set; }
    public int LineNumber { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? Description { get; set; }
}
