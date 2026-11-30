using System.Globalization;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Accounting;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Commercial;

/// <summary>Catálogo de clientes y clasificación frecuente (verde) / no frecuente o nuevo (rojo).</summary>
public sealed class CustomerDirectoryService(AppDbContext db, IBusinessClock clock, ICurrentUser currentUser)
{
    /// <summary>Compras (ventas no canceladas) en los últimos 180 días para considerarse frecuente.</summary>
    public const int FrequentSalesThreshold = 3;
    public const int FrequencyWindowDays = 180;

    public static bool IsFrequent(bool? manualOverride, int salesInWindow) => manualOverride ?? salesInWindow >= FrequentSalesThreshold;

    public async Task<bool> IsFrequentAsync(int customerId, CancellationToken cancellationToken)
    {
        var overrideValue = await db.Customers.AsNoTracking().Where(item => item.Id == customerId).Select(item => item.FrequencyOverride).FirstOrDefaultAsync(cancellationToken);
        if (overrideValue is not null) return overrideValue.Value;
        var since = clock.UtcNow.AddDays(-FrequencyWindowDays);
        var sales = await db.DeliveryOrders.CountAsync(item => item.CustomerId == customerId && item.PaymentMethod != null
                                                              && item.Status != OrderStatus.Cancelled && item.CreatedAt >= since, cancellationToken);
        return sales >= FrequentSalesThreshold;
    }

    public async Task<IReadOnlyList<CustomerDirectoryItem>> ListAsync(string? search, string? classification, bool includeInactive, CancellationToken cancellationToken)
    {
        var query = db.Customers.AsNoTracking().AsQueryable();
        if (!includeInactive) query = query.Where(item => item.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.LegalName.Contains(term) || item.CustomerCode.Contains(term) || (item.TaxId != null && item.TaxId.Contains(term)));
        }

        var customers = await query.OrderBy(item => item.LegalName).Take(500).ToListAsync(cancellationToken);
        var items = await ToItemsAsync(customers, cancellationToken);
        return classification?.ToLowerInvariant() switch
        {
            "frequent" => items.Where(item => item.IsFrequent).ToList(),
            "notfrequent" => items.Where(item => !item.IsFrequent).ToList(),
            _ => items,
        };
    }

    public async Task<CustomerDirectoryItem> GetAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException($"No existe el cliente #{id}.", "customer.not_found");
        return (await ToItemsAsync([customer], cancellationToken))[0];
    }

    /// <summary>Datos de contacto y entrega. El crédito no se edita aquí: pasa por SolicitudesLineaCredito.</summary>
    public async Task<CustomerDirectoryItem> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException($"No existe el cliente #{id}.", "customer.not_found");
        customer.LegalName = request.LegalName.Trim();
        customer.ContactName = request.ContactName?.Trim() ?? customer.ContactName;
        customer.Phone = request.Phone?.Trim() ?? customer.Phone;
        customer.Email = request.Email?.Trim() ?? customer.Email;
        customer.DefaultDeliveryAddress = request.DefaultDeliveryAddress?.Trim() ?? customer.DefaultDeliveryAddress;
        customer.DefaultSector = request.DefaultSector?.Trim() ?? customer.DefaultSector;
        customer.IsActive = request.IsActive;
        customer.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Reclasificación manual (p. ej. clientes antiguos o amigos de la empresa sin historial en el sistema).</summary>
    public async Task<CustomerDirectoryItem> ReclassifyAsync(int id, ReclassifyCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException($"No existe el cliente #{id}.", "customer.not_found");
        if (request.IsFrequent is not null && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new BadRequestException("Indica el motivo de la reclasificación manual.", "customer.reclassify_reason_required");
        }

        customer.FrequencyOverride = request.IsFrequent;
        customer.FrequencyOverrideReason = request.IsFrequent is null ? null : $"{request.Reason!.Trim()} ({currentUser.Username ?? currentUser.Id})";
        customer.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    private async Task<List<CustomerDirectoryItem>> ToItemsAsync(IReadOnlyList<Customer> customers, CancellationToken cancellationToken)
    {
        var ids = customers.Select(item => item.Id).ToList();
        var since = clock.UtcNow.AddDays(-FrequencyWindowDays);
        var sales = await db.DeliveryOrders.AsNoTracking()
            .Where(item => item.CustomerId != null && ids.Contains(item.CustomerId.Value) && item.PaymentMethod != null && item.Status != OrderStatus.Cancelled)
            .Select(item => new { CustomerId = item.CustomerId!.Value, item.CreatedAt, item.Total })
            .ToListAsync(cancellationToken);
        var balances = await db.AccountsReceivable.AsNoTracking()
            .Where(item => item.CustomerId != null && ids.Contains(item.CustomerId.Value) && item.Status == ReceivableStatus.Open)
            .GroupBy(item => item.CustomerId!.Value).Select(group => new { group.Key, Balance = group.Sum(item => item.Balance) })
            .ToDictionaryAsync(item => item.Key, item => item.Balance, cancellationToken);
        var pending = await db.CreditLineRequests.AsNoTracking()
            .Where(item => ids.Contains(item.CustomerId) && item.Status == CreditLineRequestStatus.Pending)
            .GroupBy(item => item.CustomerId).Select(group => new { group.Key, Id = group.Max(item => item.Id) })
            .ToDictionaryAsync(item => item.Key, item => item.Id, cancellationToken);

        return customers.Select(customer =>
        {
            var recent = sales.Where(item => item.CustomerId == customer.Id && item.CreatedAt >= since).ToList();
            var last = sales.Where(item => item.CustomerId == customer.Id).Select(item => (DateTime?)item.CreatedAt).Max();
            return new CustomerDirectoryItem(
                customer.Id, customer.CustomerCode, customer.LegalName, customer.TaxId, customer.ContactName, customer.Phone, customer.Email,
                customer.DefaultDeliveryAddress, customer.DefaultSector, customer.IsActive, recent.Count, recent.Sum(item => item.Total), last,
                IsFrequent(customer.FrequencyOverride, recent.Count), customer.FrequencyOverride is null ? "Automatic" : "Manual",
                customer.FrequencyOverrideReason, customer.IsCreditCandidate, customer.CreditLimit, customer.CreditDays,
                balances.GetValueOrDefault(customer.Id), customer.LastBureauScore, customer.LastBureauAtUtc, pending.TryGetValue(customer.Id, out var p) ? p : null);
        }).ToList();
    }
}

/// <summary>
/// Historial crediticio ENTREGADO por el cliente (ya no se consulta el buró) + comportamiento interno → sugerencia de
/// línea (monto y plazo). Aceptar la sugerencia la aplica de inmediato; cualquier edición manual queda «Pendiente de
/// validación» hasta que Administración o Dirección la autorice (y quien la pidió no puede autorizarla).
/// </summary>
public sealed class CustomerCreditService(
    AppDbContext db,
    CreditPolicy policy,
    IBusinessClock clock,
    ICurrentUser currentUser,
    ILogger<CustomerCreditService> logger,
    CreditHistoryService histories)
{
    public static readonly string[] ApproverRoles = [AppRoles.Administrator, AppRoles.Direction];

    public static string RiskFor(int score, int minimum) => score < minimum ? "Red" : score < minimum + 80 ? "Yellow" : "Green";

    /// <summary>Sin historial o con dictamen desfavorable: rojo. Favorable sin score: amarillo. Con score: por score.</summary>
    public static string RiskFor(int? score, CreditHistoryVerdict? verdict, int minimum) => verdict switch
    {
        null or CreditHistoryVerdict.Unfavorable => "Red",
        _ => score is { } value ? RiskFor(value, minimum) : "Yellow",
    };

    /// <summary>
    /// Monto: 2 × compra mensual promedio de 12 meses (acotado al ingreso × razón de endeudamiento); sin historial, la mitad
    /// de la capacidad por ingreso. Se ajusta por score (Excelente 100 %, Bueno 75 %, Regular 50 %) y se redondea a miles.
    /// Plazo: 45 días con score ≥ 750 y ≥ 95 % de pagos a tiempo; 30 con score ≥ 680; 15 en otro caso.
    /// </summary>
    public static CreditSuggestion Suggest(CreditPolicy policy, int score, CustomerHistorySummary history, decimal? monthlyIncome, bool validRfc) =>
        Suggest(policy, score, CreditHistoryVerdict.Favorable, history, monthlyIncome, validRfc);

    /// <summary>
    /// Con historial entregado. Sin score (referencias, estados de cuenta) y dictamen favorable se usa el factor conservador
    /// del 50 % y plazo de 30 días si paga a tiempo (95 %+) o 15 si no. Sin historial vigente o desfavorable: no califica.
    /// </summary>
    public static CreditSuggestion Suggest(
        CreditPolicy policy, int? score, CreditHistoryVerdict? verdict, CustomerHistorySummary history, decimal? monthlyIncome, bool validRfc)
    {
        var reasons = new List<string>();
        if (!validRfc) reasons.Add("Sin RFC válido: el crédito (factura PPD) requiere el perfil fiscal del cliente.");
        if (verdict is null) reasons.Add("Falta el historial crediticio vigente: registra el documento que entregó el cliente.");
        else if (verdict == CreditHistoryVerdict.Unfavorable) reasons.Add("El dictamen del historial crediticio entregado es desfavorable.");
        if (score is { } low && low < policy.MinimumScore) reasons.Add($"Score {low} menor al mínimo de {policy.MinimumScore}.");
        if (history.MaxDaysOverdue > 30) reasons.Add($"Tiene saldo vencido de {history.MaxDaysOverdue} días con la empresa.");
        if (reasons.Count > 0) return new CreditSuggestion(false, 0m, 0, reasons);

        decimal? incomeCap = monthlyIncome is > 0 ? monthlyIncome.Value * policy.MaxDebtToIncomeRatio : null;
        var historyBase = history.AverageMonthlyPurchases * 2m;
        var raw = historyBase > 0
            ? (incomeCap is { } cap ? Math.Min(historyBase, cap) : historyBase)
            : (incomeCap ?? 0m) * 0.5m;
        var factor = score >= 750 ? 1m : score >= 680 ? 0.75m : 0.5m; // Sin score: 0.5 (conservador).
        var limit = Math.Max(0m, Math.Floor(raw * factor / 1000m) * 1000m - history.OpenBalance);
        limit = Math.Max(0m, Math.Floor(limit / 1000m) * 1000m);
        var days = score is null
            ? (history.PaidOnTimePercent >= 95m ? 30 : 15)
            : score >= 750 && history.PaidOnTimePercent >= 95m ? 45 : score >= 680 ? 30 : 15;

        if (limit <= 0)
        {
            reasons.Add(historyBase <= 0 && incomeCap is null
                ? "Sin historial de compras ni ingreso declarado: captura el ingreso mensual para calcular la línea."
                : "La capacidad calculada no alcanza para una línea de crédito.");
            return new CreditSuggestion(false, 0m, 0, reasons);
        }

        reasons.Add(score is { } shown
            ? $"Score {shown} ({CreditEvaluationService.ScoreBand(shown)}): {factor:P0} de la capacidad."
            : $"Historial sin score con dictamen favorable: {factor:P0} de la capacidad.");
        reasons.Add(historyBase > 0
            ? $"Compra mensual promedio {history.AverageMonthlyPurchases.ToString("C0", CultureInfo.GetCultureInfo("es-MX"))}; pagos a tiempo {history.PaidOnTimePercent:0}%."
            : "Cliente sin historial: se usa la mitad de su capacidad por ingreso.");
        return new CreditSuggestion(true, limit, days, reasons);
    }

    /// <summary>Línea sugerida con el historial crediticio vigente que entregó el cliente. No consulta el buró.</summary>
    public async Task<CreditReportResponse> CreditReportAsync(int customerId, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == customerId, cancellationToken)
                       ?? throw new NotFoundException($"No existe el cliente #{customerId}.", "customer.not_found");
        var rfc = customer.TaxId?.Trim().ToUpperInvariant();
        var validRfc = SatCatalogs.IsValidRfc(rfc) && !SatCatalogs.IsGenericRfc(rfc);
        var review = await histories.CurrentAsync(customer.Id, cancellationToken);
        var history = await HistoryAsync(customer.Id, cancellationToken);
        var suggestion = Suggest(policy, review?.Score, review?.Verdict, history, customer.DeclaredMonthlyIncome, validRfc);
        var now = clock.UtcNow;
        var band = review is null ? "Sin historial vigente"
            : review.Score is { } score ? CreditEvaluationService.ScoreBand(score) : "Sin score (dictamen del revisor)";

        return new CreditReportResponse(
            customer.Id, customer.LegalName, rfc, review?.Score, band, RiskFor(review?.Score, review?.Verdict, policy.MinimumScore), policy.MinimumScore,
            review is null ? null : CreditHistoryService.ToResponse(review, now, true), review?.ExternalMonthlyDebt ?? 0m, history, suggestion,
            customer.CreditLimit, customer.CreditDays, customer.IsCreditCandidate, now);
    }

    public async Task<CreditLineRequestResponse> RequestLineAsync(int customerId, RequestCreditLineRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var report = await CreditReportAsync(customerId, cancellationToken);
        var suggestion = report.Suggestion;
        var limit = Math.Round(request.Limit ?? suggestion.SuggestedLimit, 2);
        var days = request.Days ?? suggestion.SuggestedDays;
        var manual = limit != suggestion.SuggestedLimit || days != suggestion.SuggestedDays;
        if (manual && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new BadRequestException("Explica por qué se modifica la línea sugerida: Dirección la revisará.", "credit_line.reason_required");
        }

        if (!manual && !suggestion.Eligible)
        {
            throw new BusinessRuleException($"El cliente no califica para crédito: {string.Join(" ", suggestion.Reasons)}", "credit_line.not_eligible");
        }

        if (await db.CreditLineRequests.AnyAsync(item => item.CustomerId == customerId && item.Status == CreditLineRequestStatus.Pending, cancellationToken))
        {
            throw new ConflictException("El cliente ya tiene una solicitud pendiente de validación.", "credit_line.pending_exists");
        }

        var entity = new CreditLineRequest
        {
            CustomerId = customerId, Score = report.Score ?? 0, Eligible = suggestion.Eligible, SuggestedLimit = suggestion.SuggestedLimit,
            SuggestedDays = suggestion.SuggestedDays, RequestedLimit = limit, RequestedDays = days,
            Status = manual ? CreditLineRequestStatus.Pending : CreditLineRequestStatus.AutoApplied,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            RequestedByUserId = userId, RequestedAtUtc = clock.UtcNow,
        };
        db.CreditLineRequests.Add(entity);
        if (!manual)
        {
            await ApplyAsync(customerId, limit, days, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Línea de crédito para cliente {CustomerId}: {Status} {Limit:0.00} a {Days} días por {UserId}",
            customerId, entity.Status, limit, days, userId);
        return await ToResponseAsync(entity, cancellationToken);
    }

    /// <summary>Cambios de crédito capturados en el perfil fiscal: nunca se aplican directo, quedan pendientes.</summary>
    public async Task<CreditLineRequest?> QueueManualChangeAsync(Customer customer, bool candidate, decimal? limit, int days, CancellationToken cancellationToken)
    {
        var requestedLimit = candidate ? limit ?? 0m : 0m;
        var requestedDays = candidate ? days : 0;
        var currentLimit = customer.IsCreditCandidate ? customer.CreditLimit ?? 0m : 0m;
        var currentDays = customer.IsCreditCandidate ? customer.CreditDays : 0;
        if (requestedLimit == currentLimit && requestedDays == currentDays && candidate == customer.IsCreditCandidate) return null;

        var pending = await db.CreditLineRequests.FirstOrDefaultAsync(item => item.CustomerId == customer.Id && item.Status == CreditLineRequestStatus.Pending, cancellationToken);
        var entity = pending ?? new CreditLineRequest { CustomerId = customer.Id, Status = CreditLineRequestStatus.Pending };
        entity.Score = customer.LastBureauScore ?? 0;
        entity.RequestedLimit = requestedLimit;
        entity.RequestedDays = requestedDays;
        entity.Reason = "Cambio capturado en el perfil fiscal del cliente.";
        entity.RequestedByUserId = currentUser.RequireId();
        entity.RequestedAtUtc = clock.UtcNow;
        if (pending is null) db.CreditLineRequests.Add(entity);
        return entity;
    }

    public async Task<IReadOnlyList<CreditLineRequestResponse>> ListAsync(string? status, int? customerId, CancellationToken cancellationToken)
    {
        var query = db.CreditLineRequests.AsNoTracking().AsQueryable();
        if (customerId is { } id) query = query.Where(item => item.CustomerId == id);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CreditLineRequestStatus>(status, true, out var parsed)) query = query.Where(item => item.Status == parsed);
        var items = await query.OrderByDescending(item => item.Id).Take(200).ToListAsync(cancellationToken);
        var names = await NamesAsync(items.Select(item => item.CustomerId), cancellationToken);
        return items.Select(item => ToResponse(item, names.GetValueOrDefault(item.CustomerId, ""))).ToList();
    }

    public async Task<CreditLineRequestResponse> ReviewAsync(int requestId, bool approve, ReviewCreditLineRequest review, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!currentUser.IsInAnyRole(ApproverRoles))
        {
            throw new ForbiddenException("Solo Administración o Dirección autorizan líneas de crédito.", "credit_line.approver_required");
        }

        var entity = await db.CreditLineRequests.FirstOrDefaultAsync(item => item.Id == requestId, cancellationToken)
                     ?? throw new NotFoundException($"No existe la solicitud #{requestId}.", "credit_line.not_found");
        if (entity.Status != CreditLineRequestStatus.Pending) throw new ConflictException("La solicitud ya fue resuelta.", "credit_line.already_reviewed");
        if (entity.RequestedByUserId == userId) throw new ForbiddenException("Quien solicita la línea no puede autorizarla.", "credit_line.self_approval");
        if (!approve && string.IsNullOrWhiteSpace(review.Notes)) throw new BadRequestException("Indica el motivo del rechazo.", "credit_line.notes_required");

        entity.Status = approve ? CreditLineRequestStatus.Approved : CreditLineRequestStatus.Rejected;
        entity.ReviewedByUserId = userId;
        entity.ReviewedAtUtc = clock.UtcNow;
        entity.ReviewNotes = string.IsNullOrWhiteSpace(review.Notes) ? null : review.Notes.Trim();
        if (approve) await ApplyAsync(entity.CustomerId, entity.RequestedLimit, entity.RequestedDays, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Solicitud de línea {Id} {Status} por {UserId}", entity.Id, entity.Status, userId);
        return await ToResponseAsync(entity, cancellationToken);
    }

    public async Task<CustomerHistorySummary> HistoryAsync(int customerId, CancellationToken cancellationToken)
    {
        var since = clock.UtcNow.AddMonths(-12);
        var sales = await db.DeliveryOrders.AsNoTracking()
            .Where(item => item.CustomerId == customerId && item.PaymentMethod != null && item.Status != OrderStatus.Cancelled && item.CreatedAt >= since)
            .Select(item => new { item.CreatedAt, item.Total }).ToListAsync(cancellationToken);
        var receivables = await db.AccountsReceivable.AsNoTracking().Where(item => item.CustomerId == customerId).ToListAsync(cancellationToken);
        var paid = receivables.Where(item => item.Status == ReceivableStatus.Paid).ToList();
        var onTime = paid.Count(item => item.PaidAtUtc is { } at && clock.ToBusinessDate(at) <= item.DueDate.Date);
        var open = receivables.Where(item => item.Status == ReceivableStatus.Open).ToList();
        var today = clock.Today;
        var months = sales.Count == 0 ? 1 : Math.Max(1, (int)Math.Ceiling((clock.UtcNow - sales.Min(item => item.CreatedAt)).TotalDays / 30d));
        return new CustomerHistorySummary(
            sales.Count, sales.Sum(item => item.Total), Math.Round(sales.Sum(item => item.Total) / Math.Min(12, months), 2), paid.Count,
            paid.Count == 0 ? 100m : Math.Round(onTime * 100m / paid.Count, 1), open.Sum(item => item.Balance),
            open.Where(item => item.DueDate.Date < today).Sum(item => item.Balance),
            open.Select(item => Math.Max(0, (today - item.DueDate.Date).Days)).DefaultIfEmpty(0).Max());
    }

    private async Task ApplyAsync(int customerId, decimal limit, int days, CancellationToken cancellationToken)
    {
        // El plazo define si es candidato; monto 0 = candidato sin tope fijo (el buró fija el monto en cada evaluación),
        // igual que CreditLimit = null en el perfil fiscal. Plazo 0 = sin crédito.
        var customer = await db.Customers.FirstAsync(item => item.Id == customerId, cancellationToken);
        customer.IsCreditCandidate = days > 0;
        customer.CreditLimit = days > 0 && limit > 0 ? limit : null;
        customer.CreditDays = days > 0 ? days : policy.DefaultCreditDays;
        customer.UpdatedAtUtc = clock.UtcNow;
    }

    private async Task<Dictionary<int, string>> NamesAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var list = ids.Distinct().ToList();
        return await db.Customers.AsNoTracking().Where(item => list.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.LegalName, cancellationToken);
    }

    private async Task<CreditLineRequestResponse> ToResponseAsync(CreditLineRequest entity, CancellationToken cancellationToken) =>
        ToResponse(entity, (await NamesAsync([entity.CustomerId], cancellationToken)).GetValueOrDefault(entity.CustomerId, ""));

    private static CreditLineRequestResponse ToResponse(CreditLineRequest item, string name) => new(
        item.Id, item.CustomerId, name, item.Score, item.Eligible, item.SuggestedLimit, item.SuggestedDays, item.RequestedLimit, item.RequestedDays,
        item.Status.ToString(), item.Reason, item.RequestedByUserId, item.RequestedAtUtc, item.ReviewedByUserId, item.ReviewedAtUtc, item.ReviewNotes);
}
