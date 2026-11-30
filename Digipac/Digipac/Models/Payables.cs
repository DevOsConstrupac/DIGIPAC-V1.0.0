using System.Text.Json.Serialization;
using Digipac.Services;

namespace Digipac.Models;

/// <summary>
/// PendingAuthorization: captura manual o diferencia del match de tres vías fuera de tolerancia; no genera póliza ni
/// se paga hasta que Dirección / Administración la autoriza. Open: provisionada en 201.01 con saldo por pagar.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<SupplierInvoiceStatus>))]
public enum SupplierInvoiceStatus
{
    PendingAuthorization = 1,
    Open = 2,
    Paid = 3,
    Cancelled = 4,
    Rejected = 5,
}

/// <summary>Xml: CFDI del proveedor validado. Manual: proveedor extranjero o excepción justificada (requiere autorización).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<InvoiceCaptureMode>))]
public enum InvoiceCaptureMode
{
    Xml = 1,
    Manual = 2,
}

/// <summary>Resultado de comparar OC (costo pactado) · recepción (costo real) · factura.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ThreeWayMatchStatus>))]
public enum ThreeWayMatchStatus
{
    Matched = 1,
    WithinTolerance = 2,
    Variance = 3,

    /// <summary>Factura sin recepciones ligadas (p. ej. servicio o cargo sin OC): siempre requiere autorización.</summary>
    NoReceipts = 4,
}

[JsonConverter(typeof(JsonStringEnumConverter<SupplierPaymentStatus>))]
public enum SupplierPaymentStatus
{
    Applied = 1,
    Cancelled = 2,
}

/// <summary>Forma de pago al proveedor (c_FormaPago: 03 transferencia, 02 cheque, 01 efectivo, 04 tarjeta).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SupplierPaymentMethod>))]
public enum SupplierPaymentMethod
{
    Transfer = 1,
    Check = 2,
    Cash = 3,
    Card = 4,
}

/// <summary>
/// Tabla FACTURASPROVEEDOR: factura del proveedor (folio interno {PREFIJO}-FPR-000000). Importes en la moneda del
/// documento; *Mxn al tipo de cambio de la factura. El saldo (Balance) está en la moneda del documento.
/// </summary>
public sealed class SupplierInvoice
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public int WarehouseId { get; set; }
    public string? FolioPrefix { get; set; }
    public InvoiceCaptureMode CaptureMode { get; set; }

    /// <summary>UUID del timbre (TimbreFiscalDigital); null en captura manual. Único entre facturas vigentes.</summary>
    public string? Uuid { get; set; }

    public string? Series { get; set; }
    public string SupplierFolio { get; set; } = string.Empty;
    public string IssuerRfc { get; set; } = string.Empty;
    public string? ReceiverRfc { get; set; }

    /// <summary>Días de calendario de negocio (sin zona).</summary>
    public DateTime IssueDate { get; set; }
    public DateTime DueDate { get; set; }

    /// <summary>PUE / PPD (c_MetodoPago); null en facturas extranjeras.</summary>
    public string? PaymentMethodCode { get; set; }
    public string? PaymentFormCode { get; set; }

    public string Currency { get; set; } = Currencies.Mxn;
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal WithheldVat { get; set; }
    public decimal WithheldIsr { get; set; }
    public decimal Total { get; set; }
    public decimal TotalMxn { get; set; }
    public decimal Balance { get; set; }

    public ThreeWayMatchStatus MatchStatus { get; set; }

    /// <summary>Σ costo pactado en OC × aceptado y Σ costo real recibido, en la moneda del documento.</summary>
    public decimal OrderedAmount { get; set; }
    public decimal ReceivedAmount { get; set; }

    /// <summary>Lo provisionado en 201.02 por las recepciones ligadas (MXN al tipo de cambio de cada recepción).</summary>
    public decimal ReceivedAmountMxn { get; set; }

    /// <summary>Neto facturado (Subtotal − Descuento) menos lo recibido, en moneda del documento y en %.</summary>
    public decimal MatchVariance { get; set; }
    public decimal MatchVariancePercent { get; set; }

    public string? ManualJustification { get; set; }

    /// <summary>Por qué requiere autorización (captura manual, diferencia, sin recepciones); null si no la requiere.</summary>
    public string? AuthorizationReason { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewNotes { get; set; }

    public SupplierInvoiceStatus Status { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }

    /// <summary>XML original del CFDI (no se audita campo a campo; ver AuditInterceptor.Skipped).</summary>
    public string? XmlContent { get; set; }

    public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }

    public List<SupplierInvoiceReceipt> Receipts { get; set; } = [];
    public List<SupplierPaymentApplication> Applications { get; set; } = [];

    public byte[] RowVersion { get; set; } = [];

    public string Folio => Folios.Build(FolioPrefix, FolioTypes.SupplierInvoice, Id);

    public decimal NetAmount => Subtotal - Discount;
}

/// <summary>
/// Tabla FACTURAPROVEEDORRECEPCIONES: recepciones que cubre la factura. IsActive = false al cancelar o rechazar la
/// factura, lo que libera la recepción para facturarse de nuevo (índice único filtrado por IsActive).
/// </summary>
public sealed class SupplierInvoiceReceipt
{
    public int Id { get; set; }
    public int SupplierInvoiceId { get; set; }
    public SupplierInvoice SupplierInvoice { get; set; } = null!;
    public int PurchaseReceiptId { get; set; }
    public PurchaseReceipt PurchaseReceipt { get; set; } = null!;
    public decimal OrderedAmount { get; set; }
    public decimal ReceivedAmount { get; set; }
    public decimal ReceivedAmountMxn { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Tabla PAGOSPROVEEDOR: un pago (folio {PREFIJO}-PPR-000000) aplicado a una o varias facturas del mismo proveedor y
/// moneda. Importe en la moneda del pago; AmountMxn al tipo de cambio del pago (la diferencia contra el de la factura
/// es utilidad o pérdida cambiaria).
/// </summary>
public sealed class SupplierPayment
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public int WarehouseId { get; set; }
    public string? FolioPrefix { get; set; }

    /// <summary>Día de calendario de negocio (sin zona).</summary>
    public DateTime PaymentDate { get; set; }

    public SupplierPaymentMethod Method { get; set; }
    public string Currency { get; set; } = Currencies.Mxn;
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal Amount { get; set; }
    public decimal AmountMxn { get; set; }

    /// <summary>Clave de rastreo SPEI, número de cheque o autorización.</summary>
    public string? Reference { get; set; }

    /// <summary>Cuenta de la empresa de la que sale el pago (texto libre, histórico anterior a Tesorería).</summary>
    public string? SourceAccount { get; set; }

    /// <summary>Cuenta de tesorería de la que sale el pago (genera su movimiento en el libro); null en pagos anteriores a 018.</summary>
    public int? TreasuryAccountId { get; set; }
    public TreasuryAccount? TreasuryAccount { get; set; }

    public string? Notes { get; set; }
    public SupplierPaymentStatus Status { get; set; } = SupplierPaymentStatus.Applied;
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }

    public List<SupplierPaymentApplication> Applications { get; set; } = [];

    public byte[] RowVersion { get; set; } = [];

    public string Folio => Folios.Build(FolioPrefix, FolioTypes.SupplierPayment, Id);
}

/// <summary>Tabla APLICACIONESPAGOPROVEEDOR: cuánto del pago se aplicó a cada factura y el saldo antes/después.</summary>
public sealed class SupplierPaymentApplication
{
    public int Id { get; set; }
    public int SupplierPaymentId { get; set; }
    public SupplierPayment SupplierPayment { get; set; } = null!;
    public int SupplierInvoiceId { get; set; }
    public SupplierInvoice SupplierInvoice { get; set; } = null!;
    public decimal Amount { get; set; }
    public decimal PreviousBalance { get; set; }
    public decimal NewBalance { get; set; }

    /// <summary>Importe MXN al tipo de cambio de la factura (lo que se descarga de 201.01).</summary>
    public decimal AmountMxnAtInvoiceRate { get; set; }

    /// <summary>Importe MXN al tipo de cambio del pago (lo que sale del banco o la caja).</summary>
    public decimal AmountMxnAtPaymentRate { get; set; }

    /// <summary>Positivo = utilidad cambiaria; negativo = pérdida.</summary>
    public decimal ExchangeDifferenceMxn { get; set; }
}
