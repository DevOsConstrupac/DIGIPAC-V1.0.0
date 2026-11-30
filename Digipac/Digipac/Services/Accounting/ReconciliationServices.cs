using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

/// <summary>
/// Conciliación de cobros electrónicos (tarjeta en terminal o en línea y SPEI) contra el estado de cuenta, y cierre
/// del periodo mensual: un mes solo se cierra cuando todos sus cobros electrónicos y depósitos están conciliados.
/// </summary>
public sealed class BankReconciliationService(AppDbContext db, IBusinessClock clock, ICurrentUser currentUser, ILogger<BankReconciliationService> logger)
{
    public static readonly PaymentInstrument[] ElectronicInstruments =
        [PaymentInstrument.CreditCard, PaymentInstrument.DebitCard, PaymentInstrument.Card, PaymentInstrument.BankTransfer];

    /// <summary>Margen de días entre el cobro y el depósito (las terminales liquidan al día siguiente hábil).</summary>
    public const int SettlementDaysBefore = 1;
    public const int SettlementDaysAfter = 4;

    /// <summary>Margen de días entre un movimiento de tesorería (pago, gasto, traspaso) y su cargo o abono en el banco.</summary>
    public const int TreasuryMatchDays = 3;

    private static readonly string[] DateFormats = ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy"];

    public async Task<ImportBankStatementResponse> ImportAsync(ImportBankStatementRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var account = request.BankAccount.Trim();
        var closed = await ClosedPeriodsAsync(cancellationToken);
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        var candidates = new List<BankStatementLine>();
        var skipped = 0;

        foreach (var line in request.Lines)
        {
            if (!DateTime.TryParseExact(line.Date.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || line.Amount == 0)
            {
                skipped++;
                continue;
            }

            if (closed.Contains((date.Year, date.Month)))
            {
                throw new ConflictException($"El periodo {date:MM/yyyy} ya está cerrado: no admite movimientos nuevos.", "period.closed");
            }

            var amount = Math.Round(line.Amount, 2);
            var reference = string.IsNullOrWhiteSpace(line.Reference) ? null : line.Reference.Trim();
            var description = line.Description.Trim();
            var basis = $"{account}|{date:yyyy-MM-dd}|{amount.ToString("0.00", CultureInfo.InvariantCulture)}|{reference}|{description}";
            // Dos depósitos idénticos el mismo día son movimientos distintos: se numeran por orden de aparición.
            var occurrence = occurrences[basis] = occurrences.GetValueOrDefault(basis) + 1;
            candidates.Add(new BankStatementLine
            {
                BankAccount = account,
                PostedDate = date.Date,
                Description = description.Length > 300 ? description[..300] : description,
                Reference = reference is { Length: > 100 } ? reference[..100] : reference,
                Amount = amount,
                Fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{basis}|{occurrence}"))),
                ImportedAtUtc = clock.UtcNow,
                ImportedByUserId = userId,
            });
        }

        var fingerprints = candidates.Select(item => item.Fingerprint).ToList();
        var existing = (await db.BankStatementLines.AsNoTracking().Where(item => fingerprints.Contains(item.Fingerprint))
            .Select(item => item.Fingerprint).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
        var fresh = candidates.Where(item => !existing.Contains(item.Fingerprint)).ToList();
        db.BankStatementLines.AddRange(fresh);
        await db.SaveChangesAsync(cancellationToken);

        var matched = await AutoMatchAsync(fresh.Select(item => item.Id).ToList(), cancellationToken);
        logger.LogInformation("Estado de cuenta {Account}: {Imported} movimientos nuevos, {Duplicates} repetidos, {Matched} conciliados automáticamente",
            account, fresh.Count, candidates.Count - fresh.Count, matched);
        return new ImportBankStatementResponse(fresh.Count, candidates.Count - fresh.Count, skipped, matched);
    }

    /// <summary>
    /// Conciliación automática 1 a 1: mismo importe (±0.01), fecha dentro del margen de liquidación y, si hay varios
    /// cobros posibles, el que comparte la referencia (autorización o clave de rastreo). Los ambiguos quedan para revisión.
    /// </summary>
    public async Task<int> AutoMatchAsync(IReadOnlyCollection<int>? lineIds, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var query = db.BankStatementLines.Include(item => item.Matches).Include(item => item.TreasuryMatches).Where(item => item.Status == BankLineStatus.Unmatched);
        if (lineIds is not null) query = query.Where(item => lineIds.Contains(item.Id));
        var lines = await query.OrderBy(item => item.PostedDate).ThenBy(item => item.Id).ToListAsync(cancellationToken);
        if (lines.Count == 0) return 0;

        var closed = await ClosedPeriodsAsync(cancellationToken);
        var fromUtc = CfdiService.BusinessDayStartUtc(lines.Min(item => item.PostedDate).AddDays(-SettlementDaysAfter), clock);
        var toUtc = CfdiService.BusinessDayStartUtc(lines.Max(item => item.PostedDate).AddDays(SettlementDaysBefore + 1), clock);
        var used = await db.BankMatches.Select(item => item.SalesPaymentId).ToListAsync(cancellationToken);
        var pool = await db.SalesPayments.AsNoTracking()
            .Where(item => ElectronicInstruments.Contains(item.Instrument) && item.ReceivedAtUtc >= fromUtc && item.ReceivedAtUtc < toUtc && !used.Contains(item.Id))
            .ToListAsync(cancellationToken);

        var matched = 0;
        foreach (var line in lines.Where(item => !closed.Contains((item.PostedDate.Year, item.PostedDate.Month))))
        {
            var options = pool.Where(payment => Math.Abs(payment.Amount - line.Amount) <= 0.01m && WithinSettlement(payment.ReceivedAtUtc, line.PostedDate)).ToList();
            var byReference = options.Where(payment => SharesReference(payment.Reference, line)).ToList();
            var choice = byReference.Count == 1 ? byReference[0] : options.Count == 1 ? options[0] : null;
            if (choice is null) continue;

            line.Matches.Add(new BankMatch { SalesPaymentId = choice.Id, Amount = choice.Amount });
            line.Status = BankLineStatus.Matched;
            line.Difference = line.Amount - choice.Amount;
            line.MatchedAtUtc = clock.UtcNow;
            line.MatchedByUserId = userId;
            pool.Remove(choice);
            matched++;
        }

        var remaining = lines.Where(item => item.Status == BankLineStatus.Unmatched && !closed.Contains((item.PostedDate.Year, item.PostedDate.Month))).ToList();
        if (remaining.Count > 0) matched += await AutoMatchTreasuryAsync(remaining, userId, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        return matched;
    }

    /// <summary>
    /// Cargos y abonos contra el libro de tesorería (cuentas bancarias): mismo importe con signo, fecha a ±3 días, la
    /// misma cuenta (últimos 4 dígitos si la cuenta los tiene) y, si hay varios, el que comparte la referencia.
    /// </summary>
    private async Task<int> AutoMatchTreasuryAsync(IReadOnlyList<BankStatementLine> lines, string userId, CancellationToken cancellationToken)
    {
        var from = lines.Min(item => item.PostedDate).AddDays(-TreasuryMatchDays);
        var to = lines.Max(item => item.PostedDate).AddDays(TreasuryMatchDays);
        var used = db.TreasuryBankMatches.Select(item => item.TreasuryMovementId);
        var pool = await db.TreasuryMovements.AsNoTracking().Include(item => item.TreasuryAccount)
            .Where(item => item.TreasuryAccount.Kind == TreasuryAccountKind.Bank && item.Kind != TreasuryMovementKind.OpeningBalance
                           && item.MovementDate >= from && item.MovementDate <= to && !used.Contains(item.Id))
            .ToListAsync(cancellationToken);

        var matched = 0;
        foreach (var line in lines)
        {
            var options = pool.Where(item => item.Amount == line.Amount && Math.Abs((item.MovementDate - line.PostedDate).TotalDays) <= TreasuryMatchDays
                                             && SameAccount(item.TreasuryAccount, line.BankAccount)).ToList();
            var byReference = options.Where(item => SharesReference(item.Reference, line)).ToList();
            var choice = byReference.Count == 1 ? byReference[0] : options.Count == 1 ? options[0] : null;
            if (choice is null) continue;

            line.TreasuryMatches.Add(new TreasuryBankMatch { TreasuryMovementId = choice.Id, Amount = choice.Amount });
            line.Status = BankLineStatus.Matched;
            line.Difference = 0m;
            line.MatchedAtUtc = clock.UtcNow;
            line.MatchedByUserId = userId;
            pool.Remove(choice);
            matched++;
        }

        return matched;
    }

    /// <summary>Concilia un cargo o abono contra uno o varios movimientos de cuentas bancarias de tesorería.</summary>
    public async Task<BankLineResponse> MatchTreasuryAsync(int lineId, MatchTreasuryMovementsRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var line = await db.BankStatementLines.Include(item => item.Matches).Include(item => item.TreasuryMatches)
                       .FirstOrDefaultAsync(item => item.Id == lineId, cancellationToken)
                   ?? throw new NotFoundException($"No existe el movimiento bancario #{lineId}.", "bank.line_not_found");
        await EnsureOpenAsync(line.PostedDate, cancellationToken);
        if (line.Status != BankLineStatus.Unmatched) throw new ConflictException("El movimiento ya está conciliado o excluido.", "bank.line_already_matched");

        var ids = request.MovementIds.Distinct().ToList();
        var movements = await db.TreasuryMovements.AsNoTracking().Include(item => item.TreasuryAccount).Where(item => ids.Contains(item.Id)).ToListAsync(cancellationToken);
        if (movements.Count != ids.Count) throw new NotFoundException("Alguno de los movimientos de tesorería no existe.", "bank.treasury_movement_not_found");
        if (movements.Any(item => item.TreasuryAccount.Kind != TreasuryAccountKind.Bank))
        {
            throw new BusinessRuleException("Solo se concilian movimientos de cuentas bancarias; la caja se valida con su arqueo.", "bank.treasury_not_bank");
        }

        if (await db.TreasuryBankMatches.AnyAsync(item => ids.Contains(item.TreasuryMovementId), cancellationToken))
        {
            throw new ConflictException("Alguno de los movimientos ya está conciliado con otro renglón del estado de cuenta.", "bank.treasury_already_matched");
        }

        var sum = movements.Sum(item => item.Amount);
        if (Math.Sign(sum) != Math.Sign(line.Amount))
        {
            throw new BusinessRuleException("Un cargo se concilia con salidas de tesorería y un abono con entradas.", "bank.sign_mismatch");
        }

        var difference = line.Amount - sum;
        if (Math.Abs(difference) > 0.01m && string.IsNullOrWhiteSpace(request.Notes))
        {
            throw new BadRequestException($"El movimiento difiere {difference:C} de tesorería: explica la diferencia (p. ej. comisión bancaria).", "bank.difference_notes_required");
        }

        foreach (var movement in movements) line.TreasuryMatches.Add(new TreasuryBankMatch { TreasuryMovementId = movement.Id, Amount = movement.Amount });
        line.Status = BankLineStatus.Matched;
        line.Difference = difference;
        line.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        line.MatchedAtUtc = clock.UtcNow;
        line.MatchedByUserId = userId;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(line);
    }

    private static bool SameAccount(TreasuryAccount account, string statementAccount)
    {
        if (string.IsNullOrWhiteSpace(account.BankAccount) || account.BankAccount.Length < 4) return true;
        return statementAccount.Replace(" ", string.Empty).Contains(account.BankAccount[^4..], StringComparison.Ordinal);
    }

    /// <summary>Concilia un depósito contra uno o varios cobros (p. ej. el lote diario de la terminal). La diferencia es la comisión.</summary>
    public async Task<BankLineResponse> MatchAsync(int lineId, MatchBankLineRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var line = await db.BankStatementLines.Include(item => item.Matches).FirstOrDefaultAsync(item => item.Id == lineId, cancellationToken)
                   ?? throw new NotFoundException($"No existe el movimiento bancario #{lineId}.", "bank.line_not_found");
        await EnsureOpenAsync(line.PostedDate, cancellationToken);
        if (line.Status != BankLineStatus.Unmatched) throw new ConflictException("El movimiento ya está conciliado o excluido.", "bank.line_already_matched");

        var ids = request.SalesPaymentIds.Distinct().ToList();
        var payments = await db.SalesPayments.AsNoTracking().Where(item => ids.Contains(item.Id)).ToListAsync(cancellationToken);
        if (payments.Count != ids.Count) throw new NotFoundException("Alguno de los cobros no existe.", "bank.payment_not_found");
        if (payments.Any(item => !ElectronicInstruments.Contains(item.Instrument)))
        {
            throw new BusinessRuleException("Solo se concilian cobros con tarjeta o transferencia; el efectivo se valida en el corte de caja.", "bank.not_electronic");
        }

        if (await db.BankMatches.AnyAsync(item => ids.Contains(item.SalesPaymentId), cancellationToken))
        {
            throw new ConflictException("Alguno de los cobros ya está conciliado con otro movimiento.", "bank.payment_already_matched");
        }

        var sum = payments.Sum(item => item.Amount);
        if (Math.Sign(sum) != Math.Sign(line.Amount))
        {
            throw new BusinessRuleException("Un depósito se concilia con cobros y un cargo con reembolsos.", "bank.sign_mismatch");
        }

        var difference = line.Amount - sum;
        if (Math.Abs(difference) > 0.01m && string.IsNullOrWhiteSpace(request.Notes))
        {
            throw new BadRequestException($"El movimiento difiere {difference:C} de los cobros: explica la diferencia (p. ej. comisión de la terminal).", "bank.difference_notes_required");
        }

        foreach (var payment in payments) line.Matches.Add(new BankMatch { SalesPaymentId = payment.Id, Amount = payment.Amount });
        line.Status = BankLineStatus.Matched;
        line.Difference = difference;
        line.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        line.MatchedAtUtc = clock.UtcNow;
        line.MatchedByUserId = userId;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(line);
    }

    public async Task<BankLineResponse> UnmatchAsync(int lineId, CancellationToken cancellationToken)
    {
        var line = await db.BankStatementLines.Include(item => item.Matches).Include(item => item.TreasuryMatches)
                       .FirstOrDefaultAsync(item => item.Id == lineId, cancellationToken)
                   ?? throw new NotFoundException($"No existe el movimiento bancario #{lineId}.", "bank.line_not_found");
        await EnsureOpenAsync(line.PostedDate, cancellationToken);
        db.BankMatches.RemoveRange(line.Matches);
        line.Matches.Clear();
        db.TreasuryBankMatches.RemoveRange(line.TreasuryMatches);
        line.TreasuryMatches.Clear();
        line.Status = BankLineStatus.Unmatched;
        line.Difference = 0m;
        line.Notes = null;
        line.MatchedAtUtc = null;
        line.MatchedByUserId = null;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(line);
    }

    public async Task<BankLineResponse> IgnoreAsync(int lineId, IgnoreBankLineRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var line = await db.BankStatementLines.Include(item => item.Matches).FirstOrDefaultAsync(item => item.Id == lineId, cancellationToken)
                   ?? throw new NotFoundException($"No existe el movimiento bancario #{lineId}.", "bank.line_not_found");
        await EnsureOpenAsync(line.PostedDate, cancellationToken);
        if (line.Status == BankLineStatus.Matched) throw new ConflictException("Desconcilia el movimiento antes de excluirlo.", "bank.line_already_matched");

        line.Status = BankLineStatus.Ignored;
        line.Notes = request.Notes.Trim();
        line.MatchedAtUtc = clock.UtcNow;
        line.MatchedByUserId = userId;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(line);
    }

    public async Task<ReconciliationResponse> GetAsync(DateTime? from, DateTime? to, int? warehouseId, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var start = (from ?? new DateTime(today.Year, today.Month, 1)).Date;
        var end = (to ?? today).Date;
        if (end < start) (start, end) = (end, start);
        var startUtc = CfdiService.BusinessDayStartUtc(start, clock);
        var endUtc = CfdiService.BusinessDayStartUtc(end.AddDays(1), clock);

        var paymentQuery = db.SalesPayments.AsNoTracking()
            .Where(item => ElectronicInstruments.Contains(item.Instrument) && item.ReceivedAtUtc >= startUtc && item.ReceivedAtUtc < endUtc);
        if (warehouseId is { } warehouse)
        {
            paymentQuery = paymentQuery.Where(item => db.DeliveryOrders.Any(order => order.Id == item.DeliveryOrderId && order.SalesWarehouseId == warehouse));
        }

        var payments = await paymentQuery.OrderBy(item => item.ReceivedAtUtc).ToListAsync(cancellationToken);
        var paymentIds = payments.Select(item => item.Id).ToList();
        var matches = await db.BankMatches.AsNoTracking().Where(item => paymentIds.Contains(item.SalesPaymentId))
            .ToDictionaryAsync(item => item.SalesPaymentId, item => item.BankStatementLineId, cancellationToken);
        var orderIds = payments.Select(item => item.DeliveryOrderId).Distinct().ToList();
        var orders = await db.DeliveryOrders.AsNoTracking().Where(item => orderIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => new { item.ExternalFolio, item.SalesWarehouseId }, cancellationToken);

        var lines = await db.BankStatementLines.AsNoTracking().Include(item => item.Matches).Include(item => item.TreasuryMatches)
            .Where(item => item.PostedDate >= start && item.PostedDate <= end)
            .OrderBy(item => item.PostedDate).ThenBy(item => item.Id).ToListAsync(cancellationToken);

        var treasuryMovements = await db.TreasuryMovements.AsNoTracking().Include(item => item.TreasuryAccount)
            .Where(item => item.TreasuryAccount.Kind == TreasuryAccountKind.Bank && item.Kind != TreasuryMovementKind.OpeningBalance
                           && item.MovementDate >= start && item.MovementDate <= end)
            .OrderBy(item => item.MovementDate).ThenBy(item => item.Id).Take(2000).ToListAsync(cancellationToken);
        var treasuryIds = treasuryMovements.Select(item => item.Id).ToList();
        var treasuryMatches = await db.TreasuryBankMatches.AsNoTracking().Where(item => treasuryIds.Contains(item.TreasuryMovementId))
            .ToDictionaryAsync(item => item.TreasuryMovementId, item => item.BankStatementLineId, cancellationToken);
        var treasuryRows = treasuryMovements.Select(item => new ReconcilableTreasuryMovement(item.Id, item.Folio, item.TreasuryAccountId, item.TreasuryAccount.Name,
            item.MovementDate, item.Kind.ToString(), item.Amount, item.Reference, item.Description,
            treasuryMatches.TryGetValue(item.Id, out var matchedLine) ? matchedLine : null)).ToList();

        var rows = payments.Select(item => new ReconcilablePayment(item.Id, item.DeliveryOrderId, orders.GetValueOrDefault(item.DeliveryOrderId)?.ExternalFolio,
            orders.GetValueOrDefault(item.DeliveryOrderId)?.SalesWarehouseId, item.Instrument.ToString(), item.Amount, item.Reference, item.ReceivedAtUtc,
            item.IsRefund, matches.TryGetValue(item.Id, out var lineId) ? lineId : null)).ToList();

        var reconciled = rows.Where(item => item.BankStatementLineId is not null).ToList();
        var unmatched = lines.Where(item => item.Status == BankLineStatus.Unmatched).ToList();
        var summary = new ReconciliationSummary(rows.Count, reconciled.Count, rows.Count - reconciled.Count, rows.Sum(item => item.Amount),
            reconciled.Sum(item => item.Amount), rows.Where(item => item.BankStatementLineId is null).Sum(item => item.Amount), unmatched.Count,
            unmatched.Sum(item => item.Amount), lines.Where(item => item.Status == BankLineStatus.Matched).Sum(item => item.Difference));

        var close = start.Year == end.Year && start.Month == end.Month
            ? await db.AccountingPeriodCloses.AsNoTracking().FirstOrDefaultAsync(item => item.Year == start.Year && item.Month == start.Month, cancellationToken)
            : null;
        return new ReconciliationResponse(start, end, summary, lines.Select(ToResponse).ToList(), rows, close is null ? null : ToResponse(close), treasuryRows);
    }

    /// <summary>Cierre mensual: exige cobros electrónicos y depósitos del mes conciliados (o excluidos con motivo).</summary>
    public async Task<PeriodCloseResponse> ClosePeriodAsync(ClosePeriodRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (await db.AccountingPeriodCloses.AnyAsync(item => item.Year == request.Year && item.Month == request.Month, cancellationToken))
        {
            throw new ConflictException($"El periodo {request.Month:00}/{request.Year} ya está cerrado.", "period.already_closed");
        }

        var first = new DateTime(request.Year, request.Month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        if (clock.Today < last)
        {
            throw new BusinessRuleException($"El periodo {request.Month:00}/{request.Year} se cierra a partir de su último día ({last:dd/MM/yyyy}).", "period.not_finished");
        }

        var report = await GetAsync(first, last, null, cancellationToken);
        if (report.Summary.Pending > 0 || report.Summary.UnmatchedBankLines > 0)
        {
            throw new BusinessRuleException(
                $"No se puede cerrar {request.Month:00}/{request.Year}: {report.Summary.Pending} cobro(s) electrónico(s) sin conciliar " +
                $"({report.Summary.PendingAmount:C}) y {report.Summary.UnmatchedBankLines} movimiento(s) bancario(s) sin identificar.",
                "period.unreconciled");
        }

        var close = new AccountingPeriodClose
        {
            Year = request.Year,
            Month = request.Month,
            ClosedAtUtc = clock.UtcNow,
            ClosedByUserId = userId,
            ReconciledPayments = report.Summary.Reconciled,
            ReconciledAmount = report.Summary.ReconciledAmount,
            BankDifferences = report.Summary.BankDifferences,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
        };
        db.AccountingPeriodCloses.Add(close);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Periodo {Month:00}/{Year} cerrado por {UserId}: {Count} cobros conciliados", request.Month, request.Year, userId, close.ReconciledPayments);
        return ToResponse(close);
    }

    private bool WithinSettlement(DateTime receivedAtUtc, DateTime postedDate)
    {
        var paid = clock.ToBusinessDate(receivedAtUtc);
        return postedDate >= paid.AddDays(-SettlementDaysBefore) && postedDate <= paid.AddDays(SettlementDaysAfter);
    }

    private static bool SharesReference(string? paymentReference, BankStatementLine line)
    {
        if (string.IsNullOrWhiteSpace(paymentReference)) return false;
        var reference = paymentReference.Trim();
        return (line.Reference?.Contains(reference, StringComparison.OrdinalIgnoreCase) ?? false)
               || line.Description.Contains(reference, StringComparison.OrdinalIgnoreCase)
               || (line.Reference is { Length: >= 4 } bankReference && reference.Contains(bankReference, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<HashSet<(int Year, int Month)>> ClosedPeriodsAsync(CancellationToken cancellationToken) =>
        (await db.AccountingPeriodCloses.AsNoTracking().Select(item => new { item.Year, item.Month }).ToListAsync(cancellationToken))
        .Select(item => (item.Year, item.Month)).ToHashSet();

    private async Task EnsureOpenAsync(DateTime date, CancellationToken cancellationToken)
    {
        if (await db.AccountingPeriodCloses.AnyAsync(item => item.Year == date.Year && item.Month == date.Month, cancellationToken))
        {
            throw new ConflictException($"El periodo {date:MM/yyyy} está cerrado: su conciliación ya no se modifica.", "period.closed");
        }
    }

    private static BankLineResponse ToResponse(BankStatementLine line) => new(line.Id, line.BankAccount, line.PostedDate, line.Description, line.Reference,
        line.Amount, line.Status.ToString(), line.Difference, line.Notes, line.Matches.Select(item => item.SalesPaymentId).ToList(), line.MatchedAtUtc, line.MatchedByUserId,
        line.TreasuryMatches.Select(item => item.TreasuryMovementId).ToList());

    private static PeriodCloseResponse ToResponse(AccountingPeriodClose close) => new(close.Year, close.Month, close.ClosedAtUtc, close.ClosedByUserId,
        close.ReconciledPayments, close.ReconciledAmount, close.BankDifferences, close.Notes);
}

/// <summary>
/// Autorización explícita del cliente para consultar su historial crediticio (Ley para Regular las Sociedades de
/// Información Crediticia): sin una autorización vigente no se consulta el buró.
/// </summary>
public sealed class BureauConsentService(AppDbContext db, IBusinessClock clock, ICurrentUser currentUser, IConfiguration configuration)
{
    /// <summary>Vigencia de la autorización (por omisión 3 años).</summary>
    public int ValidityDays => Math.Clamp(configuration.GetValue("CreditBureau:ConsentValidityDays", 1095), 1, 3650);

    public async Task<BureauConsentResponse> RecordAsync(int customerId, BureauConsentRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!request.Granted)
        {
            throw new BadRequestException("Marca que el cliente autorizó expresamente la consulta a su historial crediticio.", "credit.bureau_consent_required");
        }

        if (!await db.Customers.AnyAsync(item => item.Id == customerId, cancellationToken))
        {
            throw new NotFoundException($"No existe el cliente #{customerId}.", "customer.not_found");
        }

        var now = clock.UtcNow;
        var consent = new BureauConsent
        {
            CustomerId = customerId,
            Reference = request.Reference.Trim(),
            Channel = request.Channel,
            GrantedAtUtc = now,
            CapturedByUserId = userId,
            ExpiresAtUtc = now.AddDays(ValidityDays),
        };
        db.BureauConsents.Add(consent);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(consent, now);
    }

    public async Task<BureauConsentResponse?> CurrentAsync(int customerId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var consent = await db.BureauConsents.AsNoTracking()
            .Where(item => item.CustomerId == customerId && item.RevokedAtUtc == null && item.ExpiresAtUtc > now)
            .OrderByDescending(item => item.GrantedAtUtc).FirstOrDefaultAsync(cancellationToken);
        return consent is null ? null : ToResponse(consent, now);
    }

    public async Task<BureauConsentResponse> RequireAsync(int customerId, CancellationToken cancellationToken) =>
        await CurrentAsync(customerId, cancellationToken)
        ?? throw new BusinessRuleException(
            "Antes de consultar el buró registra la autorización explícita del cliente (folio, fecha y quién la capturó).",
            "credit.bureau_consent_required");

    private static BureauConsentResponse ToResponse(BureauConsent consent, DateTime now) => new(consent.Id, consent.CustomerId, consent.Reference, consent.Channel,
        consent.GrantedAtUtc, consent.CapturedByUserId, consent.ExpiresAtUtc, consent.RevokedAtUtc is null && consent.ExpiresAtUtc > now);
}
