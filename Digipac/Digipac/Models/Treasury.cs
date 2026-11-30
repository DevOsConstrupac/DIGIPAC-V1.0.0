using System.Text.Json.Serialization;
using Digipac.Services;

namespace Digipac.Models;

/// <summary>Bank: cuenta bancaria. PettyCash: caja chica de sucursal con fondo fijo. CashFund: fondo de caja (cambio).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TreasuryAccountKind>))]
public enum TreasuryAccountKind
{
    Bank = 1,
    PettyCash = 2,
    CashFund = 3,
}

/// <summary>Naturaleza del movimiento. El signo del importe indica entrada (+) o salida (−).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TreasuryMovementKind>))]
public enum TreasuryMovementKind
{
    /// <summary>Saldo con el que arranca la cuenta en el sistema (solo como primer movimiento; sin póliza).</summary>
    OpeningBalance = 1,
    Deposit = 2,
    Withdrawal = 3,
    TransferIn = 4,
    TransferOut = 5,

    /// <summary>Entrada a caja chica que repone lo gastado (lado destino de un traspaso).</summary>
    Replenishment = 6,
    SupplierPayment = 7,
    Expense = 8,

    /// <summary>Contrapartida exacta de otro movimiento (el libro nunca se edita ni se borra).</summary>
    Reversal = 9,
}

[JsonConverter(typeof(JsonStringEnumConverter<ExpenseStatus>))]
public enum ExpenseStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Rejected = 4,
    Paid = 5,
    Cancelled = 6,
}

/// <summary>Cfdi: XML del SAT (deducible, IVA acreditable). Ticket: foto o PDF de un comprobante simple (no deducible).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExpenseVoucherKind>))]
public enum ExpenseVoucherKind
{
    Cfdi = 1,
    Ticket = 2,
    None = 3,
}

/// <summary>Manager: gerente del departamento o Supervisor (hasta el umbral). Direction: Dirección o Administración.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExpenseApprovalLevel>))]
public enum ExpenseApprovalLevel
{
    Manager = 1,
    Direction = 2,
}

public static class TreasurySources
{
    public const string SupplierPayment = "SupplierPayment";
    public const string Expense = "Expense";
    public const string Transfer = "Transfer";
    public const string Manual = "Manual";

    /// <summary>Retiro (sangría) de un turno de caja entregado a una cuenta de tesorería; SourceId = Id del movimiento de caja.</summary>
    public const string CashShift = "CashShift";

    /// <summary>Reembolso de un proveedor por una devolución; SourceId = Id de DEVOLUCIONESPROVEEDOR.</summary>
    public const string SupplierReturn = "SupplierReturn";
}

/// <summary>
/// Tabla CUENTASTESORERIA: banco, caja chica o fondo de caja. Balance es el saldo del libro (suma de sus movimientos) y
/// es token de concurrencia: dos salidas simultáneas no pueden dejar la caja en negativo.
/// </summary>
public sealed class TreasuryAccount
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public TreasuryAccountKind Kind { get; set; }

    /// <summary>Obligatoria para caja chica y fondo de caja; opcional para bancos.</summary>
    public int? WarehouseId { get; set; }

    public string Currency { get; set; } = Currencies.Mxn;
    public string? BankName { get; set; }

    /// <summary>CLABE o número de cuenta: la API solo lo devuelve enmascarado y la bitácora lo oculta (AuditInterceptor.Redacted).</summary>
    public string? BankAccount { get; set; }

    /// <summary>Cuenta contable del catálogo (102.01 bancos nacionales, 102.02 extranjeros, 101.01 caja).</summary>
    public string LedgerAccountCode { get; set; } = string.Empty;
    public string LedgerAccountName { get; set; } = string.Empty;

    /// <summary>Fondo fijo de la caja chica: la reposición sugerida es FundAmount − Balance.</summary>
    public decimal FundAmount { get; set; }

    public decimal Balance { get; set; }
    public string? CustodianUserId { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public bool IsCash => Kind is TreasuryAccountKind.PettyCash or TreasuryAccountKind.CashFund;
}

/// <summary>
/// Tabla MOVIMIENTOSTESORERIA: libro inmutable ({PREFIJO}-TES-000000). Amount con signo en la moneda de la cuenta y
/// BalanceAfter el saldo resultante. Un error se corrige con un movimiento Reversal (ReversalOfId), nunca editando.
/// </summary>
public sealed class TreasuryMovement
{
    public int Id { get; set; }
    public int TreasuryAccountId { get; set; }
    public TreasuryAccount TreasuryAccount { get; set; } = null!;
    public string? FolioPrefix { get; set; }

    /// <summary>Día de calendario de negocio (sin zona).</summary>
    public DateTime MovementDate { get; set; }

    public TreasuryMovementKind Kind { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Currency { get; set; } = Currencies.Mxn;

    /// <summary>Clave de rastreo, número de cheque o folio del comprobante.</summary>
    public string? Reference { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>Contrapartida contable de los depósitos y retiros manuales (p. ej. 701.xx comisiones bancarias).</summary>
    public string? CounterpartAccountCode { get; set; }
    public string? CounterpartAccountName { get; set; }

    /// <summary>Documento que originó el movimiento (TreasurySources) y su Id.</summary>
    public string? SourceType { get; set; }
    public int? SourceId { get; set; }

    /// <summary>Une las dos patas (salida y entrada) de un traspaso o reposición.</summary>
    public Guid? TransferGroup { get; set; }

    /// <summary>En un Reversal, el movimiento que contrarresta (índice único: un movimiento se revierte una sola vez).</summary>
    public int? ReversalOfId { get; set; }

    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }

    public string Folio => Folios.Build(FolioPrefix, FolioTypes.TreasuryMovement, Id);
}

/// <summary>Tabla CATEGORIASGASTO: cada categoría se contabiliza en su cuenta y puede ser deducible o no.</summary>
public sealed class ExpenseCategory
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string LedgerAccountCode { get; set; } = string.Empty;
    public string LedgerAccountName { get; set; } = string.Empty;
    public bool IsDeductible { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Tabla GASTOS ({PREFIJO}-GTO-000000): Draft → Submitted → Approved / Rejected → Paid (o Cancelled). La aprobación
/// depende del total en MXN: hasta el umbral el gerente del departamento o un Supervisor; por encima, Dirección.
/// </summary>
public sealed class Expense
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }
    public int? DepartmentId { get; set; }
    public int CategoryId { get; set; }
    public ExpenseCategory Category { get; set; } = null!;
    public string? FolioPrefix { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>Día de calendario de negocio (sin zona) del comprobante.</summary>
    public DateTime ExpenseDate { get; set; }

    public string PayeeName { get; set; } = string.Empty;
    public string? PayeeRfc { get; set; }

    public string Currency { get; set; } = Currencies.Mxn;
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal WithheldVat { get; set; }
    public decimal WithheldIsr { get; set; }
    public decimal Total { get; set; }
    public decimal TotalMxn { get; set; }

    public ExpenseVoucherKind VoucherKind { get; set; } = ExpenseVoucherKind.None;

    /// <summary>UUID del CFDI; único entre gastos vigentes.</summary>
    public string? Uuid { get; set; }

    /// <summary>XML original del CFDI (no se audita campo a campo).</summary>
    public string? XmlContent { get; set; }

    /// <summary>Ruta relativa a App_Data (expenses/{gasto}/{guid}.ext), nunca absoluta; con su huella SHA-256.</summary>
    public string? AttachmentPath { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? AttachmentContentType { get; set; }
    public long? AttachmentSizeBytes { get; set; }
    public string? AttachmentSha256 { get; set; }

    /// <summary>Deducible solo con CFDI y categoría deducible: entonces el IVA va a 118.01; si no, se suma al gasto.</summary>
    public bool IsDeductible { get; set; }

    public ExpenseStatus Status { get; set; } = ExpenseStatus.Draft;
    public ExpenseApprovalLevel RequiredApproval { get; set; } = ExpenseApprovalLevel.Manager;
    public DateTime? SubmittedAtUtc { get; set; }
    public string? SubmittedByUserId { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewNotes { get; set; }

    public int? TreasuryAccountId { get; set; }
    public TreasuryAccount? TreasuryAccount { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public string? PaidByUserId { get; set; }

    public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public string Folio => Folios.Build(FolioPrefix, FolioTypes.Expense, Id);
}

/// <summary>
/// Catálogo inicial de CATEGORIASGASTO (Ids fijos, los inserta la migración 018). Todas apuntan a 601.84 «Otros gastos
/// generales»: Contabilidad asigna la subcuenta definitiva de su catálogo desde la pantalla de categorías.
/// </summary>
public static class ExpenseCategorySeed
{
    private const string Account = "601.84";
    private const string AccountName = "Otros gastos generales";

    public static readonly ExpenseCategory[] All =
    [
        new() { Id = 1, Code = "PAPELERIA", Name = "Papelería y artículos de oficina", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 2, Code = "COMBUSTIBLE", Name = "Combustibles y lubricantes", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 3, Code = "MANTENIMIENTO", Name = "Mantenimiento y conservación", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 4, Code = "FLETES", Name = "Fletes y acarreos", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 5, Code = "VIATICOS", Name = "Viáticos y gastos de viaje", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 6, Code = "SERVICIOS", Name = "Luz, agua, teléfono e internet", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 7, Code = "HONORARIOS", Name = "Honorarios", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 8, Code = "ARRENDAMIENTO", Name = "Arrendamiento", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 9, Code = "COMISIONES", Name = "Comisiones bancarias", LedgerAccountCode = Account, LedgerAccountName = AccountName },
        new() { Id = 10, Code = "NODEDUCIBLE", Name = "Gastos no deducibles", LedgerAccountCode = Account, LedgerAccountName = AccountName, IsDeductible = false },
    ];
}

/// <summary>Tabla CONCILIACIONESTESORERIA: cargo o abono del estado de cuenta conciliado contra movimientos de tesorería.</summary>
public sealed class TreasuryBankMatch
{
    public int Id { get; set; }
    public int BankStatementLineId { get; set; }
    public int TreasuryMovementId { get; set; }
    public TreasuryMovement TreasuryMovement { get; set; } = null!;
    public decimal Amount { get; set; }
}
