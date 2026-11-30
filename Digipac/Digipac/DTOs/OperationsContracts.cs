using System.ComponentModel.DataAnnotations;
using Digipac.Models;

namespace Digipac.DTOs;

// ---- Sucursales

public sealed class SaveBranchRequest
{
    [Required(ErrorMessage = "La clave es obligatoria."), StringLength(50, MinimumLength = 2, ErrorMessage = "La clave debe tener entre 2 y 50 caracteres.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Prefijo de folios (2–5, p. ej. MER). Vacío: se conserva el actual o se sugiere uno a partir de la clave.</summary>
    [RegularExpression("^[A-Za-z][A-Za-z0-9]{1,4}$", ErrorMessage = "El prefijo debe tener de 2 a 5 letras o dígitos y empezar con letra.")]
    public string? FolioPrefix { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(150, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 150 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "La dirección es obligatoria."), StringLength(500, MinimumLength = 5, ErrorMessage = "La dirección debe tener al menos 5 caracteres.")]
    public string Address { get; set; } = string.Empty;

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? State { get; set; }

    [RegularExpression(@"^\d{5}$", ErrorMessage = "El código postal debe tener 5 dígitos.")]
    public string? PostalCode { get; set; }

    /// <summary>Coordenadas base para ruteo (salida y regreso de las unidades).</summary>
    [Required(ErrorMessage = "Ubica la sucursal en el mapa: sus coordenadas se usan para el ruteo."), Range(-90, 90, ErrorMessage = "Latitud inválida.")]
    public decimal? Latitude { get; set; }

    [Required(ErrorMessage = "Ubica la sucursal en el mapa: sus coordenadas se usan para el ruteo."), Range(-180, 180, ErrorMessage = "Longitud inválida.")]
    public decimal? Longitude { get; set; }

    /// <summary>Serie de sus facturas de ingreso (A–Z, dígitos y guion; máx. 25).</summary>
    [Required(ErrorMessage = "Indica la serie fiscal de la sucursal."), RegularExpression(@"^[A-Za-z0-9-]{1,25}$", ErrorMessage = "La serie fiscal admite letras, dígitos y guion (máx. 25).")]
    public string InvoiceSerie { get; set; } = string.Empty;

    /// <summary>Almacén principal existente; null con CreateMainWarehouse = false usa la propia sucursal.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un almacén válido.")]
    public int? MainWarehouseId { get; set; }

    /// <summary>Crea también un almacén «{clave}-ALM» en la misma dirección y lo asocia como principal.</summary>
    public bool CreateMainWarehouse { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed record BranchResponse(
    int Id, string Code, string Name, string Address, string? City, string? State, string? PostalCode, decimal? Latitude, decimal? Longitude,
    string? InvoiceSerie, int? MainWarehouseId, string? MainWarehouseName, bool IsActive, int AssignedUsers, int StockItems,
    decimal SalesToday, int OpenCashCuts, string? FolioPrefix = null);

public sealed record BranchContextOption(int Id, string Code, string Name, int OperatingWarehouseId, bool IsActive);

public sealed record BranchContextResponse(bool CanSwitch, int? CurrentBranchId, IReadOnlyList<BranchContextOption> Branches);

// ---- Devoluciones y notas de crédito

public sealed class SalesReturnLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la partida a devolver.")]
    public int SalesOrderLineId { get; set; }

    [Range(typeof(decimal), "0.001", "1000000", ErrorMessage = "La cantidad a devolver debe ser mayor que cero.")]
    public decimal Quantity { get; set; }

    /// <summary>Good (regresa a existencia) o Damaged (va a cuarentena para revisión).</summary>
    public ReturnCondition Condition { get; set; } = ReturnCondition.Good;
}

public sealed class CreateSalesReturnRequest
{
    [Required(ErrorMessage = "Indica el motivo de la devolución."), StringLength(500, MinimumLength = 5, ErrorMessage = "Describe el motivo (mínimo 5 caracteres).")]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Cash, BankTransfer, CardReversal o CreditToReceivable.</summary>
    [Required, RegularExpression("^(Cash|BankTransfer|CardReversal|CreditToReceivable)$", ErrorMessage = "Selecciona una forma de reembolso válida.")]
    public string RefundMethod { get; set; } = "Cash";

    [StringLength(60)]
    public string? RefundReference { get; set; }

    /// <summary>Devuelve todo lo pendiente (cancelación de una venta ya cobrada).</summary>
    public bool ReturnAll { get; set; }

    /// <summary>Clave del catálogo ReturnReasonCodes (Defective, WrongItem, DamagedInTransit, CustomerChangedMind, Surplus, Other).</summary>
    [StringLength(30)]
    public string? ReasonCode { get; set; }

    /// <summary>Con ReturnAll: condición de todo lo devuelto.</summary>
    public ReturnCondition AllCondition { get; set; } = ReturnCondition.Good;

    public List<SalesReturnLineRequest> Lines { get; set; } = [];
}

public sealed record SalesReturnLineResponse(int SalesOrderLineId, int MaterialId, string SourceKey, string Description, decimal Quantity,
    decimal UnitPrice, decimal Subtotal, decimal TaxAmount, decimal Total, decimal RestockedQuantity, decimal ReleasedQuantity);

public sealed record SalesReturnResponse(
    int Id, string Folio, int DeliveryOrderId, string? OrderFolio, int WarehouseId, string Kind, string Reason,
    decimal Subtotal, decimal TaxAmount, decimal IepsAmount, decimal Total, decimal AppliedToReceivable, decimal RefundAmount,
    string RefundMethod, string? RefundReference, int? CreditNoteInvoiceId, string? CreditNoteStatus, string? CreditNoteUuid,
    string? RelatedUuid, DateTime CreatedAtUtc, string CreatedByUserId, IReadOnlyList<SalesReturnLineResponse> Lines);

public sealed record ReturnableLine(int SalesOrderLineId, int MaterialId, string SourceKey, string Description, string UnitOfMeasure,
    decimal Sold, decimal Returned, decimal Returnable, decimal UnitPrice, decimal TaxRate);

public sealed record ReturnableSale(int DeliveryOrderId, string? Folio, string Customer, decimal Total, decimal AmountPaid, decimal ReturnedAmount,
    decimal RefundedAmount, decimal BalanceDue, string? InvoiceStatus, string? InvoiceUuid, bool IsCredit, IReadOnlyList<ReturnableLine> Lines,
    IReadOnlyList<SalesReturnResponse> Returns);

// ---- Conciliación bancaria

public sealed class BankStatementLineRequest
{
    [Required, StringLength(10)]
    public string Date { get; set; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 1)]
    public string Description { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Reference { get; set; }

    public decimal Amount { get; set; }
}

public sealed class ImportBankStatementRequest
{
    [Required(ErrorMessage = "Indica la cuenta bancaria."), StringLength(40, MinimumLength = 2)]
    public string BankAccount { get; set; } = string.Empty;

    /// <summary>Movimientos ya parseados (el front lee el CSV del banco: fecha, descripción, referencia, importe).</summary>
    [MinLength(1, ErrorMessage = "El estado de cuenta no trae movimientos.")]
    public List<BankStatementLineRequest> Lines { get; set; } = [];
}

public sealed record ImportBankStatementResponse(int Imported, int Duplicates, int Skipped, int AutoMatched);

public sealed class MatchBankLineRequest
{
    [MinLength(1, ErrorMessage = "Selecciona al menos un cobro.")]
    public List<int> SalesPaymentIds { get; set; } = [];

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class IgnoreBankLineRequest
{
    [Required(ErrorMessage = "Indica por qué se excluye el movimiento."), StringLength(500, MinimumLength = 3)]
    public string Notes { get; set; } = string.Empty;
}

public sealed record BankLineResponse(int Id, string BankAccount, DateTime PostedDate, string Description, string? Reference, decimal Amount,
    string Status, decimal Difference, string? Notes, IReadOnlyList<int> SalesPaymentIds, DateTime? MatchedAtUtc, string? MatchedByUserId,
    IReadOnlyList<int>? TreasuryMovementIds = null);

public sealed record ReconcilablePayment(int SalesPaymentId, int DeliveryOrderId, string? OrderFolio, int? WarehouseId, string Instrument,
    decimal Amount, string? Reference, DateTime ReceivedAtUtc, bool IsRefund, int? BankStatementLineId);

public sealed record ReconciliationSummary(int ElectronicPayments, int Reconciled, int Pending, decimal ElectronicAmount, decimal ReconciledAmount,
    decimal PendingAmount, int UnmatchedBankLines, decimal UnmatchedBankAmount, decimal BankDifferences);

public sealed record ReconciliationResponse(DateTime From, DateTime To, ReconciliationSummary Summary, IReadOnlyList<BankLineResponse> BankLines,
    IReadOnlyList<ReconcilablePayment> Payments, PeriodCloseResponse? PeriodClose, IReadOnlyList<ReconcilableTreasuryMovement>? TreasuryMovements = null);

public sealed class ClosePeriodRequest
{
    [Range(2000, 2100)]
    public int Year { get; set; }

    [Range(1, 12)]
    public int Month { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed record PeriodCloseResponse(int Year, int Month, DateTime ClosedAtUtc, string ClosedByUserId, int ReconciledPayments,
    decimal ReconciledAmount, decimal BankDifferences, string? Notes);

// ---- Autorización de buró

public sealed class BureauConsentRequest
{
    /// <summary>Marca explícita: el cliente autorizó la consulta (formato firmado o aceptación digital).</summary>
    public bool Granted { get; set; }

    [Required(ErrorMessage = "Captura el folio de la autorización firmada o de la aceptación digital."), StringLength(100, MinimumLength = 3, ErrorMessage = "El folio de la autorización debe tener al menos 3 caracteres.")]
    public string Reference { get; set; } = string.Empty;

    [RegularExpression("^(Signed|Digital)$", ErrorMessage = "El canal debe ser Signed o Digital.")]
    public string Channel { get; set; } = "Signed";
}

public sealed record BureauConsentResponse(int Id, int CustomerId, string Reference, string Channel, DateTime GrantedAtUtc, string CapturedByUserId,
    DateTime ExpiresAtUtc, bool IsValid);
