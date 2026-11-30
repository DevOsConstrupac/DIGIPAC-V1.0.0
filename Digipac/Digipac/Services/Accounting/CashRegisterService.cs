using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

/// <summary>
/// Corte de caja diario por sucursal. Cada cobro queda ligado al corte abierto de su sucursal y día; al cerrar se
/// congela el arqueo y los cobros posteriores del mismo día abren un corte nuevo (Sequence + 1).
/// </summary>
public sealed class CashRegisterService(AppDbContext db, IBusinessClock clock, ICurrentUser currentUser, IConfiguration? configuration = null)
{
    /// <summary>Con true, cobrar exige que el cajero tenga su turno abierto (Etapa 4); false conserva el corte sucursal/día.</summary>
    public bool RequireOpenShift => configuration?.GetValue("CashRegister:RequireOpenShift", false) ?? false;

    /// <summary>Turno abierto del cajero en la sucursal (rastreado), o null.</summary>
    public async Task<CashRegisterCut?> OpenShiftAsync(string? cashierUserId, int warehouseId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(cashierUserId)) return null;
        return db.CashRegisterCuts.Local.FirstOrDefault(item => item.CashierUserId == cashierUserId && item.WarehouseId == warehouseId && item.Status == CashCutStatus.Open)
               ?? await db.CashRegisterCuts.FirstOrDefaultAsync(item => item.CashierUserId == cashierUserId && item.WarehouseId == warehouseId
                                                                         && item.Status == CashCutStatus.Open, cancellationToken);
    }

    /// <summary>Efectivo que debe haber en el cajón del turno: fondo + cobros en efectivo (los reembolsos son negativos) + ingresos − retiros.</summary>
    public async Task<decimal> ExpectedCashAsync(CashRegisterCut shift, CancellationToken cancellationToken)
    {
        var cash = await db.SalesPayments.Where(item => item.CashRegisterCutId == shift.Id && item.Instrument == PaymentInstrument.Cash)
            .SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0m;
        var movements = await db.CashMovements.Where(item => item.CashRegisterCutId == shift.Id)
            .SumAsync(item => (decimal?)(item.Kind == CashMovementKind.Deposit ? item.Amount : -item.Amount), cancellationToken) ?? 0m;
        return shift.OpeningFloat + cash + movements;
    }

    /// <summary>
    /// Abre el corte del día ANTES de la transacción de la venta. Si dos cajas cobran a la vez el primer ticket del día,
    /// una gana el índice único (sucursal, día, secuencia) y la otra usa ese mismo corte en lugar de perder la venta.
    /// Si el cajero tiene turno abierto no se crea corte de sucursal: el cobro irá a su turno.
    /// </summary>
    public async Task EnsureOpenCutAsync(int warehouseId, CancellationToken cancellationToken)
    {
        if (await db.CashRegisterCuts.AsNoTracking().AnyAsync(item => item.CashierUserId == currentUser.Id && item.WarehouseId == warehouseId
                                                                      && item.Status == CashCutStatus.Open, cancellationToken))
        {
            return;
        }

        if (RequireOpenShift)
        {
            throw new BusinessRuleException("Abre tu turno de caja antes de cobrar.", "cash.shift_required");
        }

        var date = clock.Today;
        if (await db.CashRegisterCuts.AsNoTracking().AnyAsync(item => item.WarehouseId == warehouseId && item.BusinessDate == date
                                                                      && item.CashierUserId == null && item.Status == CashCutStatus.Open, cancellationToken))
        {
            return;
        }

        var latest = await db.CashRegisterCuts.AsNoTracking()
            .Where(item => item.WarehouseId == warehouseId && item.BusinessDate == date)
            .OrderByDescending(item => item.Sequence)
            .FirstOrDefaultAsync(cancellationToken);

        var cut = new CashRegisterCut
        {
            WarehouseId = warehouseId,
            BusinessDate = date,
            Sequence = (latest?.Sequence ?? 0) + 1,
            Status = CashCutStatus.Open,
            OpenedAtUtc = clock.UtcNow,
        };
        db.CashRegisterCuts.Add(cut);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Otra caja lo abrió primero: AssignAsync lo encontrará en la base.
            db.Entry(cut).State = EntityState.Detached;
        }
    }

    /// <summary>
    /// Liga el cobro al turno abierto de quien cobra (si lo tiene) o, en modo compatible, al corte sucursal/día. El
    /// corte de sucursal ignora los turnos: la secuencia es compartida, pero un turno nunca recibe cobros de otro cajero.
    /// </summary>
    public async Task AssignAsync(SalesPayment payment, int warehouseId, CancellationToken cancellationToken)
    {
        if (await OpenShiftAsync(payment.ReceivedByUserId, warehouseId, cancellationToken) is { } shift)
        {
            payment.CashRegisterCut = shift;
            return;
        }

        if (RequireOpenShift)
        {
            throw new BusinessRuleException("Abre tu turno de caja antes de cobrar.", "cash.shift_required");
        }

        var date = clock.ToBusinessDate(payment.ReceivedAtUtc);

        var cut = db.CashRegisterCuts.Local
                      .Where(item => item.WarehouseId == warehouseId && item.BusinessDate == date && item.Status == CashCutStatus.Open && item.CashierUserId == null)
                      .MaxBy(item => item.Sequence)
                  ?? await db.CashRegisterCuts
                      .Where(item => item.WarehouseId == warehouseId && item.BusinessDate == date && item.CashierUserId == null)
                      .OrderByDescending(item => item.Sequence)
                      .FirstOrDefaultAsync(cancellationToken);

        if (cut is null || cut.Status != CashCutStatus.Open)
        {
            // La secuencia es por sucursal y día para todos los cortes (sucursal y turnos).
            var maxSequence = Math.Max(
                db.CashRegisterCuts.Local.Where(item => item.WarehouseId == warehouseId && item.BusinessDate == date).Select(item => item.Sequence).DefaultIfEmpty(0).Max(),
                await db.CashRegisterCuts.Where(item => item.WarehouseId == warehouseId && item.BusinessDate == date)
                    .MaxAsync(item => (int?)item.Sequence, cancellationToken) ?? 0);
            cut = new CashRegisterCut
            {
                WarehouseId = warehouseId,
                BusinessDate = date,
                Sequence = maxSequence + 1,
                Status = CashCutStatus.Open,
                OpenedAtUtc = clock.UtcNow,
            };
            db.CashRegisterCuts.Add(cut);
        }

        payment.CashRegisterCut = cut;
    }

    public async Task<DailyCashSummary> SummaryAsync(DateTime? from, DateTime? to, int? warehouseId, CancellationToken cancellationToken)
    {
        var start = (from ?? clock.Today).Date;
        var end = (to ?? start).Date;
        if (end < start) (start, end) = (end, start);

        var query = db.CashRegisterCuts.AsNoTracking().Where(item => item.BusinessDate >= start && item.BusinessDate <= end);
        if (warehouseId is { } id) query = query.Where(item => item.WarehouseId == id);

        var cuts = await query.OrderBy(item => item.BusinessDate).ThenBy(item => item.WarehouseId).ThenBy(item => item.Sequence)
            .ToListAsync(cancellationToken);
        var responses = await ToResponsesAsync(cuts, cancellationToken);

        var totals = new CashTotals(
            responses.Sum(item => item.Cash),
            responses.Sum(item => item.CreditCard),
            responses.Sum(item => item.DebitCard),
            responses.Sum(item => item.Transfer),
            responses.Sum(item => item.Wallet),
            responses.Sum(item => item.Total),
            responses.Sum(item => item.PaymentsCount));

        return new DailyCashSummary(start, end, responses, totals);
    }

    public async Task<CashCutResponse> CloseAsync(int id, CloseCashCutRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var cut = await db.CashRegisterCuts.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                  ?? throw new NotFoundException($"No existe el corte de caja #{id}.", "cashcut.not_found");

        if (cut.Status == CashCutStatus.Closed)
        {
            throw new ConflictException("El corte de caja ya está cerrado.", "cashcut.already_closed");
        }

        if (cut.IsShift)
        {
            throw new BusinessRuleException("Es un turno de caja: ciérralo con su arqueo desde Caja.", "cashcut.is_shift");
        }

        var totals = await TotalsAsync([cut.Id], cancellationToken);
        var own = totals.GetValueOrDefault(cut.Id, Empty);

        cut.CashTotal = own.Cash;
        cut.CreditCardTotal = own.CreditCard;
        cut.DebitCardTotal = own.DebitCard;
        cut.TransferTotal = own.Transfer;
        cut.WalletTotal = own.Wallet;
        cut.GrandTotal = own.Total;
        cut.PaymentsCount = own.PaymentsCount;
        cut.CountedCash = Math.Round(request.CountedCash, 2);
        cut.CashDifference = cut.CountedCash - cut.CashTotal;
        cut.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        cut.Status = CashCutStatus.Closed;
        cut.ClosedAtUtc = clock.UtcNow;
        cut.ClosedByUserId = userId;

        await db.SaveChangesAsync(cancellationToken);
        return (await ToResponsesAsync([cut], cancellationToken))[0];
    }

    private static readonly CashTotals Empty = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>Un corte cerrado usa su arqueo congelado; uno abierto se calcula en vivo con sus cobros.</summary>
    public async Task<List<CashCutResponse>> ToResponsesAsync(IReadOnlyList<CashRegisterCut> cuts, CancellationToken cancellationToken)
    {
        var openIds = cuts.Where(item => item.Status == CashCutStatus.Open).Select(item => item.Id).ToList();
        var live = await TotalsAsync(openIds, cancellationToken);
        var warehouseIds = cuts.Select(item => item.WarehouseId).Distinct().ToList();
        var names = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);

        return cuts.Select(cut =>
        {
            var totals = cut.Status == CashCutStatus.Open
                ? live.GetValueOrDefault(cut.Id, Empty)
                : new CashTotals(cut.CashTotal, cut.CreditCardTotal, cut.DebitCardTotal, cut.TransferTotal, cut.WalletTotal, cut.GrandTotal, cut.PaymentsCount);

            return new CashCutResponse(
                cut.Id, cut.WarehouseId, names.GetValueOrDefault(cut.WarehouseId, $"Almacén {cut.WarehouseId}"), cut.BusinessDate, cut.Sequence,
                cut.Status.ToString(), totals.Cash, totals.CreditCard, totals.DebitCard, totals.Transfer, totals.Wallet, totals.Total,
                totals.PaymentsCount, cut.CountedCash, cut.CashDifference, cut.OpenedAtUtc, cut.ClosedAtUtc, cut.ClosedByUserId, cut.Notes);
        }).ToList();
    }

    private async Task<Dictionary<int, CashTotals>> TotalsAsync(IReadOnlyCollection<int> cutIds, CancellationToken cancellationToken)
    {
        if (cutIds.Count == 0) return [];

        var rows = await db.SalesPayments.AsNoTracking()
            .Where(item => item.CashRegisterCutId != null && cutIds.Contains(item.CashRegisterCutId.Value))
            .GroupBy(item => new { CutId = item.CashRegisterCutId!.Value, item.Instrument })
            .Select(group => new { group.Key.CutId, group.Key.Instrument, Amount = group.Sum(item => item.Amount), Count = group.Count() })
            .ToListAsync(cancellationToken);

        return rows.GroupBy(row => row.CutId).ToDictionary(group => group.Key, group =>
        {
            decimal Sum(params PaymentInstrument[] instruments) => group.Where(row => instruments.Contains(row.Instrument)).Sum(row => row.Amount);
            return new CashTotals(
                Sum(PaymentInstrument.Cash),
                Sum(PaymentInstrument.CreditCard, PaymentInstrument.Card),
                Sum(PaymentInstrument.DebitCard),
                Sum(PaymentInstrument.BankTransfer),
                Sum(PaymentInstrument.ElectronicWallet),
                group.Sum(row => row.Amount),
                group.Sum(row => row.Count));
        });
    }
}
