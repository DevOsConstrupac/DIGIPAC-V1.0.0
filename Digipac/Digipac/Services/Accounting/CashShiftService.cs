using System.Text.Json;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public static class CashShiftActions
{
    public const string Movement = "movement";
    public const string Close = "close";
    public const string Approve = "approve";
}

/// <summary>
/// Caja por turno (sobre CORTECAJA): un turno abierto por cajero con su fondo inicial; ingresos y retiros parciales;
/// arqueo ciego por denominación al cerrar; efectivo esperado = fondo + cobros en efectivo − reembolsos + ingresos −
/// retiros; tarjeta y transferencia se comparan contra lo declarado. Si alguna diferencia supera el umbral
/// (CashRegister:DifferenceThresholdMxn, 200) se exige motivo y el turno espera la aprobación de un Supervisor, a quien
/// se avisa. Los cortes sucursal/día anteriores no cambian.
/// </summary>
public sealed class CashShiftService(
    AppDbContext db,
    ICurrentUser currentUser,
    IBusinessClock clock,
    IConfiguration configuration,
    TreasuryService treasury,
    AccountingPostingService accounting,
    INotificationService notifications)
{
    public const int ReasonMinLength = 10;

    /// <summary>Ven los totales en vivo de cualquier turno y aprueban diferencias (no el propio).</summary>
    private static readonly string[] Supervisors = [AppRoles.Supervisor, AppRoles.Administrator, AppRoles.Direction, AppRoles.IT];

    /// <summary>Consultan todos los turnos (sin aprobar).</summary>
    private static readonly string[] Readers = [AppRoles.Supervisor, AppRoles.Administrator, AppRoles.Direction, AppRoles.IT, AppRoles.Accounting];

    public decimal DifferenceThreshold => configuration.GetValue("CashRegister:DifferenceThresholdMxn", 200m);

    // ---------------------------------------------------------------- Consulta

    public async Task<CashShiftResponse?> CurrentAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var shift = await Query().FirstOrDefaultAsync(item => item.CashierUserId == userId && item.Status == CashCutStatus.Open, cancellationToken);
        return shift is null ? null : (await ToResponsesAsync([shift], cancellationToken))[0];
    }

    /// <summary>El cajero ve sus turnos; Supervisión y Contabilidad, todos (filtrables por sucursal y estatus).</summary>
    public async Task<IReadOnlyList<CashShiftResponse>> ListAsync(DateTime? from, DateTime? to, int? warehouseId, string? status, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var today = clock.Today;
        var start = (from ?? today.AddDays(-7)).Date;
        var end = (to ?? today).Date;
        var query = Query().Where(item => item.CashierUserId != null && item.BusinessDate >= start && item.BusinessDate <= end);
        if (!currentUser.IsInAnyRole(Readers)) query = query.Where(item => item.CashierUserId == userId);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = Enum.TryParse<CashCutStatus>(status, ignoreCase: true, out var parsed)
                ? query.Where(item => item.Status == parsed)
                : throw new BadRequestException($"Estatus desconocido: {status}.", "cash.invalid_status");
        }

        var shifts = await query.OrderByDescending(item => item.OpenedAtUtc).Take(300).ToListAsync(cancellationToken);
        return await ToResponsesAsync(shifts, cancellationToken);
    }

    public async Task<CashShiftResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var shift = await Query().FirstOrDefaultAsync(item => item.Id == id && item.CashierUserId != null, cancellationToken)
                    ?? throw new NotFoundException($"No existe el turno de caja #{id}.", "cash.shift_not_found");
        if (!currentUser.IsInAnyRole(Readers) && shift.CashierUserId != currentUser.Id)
        {
            throw new NotFoundException($"No existe el turno de caja #{id}.", "cash.shift_not_found");
        }

        return (await ToResponsesAsync([shift], cancellationToken))[0];
    }

    // ---------------------------------------------------------------- Flujo

    public async Task<CashShiftResponse> OpenAsync(OpenCashShiftRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!await db.Warehouses.AnyAsync(item => item.Id == request.WarehouseId, cancellationToken))
        {
            throw new NotFoundException($"No existe el almacén #{request.WarehouseId}.", "cash.warehouse_not_found");
        }

        if (await db.CashRegisterCuts.AnyAsync(item => item.CashierUserId == userId && item.Status == CashCutStatus.Open, cancellationToken))
        {
            throw new ConflictException("Ya tienes un turno abierto: ciérralo antes de abrir otro.", "cash.shift_already_open");
        }

        var date = clock.Today;
        var sequence = (await db.CashRegisterCuts.Where(item => item.WarehouseId == request.WarehouseId && item.BusinessDate == date)
            .MaxAsync(item => (int?)item.Sequence, cancellationToken) ?? 0) + 1;
        var shift = new CashRegisterCut
        {
            WarehouseId = request.WarehouseId,
            BusinessDate = date,
            Sequence = sequence,
            Status = CashCutStatus.Open,
            OpenedAtUtc = clock.UtcNow,
            CashierUserId = userId,
            OpenedByUserId = userId,
            OpeningFloat = Money(request.OpeningFloat),
            Notes = Clean(request.Notes),
        };
        db.CashRegisterCuts.Add(shift);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Otro corte tomó la misma secuencia o el cajero abrió en otra pestaña: se informa sin perder datos.
            db.Entry(shift).State = EntityState.Detached;
            throw new ConflictException("No se pudo abrir el turno (otro turno se abrió al mismo tiempo); intenta de nuevo.", "cash.shift_open_conflict");
        }

        return await GetAsync(shift.Id, cancellationToken);
    }

    public async Task<CashShiftResponse> AddMovementAsync(int id, CashMovementRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var shift = await TrackedAsync(id, cancellationToken);
        EnsureOperator(shift);
        if (shift.Status != CashCutStatus.Open) throw new ConflictException("El turno ya está cerrado.", "cash.shift_closed");

        var amount = Money(request.Amount);
        var movement = new CashMovement
        {
            CashRegisterCutId = shift.Id,
            Kind = request.Kind,
            Amount = amount,
            Reason = request.Reason.Trim(),
            Reference = Clean(request.Reference),
            CreatedByUserId = userId,
            CreatedAtUtc = clock.UtcNow,
        };

        if (request.Kind == CashMovementKind.Withdrawal)
        {
            var available = (await ExpectedAsync([shift], cancellationToken))[shift.Id].Expected;
            if (amount > available)
            {
                throw new BusinessRuleException($"En caja hay {available:0.00} MXN esperados: no alcanza para retirar {amount:0.00}.", "cash.insufficient");
            }
        }
        else if (request.TreasuryAccountId is not null)
        {
            throw new BadRequestException("La cuenta de tesorería solo aplica a retiros (sangrías).", "cash.treasury_on_deposit");
        }

        await using var transaction = await BeginAsync(cancellationToken);
        db.CashMovements.Add(movement);
        await db.SaveChangesAsync(cancellationToken);
        if (request.TreasuryAccountId is { } accountId)
        {
            var account = await treasury.RequireAccountAsync(accountId, Currencies.Mxn, cancellationToken);
            var entry = await treasury.RecordAsync(account, TreasuryMovementKind.Deposit, amount, clock.Today,
                $"Retiro de caja (turno #{shift.Id}): {movement.Reason}", movement.Reference, TreasurySources.CashShift, movement.Id, userId,
                cancellationToken: cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            movement.TreasuryAccountId = account.Id;
            movement.TreasuryMovementId = entry.Id;
            // El efectivo de la caja ya está en 101.01 (las ventas se contabilizan ahí): solo se mueve si la cuenta destino es otra.
            if (account.LedgerAccountCode != ChartOfAccounts.Cash.Code)
            {
                accounting.PostTreasuryManual(entry, TreasuryService.Ledger(account), ChartOfAccounts.Cash, amount, shift.WarehouseId, userId);
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Arqueo ciego y cierre. Con diferencia fuera de umbral queda en PendingApproval y se avisa a los Supervisores.</summary>
    public async Task<CashShiftResponse> CloseAsync(int id, CloseCashShiftRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var shift = await TrackedAsync(id, cancellationToken);
        EnsureOperator(shift);
        if (shift.Status != CashCutStatus.Open) throw new ConflictException("El turno ya está contado.", "cash.shift_closed");

        var counted = CountedTotal(request.Denominations);
        var totals = (await ExpectedAsync([shift], cancellationToken))[shift.Id];
        shift.CashTotal = totals.CashSales + totals.CashRefunds;
        shift.CreditCardTotal = totals.CreditCard;
        shift.DebitCardTotal = totals.DebitCard;
        shift.TransferTotal = totals.Transfer;
        shift.WalletTotal = totals.Wallet;
        shift.GrandTotal = totals.Total;
        shift.PaymentsCount = totals.Count;
        shift.ExpectedCash = totals.Expected;
        shift.CountedCash = counted;
        shift.CashDifference = counted - totals.Expected;
        shift.DeclaredCard = request.DeclaredCard is { } card ? Money(card) : null;
        shift.DeclaredTransfer = request.DeclaredTransfer is { } transfer ? Money(transfer) : null;
        shift.CardDifference = shift.DeclaredCard - (totals.CreditCard + totals.DebitCard);
        shift.TransferDifference = shift.DeclaredTransfer - totals.Transfer;

        var exceeds = Math.Abs(shift.CashDifference.Value) > DifferenceThreshold
                      || Math.Abs(shift.CardDifference ?? 0m) > DifferenceThreshold
                      || Math.Abs(shift.TransferDifference ?? 0m) > DifferenceThreshold;
        var reason = Clean(request.Reason);
        if (exceeds && (reason?.Length ?? 0) < ReasonMinLength)
        {
            throw new BadRequestException(
                $"La diferencia supera {DifferenceThreshold:0.00} MXN: explica el motivo (al menos {ReasonMinLength} caracteres). Un Supervisor aprobará el cierre.",
                "cash.difference_reason_required");
        }

        shift.DifferenceReason = reason;
        shift.Status = exceeds ? CashCutStatus.PendingApproval : CashCutStatus.Closed;
        shift.ClosedAtUtc = clock.UtcNow;
        shift.ClosedByUserId = userId;
        db.CashCounts.Add(new CashCount
        {
            CashRegisterCutId = shift.Id,
            DenominationsJson = JsonSerializer.Serialize(request.Denominations.Where(item => item.Value > 0).ToDictionary(item => item.Key, item => item.Value)),
            CountedTotal = counted,
            CountedByUserId = userId,
            CountedAtUtc = clock.UtcNow,
        });

        if (exceeds)
        {
            await notifications.QueueWarehouseNotificationAsync(shift.WarehouseId, [AppRoles.Supervisor], "Accounting", "CashShift", shift.Id,
                "Diferencia en corte de caja",
                $"El turno #{shift.Id} de {shift.CashierUserId} cerró con diferencia (efectivo {shift.CashDifference:0.00} MXN). Motivo: {reason}",
                "/cash-register", userId, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        if (exceeds) await notifications.PublishPendingAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<CashShiftResponse> ApproveAsync(int id, ApproveCashShiftRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var shift = await TrackedAsync(id, cancellationToken);
        if (shift.Status != CashCutStatus.PendingApproval) throw new ConflictException("El turno no espera aprobación.", "cash.shift_not_pending");
        if (!currentUser.IsInAnyRole(Supervisors))
        {
            throw new ForbiddenException("Las diferencias de caja las aprueba un Supervisor o Dirección.", "cash.not_approver");
        }

        if (shift.CashierUserId == userId)
        {
            throw new ForbiddenException("No puedes aprobar la diferencia de tu propio turno.", "cash.self_approval");
        }

        shift.Status = CashCutStatus.Closed;
        shift.ApprovedByUserId = userId;
        shift.ApprovedAtUtc = clock.UtcNow;
        shift.Notes = string.IsNullOrWhiteSpace(shift.Notes) ? request.Notes.Trim() : $"{shift.Notes} · Aprobación: {request.Notes.Trim()}";
        await notifications.CompleteOpenForEntityAsync("CashShift", shift.Id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    // ---------------------------------------------------------------- Cálculo

    /// <summary>Suma del arqueo; rechaza denominaciones desconocidas o piezas negativas.</summary>
    public static decimal CountedTotal(IReadOnlyDictionary<string, int> denominations)
    {
        var total = 0m;
        foreach (var (key, pieces) in denominations)
        {
            if (!MxnDenominations.All.TryGetValue(key, out var value))
            {
                throw new BadRequestException($"Denominación desconocida: {key}.", "cash.invalid_denomination");
            }

            if (pieces is < 0 or > 100_000) throw new BadRequestException($"Cantidad inválida de {key}.", "cash.invalid_pieces");
            total += value * pieces;
        }

        return Money(total);
    }

    private sealed record ShiftTotals(decimal CashSales, decimal CashRefunds, decimal CreditCard, decimal DebitCard, decimal Transfer, decimal Wallet,
        decimal Total, int Count, decimal Deposits, decimal Withdrawals, decimal Expected);

    private async Task<Dictionary<int, ShiftTotals>> ExpectedAsync(IReadOnlyList<CashRegisterCut> shifts, CancellationToken cancellationToken)
    {
        var ids = shifts.Select(item => item.Id).ToList();
        var payments = await db.SalesPayments.AsNoTracking()
            .Where(item => item.CashRegisterCutId != null && ids.Contains(item.CashRegisterCutId.Value))
            .Select(item => new { CutId = item.CashRegisterCutId!.Value, item.Instrument, item.Amount, item.IsRefund })
            .ToListAsync(cancellationToken);
        var movements = await db.CashMovements.AsNoTracking().Where(item => ids.Contains(item.CashRegisterCutId)).ToListAsync(cancellationToken);

        return shifts.ToDictionary(shift => shift.Id, shift =>
        {
            var own = payments.Where(item => item.CutId == shift.Id).ToList();
            decimal Sum(params PaymentInstrument[] instruments) => own.Where(item => instruments.Contains(item.Instrument)).Sum(item => item.Amount);
            var cashSales = own.Where(item => item.Instrument == PaymentInstrument.Cash && !item.IsRefund).Sum(item => item.Amount);
            var cashRefunds = own.Where(item => item.Instrument == PaymentInstrument.Cash && item.IsRefund).Sum(item => item.Amount);
            var deposits = movements.Where(item => item.CashRegisterCutId == shift.Id && item.Kind == CashMovementKind.Deposit).Sum(item => item.Amount);
            var withdrawals = movements.Where(item => item.CashRegisterCutId == shift.Id && item.Kind == CashMovementKind.Withdrawal).Sum(item => item.Amount);
            return new ShiftTotals(cashSales, cashRefunds, Sum(PaymentInstrument.CreditCard, PaymentInstrument.Card), Sum(PaymentInstrument.DebitCard),
                Sum(PaymentInstrument.BankTransfer), Sum(PaymentInstrument.ElectronicWallet), own.Sum(item => item.Amount), own.Count, deposits, withdrawals,
                Money(shift.OpeningFloat + cashSales + cashRefunds + deposits - withdrawals));
        });
    }

    private async Task<List<CashShiftResponse>> ToResponsesAsync(IReadOnlyList<CashRegisterCut> shifts, CancellationToken cancellationToken)
    {
        var totals = await ExpectedAsync(shifts, cancellationToken);
        var warehouseIds = shifts.Select(item => item.WarehouseId).Distinct().ToList();
        var names = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var movementIds = shifts.SelectMany(item => item.Movements).Where(item => item.TreasuryMovementId != null).Select(item => item.TreasuryMovementId!.Value).ToList();
        var treasuryFolios = (await db.TreasuryMovements.AsNoTracking().Where(item => movementIds.Contains(item.Id)).ToListAsync(cancellationToken))
            .ToDictionary(item => item.Id, item => item.Folio);
        var supervisor = currentUser.IsInAnyRole(Readers);

        return shifts.Select(shift =>
        {
            var own = totals[shift.Id];
            var mine = shift.CashierUserId == currentUser.Id;
            // Conteo ciego: el cajero no ve lo esperado ni los totales del sistema hasta entregar su arqueo.
            var blind = shift.Status == CashCutStatus.Open && !supervisor;
            var frozen = shift.Status != CashCutStatus.Open;
            var actions = new List<string>();
            if (shift.Status == CashCutStatus.Open && (mine || currentUser.IsInAnyRole(Supervisors))) actions.AddRange([CashShiftActions.Movement, CashShiftActions.Close]);
            if (shift.Status == CashCutStatus.PendingApproval && currentUser.IsInAnyRole(Supervisors) && !mine) actions.Add(CashShiftActions.Approve);
            var count = shift.Counts.OrderByDescending(item => item.CountedAtUtc).FirstOrDefault();
            return new CashShiftResponse(shift.Id, shift.WarehouseId, names.GetValueOrDefault(shift.WarehouseId, $"Almacén {shift.WarehouseId}"),
                shift.CashierUserId!, shift.BusinessDate, shift.Sequence, shift.Status.ToString(), blind, shift.OpeningFloat, shift.OpenedAtUtc, shift.ClosedAtUtc,
                own.Count, blind ? null : own.CashSales, blind ? null : own.CashRefunds, own.Deposits, own.Withdrawals,
                blind ? null : frozen ? shift.ExpectedCash : own.Expected, shift.CountedCash, shift.CashDifference,
                blind ? null : own.CreditCard + own.DebitCard, shift.DeclaredCard, shift.CardDifference,
                blind ? null : own.Transfer, shift.DeclaredTransfer, shift.TransferDifference, shift.DifferenceReason, shift.ApprovedByUserId,
                shift.ApprovedAtUtc, shift.Notes,
                count is null ? null : JsonSerializer.Deserialize<Dictionary<string, int>>(count.DenominationsJson),
                shift.Movements.OrderBy(item => item.Id).Select(item => new CashMovementResponse(item.Id, item.Kind.ToString(), item.Amount, item.Reason,
                    item.Reference, item.TreasuryAccountId, item.TreasuryMovementId is { } movementId ? treasuryFolios.GetValueOrDefault(movementId) : null,
                    item.CreatedByUserId, item.CreatedAtUtc)).ToList(),
                actions);
        }).ToList();
    }

    private void EnsureOperator(CashRegisterCut shift)
    {
        if (shift.CashierUserId != currentUser.Id && !currentUser.IsInAnyRole(Supervisors))
        {
            throw new ForbiddenException("Solo el cajero del turno (o un Supervisor) opera este turno.", "cash.not_owner");
        }
    }

    private IQueryable<CashRegisterCut> Query() =>
        db.CashRegisterCuts.AsNoTracking().Include(item => item.Movements).Include(item => item.Counts).AsSplitQuery();

    private async Task<CashRegisterCut> TrackedAsync(int id, CancellationToken cancellationToken) =>
        await db.CashRegisterCuts.Include(item => item.Movements).FirstOrDefaultAsync(item => item.Id == id && item.CashierUserId != null, cancellationToken)
        ?? throw new NotFoundException($"No existe el turno de caja #{id}.", "cash.shift_not_found");

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginAsync(CancellationToken cancellationToken) =>
        db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(cancellationToken) : null;

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
