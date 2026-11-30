namespace Digipac.Models;

// ---- Devoluciones, notas de crédito (CFDI tipo E) y reembolsos

public enum SalesReturnKind
{
    /// <summary>Se devuelve una parte de lo vendido.</summary>
    Partial = 1,
    /// <summary>Se devuelve todo lo pendiente de devolver (incluye la cancelación de una venta ya cobrada).</summary>
    Total = 2,
}

/// <summary>Cómo se regresa el dinero. CreditToReceivable no mueve caja: solo reduce el saldo de la CxC.</summary>
public enum RefundMethod
{
    Cash = 1,
    BankTransfer = 2,
    CardReversal = 3,
    CreditToReceivable = 4,
}

/// <summary>Tabla DEVOLUCIONESVENTA.</summary>
public sealed class SalesReturn
{
    public int Id { get; set; }
    public int DeliveryOrderId { get; set; }
    public int WarehouseId { get; set; }
    public int? CustomerId { get; set; }
    public SalesReturnKind Kind { get; set; }
    public string Reason { get; set; } = string.Empty;

    /// <summary>Clave del catálogo de motivos (ReturnReasonCodes); null en devoluciones anteriores a 020.</summary>
    public string? ReasonCode { get; set; }

    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal IepsAmount { get; set; }
    public decimal Total { get; set; }

    /// <summary>Parte del total que se aplicó contra el saldo de la cuenta por cobrar.</summary>
    public decimal AppliedToReceivable { get; set; }

    /// <summary>Parte del total que se regresó en dinero al cliente.</summary>
    public decimal RefundAmount { get; set; }
    public RefundMethod RefundMethod { get; set; }
    public string? RefundReference { get; set; }

    /// <summary>Pago negativo que descuenta el reembolso del corte de caja de la sucursal.</summary>
    public int? RefundPaymentId { get; set; }
    public SalesPayment? RefundPayment { get; set; }

    public int? CreditNoteInvoiceId { get; set; }
    public CfdiInvoice? CreditNoteInvoice { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;

    public List<SalesReturnLine> Lines { get; set; } = [];

    public byte[] RowVersion { get; set; } = [];

    /// <summary>Prefijo del almacén al registrar la devolución (congelado para la trazabilidad).</summary>
    public string? FolioPrefix { get; set; }

    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.SalesReturn, Id);
}

/// <summary>Tabla PARTIDASDEVOLUCION.</summary>
public sealed class SalesReturnLine
{
    public int Id { get; set; }
    public int SalesReturnId { get; set; }
    public int SalesOrderLineId { get; set; }
    public int MaterialId { get; set; }
    public int WarehouseId { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public decimal IepsRate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal IepsAmount { get; set; }
    public decimal Total { get; set; }

    /// <summary>Cantidad que ya había salido del almacén y regresa a existencia.</summary>
    public decimal RestockedQuantity { get; set; }

    /// <summary>Cantidad que seguía apartada y solo se libera.</summary>
    public decimal ReleasedQuantity { get; set; }

    /// <summary>Good: regresa a existencia. Damaged: lo que salió físicamente va a cuarentena (CUARENTENA), no a venta.</summary>
    public ReturnCondition Condition { get; set; } = ReturnCondition.Good;

    /// <summary>Cantidad que entró a cuarentena en lugar de regresar a existencia.</summary>
    public decimal QuarantinedQuantity { get; set; }
}

public enum ReturnCondition
{
    Good = 1,
    Damaged = 2,
}

/// <summary>Catálogo de motivos de devolución de cliente.</summary>
public static class ReturnReasonCodes
{
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Defective"] = "Material defectuoso",
        ["WrongItem"] = "Material equivocado",
        ["DamagedInTransit"] = "Dañado en la entrega",
        ["CustomerChangedMind"] = "El cliente ya no lo requiere",
        ["Surplus"] = "Sobrante de obra",
        ["Other"] = "Otro",
    };
}

// ---- Conciliación bancaria

public enum BankLineStatus
{
    Unmatched = 1,
    Matched = 2,
    Ignored = 3,
}

/// <summary>Tabla MOVIMIENTOSBANCARIOS: depósitos del estado de cuenta (terminal, pasarela o SPEI).</summary>
public sealed class BankStatementLine
{
    public int Id { get; set; }
    public string BankAccount { get; set; } = string.Empty;

    /// <summary>Día de calendario del movimiento en el estado de cuenta.</summary>
    public DateTime PostedDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Hash de cuenta + fecha + importe + referencia + descripción: evita importar dos veces el mismo movimiento.</summary>
    public string Fingerprint { get; set; } = string.Empty;

    public BankLineStatus Status { get; set; } = BankLineStatus.Unmatched;

    /// <summary>Depósito − suma de los cobros conciliados (comisión de la terminal o diferencia aceptada).</summary>
    public decimal Difference { get; set; }
    public string? Notes { get; set; }

    public DateTime ImportedAtUtc { get; set; }
    public string ImportedByUserId { get; set; } = string.Empty;
    public DateTime? MatchedAtUtc { get; set; }
    public string? MatchedByUserId { get; set; }

    public List<BankMatch> Matches { get; set; } = [];

    /// <summary>Cargos (pagos a proveedor, gastos, traspasos) y abonos conciliados contra el libro de tesorería.</summary>
    public List<TreasuryBankMatch> TreasuryMatches { get; set; } = [];

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>Tabla CONCILIACIONES: cada cobro electrónico queda conciliado contra un solo depósito.</summary>
public sealed class BankMatch
{
    public int Id { get; set; }
    public int BankStatementLineId { get; set; }
    public int SalesPaymentId { get; set; }
    public SalesPayment? SalesPayment { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>Tabla CIERRESPERIODO: constancia de cierre mensual una vez conciliados los cobros electrónicos.</summary>
public sealed class AccountingPeriodClose
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public DateTime ClosedAtUtc { get; set; }
    public string ClosedByUserId { get; set; } = string.Empty;
    public int ReconciledPayments { get; set; }
    public decimal ReconciledAmount { get; set; }
    public decimal BankDifferences { get; set; }
    public string? Notes { get; set; }
}

// ---- Autorización de consulta al buró

/// <summary>Tabla AUTORIZACIONESBURO: consentimiento explícito del cliente para consultar su historial crediticio.</summary>
public sealed class BureauConsent
{
    public int Id { get; set; }
    public int CustomerId { get; set; }

    /// <summary>Folio de la autorización firmada o identificador de la aceptación digital.</summary>
    public string Reference { get; set; } = string.Empty;

    /// <summary>Signed (formato firmado) o Digital (aceptación electrónica / NIP).</summary>
    public string Channel { get; set; } = "Signed";

    public DateTime GrantedAtUtc { get; set; }
    public string CapturedByUserId { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}
