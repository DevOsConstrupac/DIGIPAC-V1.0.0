using System.ComponentModel.DataAnnotations;
using Digipac.Models;

namespace Digipac.DTOs;

// ---------------------------------------------------------------- Cuentas y movimientos

public sealed class UpsertTreasuryAccountRequest
{
    [Required(ErrorMessage = "Captura la clave de la cuenta."), StringLength(20, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Captura el nombre de la cuenta."), StringLength(150, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    public TreasuryAccountKind Kind { get; set; } = TreasuryAccountKind.Bank;

    /// <summary>Obligatoria para caja chica y fondo de caja.</summary>
    public int? WarehouseId { get; set; }

    [StringLength(3)]
    public string? Currency { get; set; }

    [StringLength(100)]
    public string? BankName { get; set; }

    /// <summary>CLABE (18 dígitos con verificador) o cuenta extranjera; vacío al editar = conservar la registrada.</summary>
    [StringLength(34)]
    public string? BankAccount { get; set; }

    /// <summary>Por omisión 102.01 (banco MXN), 102.02 (banco USD) o 101.01 (caja).</summary>
    [StringLength(20)]
    public string? LedgerAccountCode { get; set; }

    [StringLength(150)]
    public string? LedgerAccountName { get; set; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal FundAmount { get; set; }

    [StringLength(100)]
    public string? CustodianUserId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>Solo al dar de alta: saldo inicial (movimiento OpeningBalance, sin póliza).</summary>
    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? OpeningBalance { get; set; }

    public DateTime? OpeningDate { get; set; }
}

public sealed class ManualTreasuryMovementRequest
{
    /// <summary>Deposit o Withdrawal.</summary>
    public TreasuryMovementKind Kind { get; set; } = TreasuryMovementKind.Deposit;

    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El importe debe ser mayor que cero.")]
    public decimal Amount { get; set; }

    public DateTime? MovementDate { get; set; }

    /// <summary>Obligatorio en cuentas USD: la póliza se registra en MXN.</summary>
    [Range(typeof(decimal), "0.0001", "1000", ErrorMessage = "El tipo de cambio debe ser mayor que cero.")]
    public decimal? ExchangeRate { get; set; }

    [StringLength(60)]
    public string? Reference { get; set; }

    [Required(ErrorMessage = "Describe el movimiento."), StringLength(300, MinimumLength = 5)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Cuenta contable contra la que se registra (p. ej. 701.xx comisiones bancarias, 702.xx intereses).</summary>
    [Required(ErrorMessage = "Indica la cuenta contable de contrapartida."), StringLength(20, MinimumLength = 3)]
    public string CounterpartAccountCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indica el nombre de la cuenta de contrapartida."), StringLength(150, MinimumLength = 3)]
    public string CounterpartAccountName { get; set; } = string.Empty;
}

public sealed class TreasuryTransferRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la cuenta de origen.")]
    public int FromAccountId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la cuenta de destino.")]
    public int ToAccountId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El importe debe ser mayor que cero.")]
    public decimal Amount { get; set; }

    public DateTime? MovementDate { get; set; }

    [StringLength(60)]
    public string? Reference { get; set; }

    [StringLength(300)]
    public string? Description { get; set; }
}

public sealed class ReverseTreasuryMovementRequest
{
    [Required(ErrorMessage = "Indica el motivo de la reversa."), StringLength(500, MinimumLength = 10, ErrorMessage = "El motivo debe tener entre 10 y 500 caracteres.")]
    public string Reason { get; set; } = string.Empty;
}

public sealed record TreasuryAccountResponse(
    int Id,
    string Code,
    string Name,
    string Kind,
    int? WarehouseId,
    string? WarehouseName,
    string Currency,
    string? BankName,
    string? MaskedBankAccount,
    string LedgerAccountCode,
    string LedgerAccountName,
    decimal FundAmount,
    decimal Balance,
    decimal SuggestedReplenishment,
    string? CustodianUserId,
    string? Notes,
    bool IsActive,
    DateTime? LastMovementDate,
    int UnreconciledMovements);

public sealed record TreasuryMovementResponse(
    int Id,
    string Folio,
    int TreasuryAccountId,
    string AccountName,
    DateTime MovementDate,
    string Kind,
    decimal Amount,
    decimal BalanceAfter,
    string Currency,
    string? Reference,
    string Description,
    string? CounterpartAccountCode,
    string? SourceType,
    int? SourceId,
    Guid? TransferGroup,
    int? ReversalOfId,
    bool IsReversed,
    int? BankStatementLineId,
    string? AccountingEntryFolio,
    string CreatedByUserId,
    DateTime CreatedAtUtc);

public sealed record TreasuryLedgerResponse(
    TreasuryAccountResponse Account,
    DateTime From,
    DateTime To,
    decimal OpeningBalance,
    decimal Inflows,
    decimal Outflows,
    decimal ClosingBalance,
    IReadOnlyList<TreasuryMovementResponse> Movements);

public sealed record TreasuryTransferResponse(TreasuryMovementResponse Out, TreasuryMovementResponse In);

// ---------------------------------------------------------------- Gastos

public sealed class UpsertExpenseCategoryRequest
{
    [Required, StringLength(20, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indica la cuenta contable."), StringLength(20, MinimumLength = 3)]
    public string LedgerAccountCode { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 3)]
    public string LedgerAccountName { get; set; } = string.Empty;

    public bool IsDeductible { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed record ExpenseCategoryResponse(int Id, string Code, string Name, string LedgerAccountCode, string LedgerAccountName, bool IsDeductible, bool IsActive);

/// <summary>
/// Alta o edición (solo en borrador) de un gasto. Con Xml se toman del CFDI el emisor, el UUID, la moneda y los
/// importes; sin Xml se capturan a mano y el gasto no es deducible (el IVA se suma al gasto).
/// </summary>
public sealed class UpsertExpenseRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal.")]
    public int WarehouseId { get; set; }

    public int? DepartmentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la categoría.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Describe el gasto."), StringLength(500, MinimumLength = 5)]
    public string Description { get; set; } = string.Empty;

    public DateTime? ExpenseDate { get; set; }

    [StringLength(250)]
    public string? PayeeName { get; set; }

    [StringLength(20)]
    public string? PayeeRfc { get; set; }

    [StringLength(3)]
    public string? Currency { get; set; }

    [Range(typeof(decimal), "0.0001", "1000", ErrorMessage = "El tipo de cambio debe ser mayor que cero.")]
    public decimal? ExchangeRate { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? Subtotal { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? TaxAmount { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? WithheldVat { get; set; }

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal? WithheldIsr { get; set; }

    [StringLength(SupplierCfdiLimits.MaxXmlLength)]
    public string? Xml { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class ExpenseDecisionRequest
{
    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class PayExpenseRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la cuenta de tesorería.")]
    public int TreasuryAccountId { get; set; }

    [StringLength(60)]
    public string? PaymentReference { get; set; }

    public DateTime? PaymentDate { get; set; }
}

public sealed record ExpenseResponse(
    int Id,
    string Folio,
    int WarehouseId,
    string? WarehouseName,
    int? DepartmentId,
    string? DepartmentName,
    int CategoryId,
    string CategoryName,
    string Description,
    DateTime ExpenseDate,
    string PayeeName,
    string? PayeeRfc,
    string Currency,
    decimal ExchangeRate,
    decimal Subtotal,
    decimal TaxAmount,
    decimal WithheldVat,
    decimal WithheldIsr,
    decimal Total,
    decimal TotalMxn,
    string VoucherKind,
    string? Uuid,
    bool HasXml,
    bool HasAttachment,
    string? AttachmentFileName,
    bool IsDeductible,
    string Status,
    string RequiredApproval,
    DateTime? SubmittedAtUtc,
    string? SubmittedByUserId,
    string? ReviewedByUserId,
    DateTime? ReviewedAtUtc,
    string? ReviewNotes,
    int? TreasuryAccountId,
    string? TreasuryAccountName,
    string? PaymentReference,
    DateTime? PaidAtUtc,
    string? TreasuryMovementFolio,
    string? AccountingEntryFolio,
    string? Notes,
    string CreatedByUserId,
    DateTime CreatedAtUtc,
    string? CancellationReason,
    IReadOnlyList<string> AvailableActions);

// ---------------------------------------------------------------- Conciliación de cargos

public sealed class MatchTreasuryMovementsRequest
{
    [MinLength(1, ErrorMessage = "Selecciona al menos un movimiento de tesorería."), MaxLength(100)]
    public List<int> MovementIds { get; set; } = [];

    [StringLength(500)]
    public string? Notes { get; set; }
}

/// <summary>Movimiento de una cuenta bancaria en el periodo, con el renglón del estado de cuenta que lo concilia (si ya está).</summary>
public sealed record ReconcilableTreasuryMovement(
    int Id,
    string Folio,
    int TreasuryAccountId,
    string AccountName,
    DateTime MovementDate,
    string Kind,
    decimal Amount,
    string? Reference,
    string Description,
    int? BankStatementLineId);
