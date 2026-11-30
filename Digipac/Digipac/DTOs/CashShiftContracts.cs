using System.ComponentModel.DataAnnotations;
using Digipac.Models;

namespace Digipac.DTOs;

public sealed class OpenCashShiftRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal.")]
    public int WarehouseId { get; set; }

    [Range(typeof(decimal), "0", "999999", ErrorMessage = "El fondo inicial no puede ser negativo.")]
    public decimal OpeningFloat { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class CashMovementRequest
{
    public CashMovementKind Kind { get; set; } = CashMovementKind.Withdrawal;

    [Range(typeof(decimal), "0.01", "9999999", ErrorMessage = "El importe debe ser mayor que cero.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Indica el motivo."), StringLength(300, MinimumLength = 5)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Reference { get; set; }

    /// <summary>En un retiro: cuenta de tesorería (banco o fondo) que recibe el efectivo. Opcional.</summary>
    public int? TreasuryAccountId { get; set; }
}

/// <summary>Conteo ciego por denominación (clave de MxnDenominations → piezas) y lo declarado en tarjeta y transferencia.</summary>
public sealed class CloseCashShiftRequest
{
    public Dictionary<string, int> Denominations { get; set; } = [];

    [Range(typeof(decimal), "0", "999999999")]
    public decimal? DeclaredCard { get; set; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal? DeclaredTransfer { get; set; }

    /// <summary>Obligatorio si alguna diferencia supera el umbral (CashRegister:DifferenceThresholdMxn).</summary>
    [StringLength(500)]
    public string? Reason { get; set; }
}

public sealed class ApproveCashShiftRequest
{
    [Required(ErrorMessage = "Indica el motivo de la aprobación."), StringLength(500, MinimumLength = 10, ErrorMessage = "El motivo debe tener entre 10 y 500 caracteres.")]
    public string Notes { get; set; } = string.Empty;
}

public sealed record CashMovementResponse(int Id, string Kind, decimal Amount, string Reason, string? Reference, int? TreasuryAccountId,
    string? TreasuryMovementFolio, string CreatedByUserId, DateTime CreatedAtUtc);

/// <summary>
/// Turno de caja. Mientras está abierto, al cajero no se le muestran el efectivo esperado ni los totales del sistema
/// (conteo ciego): esos campos llegan en null y Blind = true.
/// </summary>
public sealed record CashShiftResponse(
    int Id,
    int WarehouseId,
    string WarehouseName,
    string CashierUserId,
    DateTime BusinessDate,
    int Sequence,
    string Status,
    bool Blind,
    decimal OpeningFloat,
    DateTime OpenedAtUtc,
    DateTime? ClosedAtUtc,
    int PaymentsCount,
    decimal? CashSales,
    decimal? CashRefunds,
    decimal Deposits,
    decimal Withdrawals,
    decimal? ExpectedCash,
    decimal? CountedCash,
    decimal? CashDifference,
    decimal? SystemCard,
    decimal? DeclaredCard,
    decimal? CardDifference,
    decimal? SystemTransfer,
    decimal? DeclaredTransfer,
    decimal? TransferDifference,
    string? DifferenceReason,
    string? ApprovedByUserId,
    DateTime? ApprovedAtUtc,
    string? Notes,
    IReadOnlyDictionary<string, int>? Denominations,
    IReadOnlyList<CashMovementResponse> Movements,
    IReadOnlyList<string> AvailableActions);
