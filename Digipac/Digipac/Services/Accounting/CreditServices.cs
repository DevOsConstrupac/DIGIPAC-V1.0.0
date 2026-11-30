using System.Globalization;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

/// <summary>Sección Credit de la configuración.</summary>
public sealed record CreditPolicy(int MinimumScore, decimal MaxDebtToIncomeRatio, int EvaluationValidityHours, int DefaultCreditDays, int DueSoonDays)
{
    public static readonly CreditPolicy Default = new(600, 1.0m, 24, 30, 7);

    public static CreditPolicy FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection("Credit");
        return new CreditPolicy(
            section.GetValue("MinimumScore", Default.MinimumScore),
            section.GetValue("MaxDebtToIncomeRatio", Default.MaxDebtToIncomeRatio),
            section.GetValue("EvaluationValidityHours", Default.EvaluationValidityHours),
            section.GetValue("DefaultCreditDays", Default.DefaultCreditDays),
            section.GetValue("DueSoonDays", Default.DueSoonDays));
    }
}

public sealed record CreditDecisionResult(CreditDecision Decision, decimal PaymentCapacity, decimal MaxApprovedAmount, IReadOnlyList<string> Reasons);

/// <summary>
/// Evaluación de crédito para una venta PPD. Ya NO consulta el buró: usa el historial crediticio que el cliente entregó y
/// que Contabilidad o Ventas revisaron (CreditHistoryService). Score opcional; sin score decide el dictamen del revisor
/// junto con la regla de capacidad de pago.
/// </summary>
public sealed class CreditEvaluationService(
    AppDbContext db,
    CreditPolicy policy,
    IBusinessClock clock,
    ICurrentUser currentUser,
    ILogger<CreditEvaluationService> logger,
    CreditHistoryService histories)
{
    private static readonly CultureInfo Mx = CultureInfo.GetCultureInfo("es-MX");

    /// <summary>
    /// Regla de endeudamiento: capacidad = ingreso mensual × razón máxima − saldo abierto en CxC − deuda externa,
    /// acotada por el límite de crédito del cliente. Con la razón por omisión (1.0), un ingreso de $90,000 no
    /// alcanza para financiar $100,000: se limita a $90,000 y el resto debe cubrirse con anticipo.
    /// </summary>
    public static CreditDecisionResult Decide(
        CreditPolicy policy, int score, decimal monthlyIncome, decimal requested, decimal openBalance, decimal externalDebt, decimal? creditLimit) =>
        Decide(policy, score, CreditHistoryVerdict.Favorable, monthlyIncome, requested, openBalance, externalDebt, creditLimit);

    /// <summary>
    /// Con historial entregado: un dictamen desfavorable rechaza; un score (si lo hay) menor al mínimo rechaza; sin score,
    /// el dictamen favorable deja la decisión a la capacidad de pago.
    /// </summary>
    public static CreditDecisionResult Decide(
        CreditPolicy policy, int? score, CreditHistoryVerdict verdict, decimal monthlyIncome, decimal requested, decimal openBalance,
        decimal externalDebt, decimal? creditLimit)
    {
        var reasons = new List<string>();
        var capacity = monthlyIncome * policy.MaxDebtToIncomeRatio - openBalance - externalDebt;
        if (creditLimit is { } limit)
        {
            capacity = Math.Min(capacity, limit - openBalance);
        }

        capacity = Math.Max(0m, Math.Floor(capacity * 100m) / 100m);

        if (verdict == CreditHistoryVerdict.Unfavorable)
        {
            reasons.Add("El dictamen del historial crediticio entregado por el cliente es desfavorable.");
            return new CreditDecisionResult(CreditDecision.Rejected, capacity, 0m, reasons);
        }

        if (score is { } value && value < policy.MinimumScore)
        {
            reasons.Add($"Score crediticio {value} menor al mínimo de {policy.MinimumScore}.");
            return new CreditDecisionResult(CreditDecision.Rejected, capacity, 0m, reasons);
        }

        if (capacity <= 0)
        {
            reasons.Add(openBalance > 0
                ? $"Sin capacidad de pago disponible: el saldo abierto ({openBalance.ToString("C", Mx)}) ya agota la línea."
                : "Sin capacidad de pago disponible para el ingreso declarado.");
            return new CreditDecisionResult(CreditDecision.Rejected, 0m, 0m, reasons);
        }

        if (requested > capacity)
        {
            reasons.Add($"El monto solicitado ({requested.ToString("C", Mx)}) supera la capacidad de pago ({capacity.ToString("C", Mx)}). " +
                        $"Se aprueba hasta {capacity.ToString("C", Mx)}; la diferencia debe cubrirse con anticipo.");
            return new CreditDecisionResult(CreditDecision.Limited, capacity, capacity, reasons);
        }

        reasons.Add(score is { } shown
            ? $"Score {shown} y capacidad de pago {capacity.ToString("C", Mx)} suficientes."
            : $"Dictamen favorable sin score y capacidad de pago {capacity.ToString("C", Mx)} suficiente.");
        return new CreditDecisionResult(CreditDecision.Approved, capacity, requested, reasons);
    }

    public static string ScoreBand(int score) => score switch
    {
        >= 750 => "Excelente",
        >= 680 => "Bueno",
        >= 600 => "Regular",
        _ => "Deficiente",
    };

    public async Task<CreditEvaluationResponse> EvaluateAsync(CreditEvaluationRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var customer = await db.Customers.FirstOrDefaultAsync(item => item.Id == request.CustomerId && item.IsActive, cancellationToken)
                       ?? throw new NotFoundException("El cliente no existe o está inactivo.", "customer.not_found");

        if (!customer.IsCreditCandidate)
        {
            throw new BusinessRuleException(
                $"{customer.LegalName} no es candidato a crédito. Contabilidad debe habilitarlo en su perfil fiscal.", "credit.not_candidate");
        }

        var rfc = customer.TaxId?.Trim().ToUpperInvariant();
        if (!SatCatalogs.IsValidRfc(rfc) || SatCatalogs.IsGenericRfc(rfc))
        {
            throw new BusinessRuleException("El crédito (factura PPD) requiere el RFC válido del cliente en su perfil fiscal.", "credit.customer_without_rfc");
        }

        // Historial entregado por el cliente y revisado: sin uno vigente no se evalúa (ya no hay consulta automática al buró).
        var review = await histories.CurrentAsync(customer.Id, cancellationToken)
                     ?? throw new BusinessRuleException(
                         $"{customer.LegalName} no tiene un historial crediticio vigente. Registra en Clientes el documento que entregó " +
                         "(reporte de buró o Círculo de Crédito, referencias comerciales o estados de cuenta).", "credit.history_required");

        var income = Math.Round(request.DeclaredMonthlyIncome ?? customer.DeclaredMonthlyIncome ?? 0m, 2);
        if (income <= 0)
        {
            throw new BadRequestException("Captura el ingreso mensual comprobable del cliente.", "credit.income_required");
        }

        if (request.DeclaredMonthlyIncome is not null && customer.DeclaredMonthlyIncome != income)
        {
            customer.DeclaredMonthlyIncome = income;
            customer.UpdatedAtUtc = clock.UtcNow;
        }

        var openBalance = await db.AccountsReceivable
            .Where(item => item.CustomerId == customer.Id && item.Status == ReceivableStatus.Open)
            .SumAsync(item => (decimal?)item.Balance, cancellationToken) ?? 0m;

        var requested = Math.Round(request.RequestedAmount, 2);
        var result = Decide(policy, review.Score, review.Verdict, income, requested, openBalance, review.ExternalMonthlyDebt, customer.CreditLimit);
        var label = CreditHistoryService.Label(review.DocumentType);
        var traceability = $"Historial: {label} {review.DocumentReference} del {review.ReportDate:dd/MM/yyyy}, dictamen " +
                           $"{CreditHistoryService.VerdictLabel(review.Verdict)}, revisó {review.ReviewedByUserId}";

        var now = clock.UtcNow;
        var evaluation = new CreditEvaluation
        {
            CustomerId = customer.Id,
            RequestedAmount = requested,
            DeclaredMonthlyIncome = income,
            Score = review.Score ?? 0,
            MinimumScore = policy.MinimumScore,
            BureauProvider = Truncate($"Historial entregado · {label}", 60),
            BureauReference = Truncate(review.DocumentReference, 60),
            ExternalDebt = review.ExternalMonthlyDebt,
            CreditHistoryReviewId = review.Id,
            CurrentOpenBalance = openBalance,
            PaymentCapacity = result.PaymentCapacity,
            MaxApprovedAmount = result.MaxApprovedAmount,
            Decision = result.Decision,
            Reasons = Truncate(string.Join(" | ", result.Reasons) + " | " + traceability, 1000),
            EvaluatedByUserId = userId,
            EvaluatedAtUtc = now,
            ExpiresAtUtc = now.AddHours(policy.EvaluationValidityHours),
        };

        db.CreditEvaluations.Add(evaluation);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Evaluación de crédito {Id} para cliente {CustomerId}: {Decision}, score {Score}, solicitado {Requested:0.00}, aprobado {Approved:0.00}",
            evaluation.Id, customer.Id, result.Decision, review.Score?.ToString() ?? "sin score", requested, result.MaxApprovedAmount);

        return ToResponse(evaluation, customer.LegalName, policy);
    }

    /// <summary>Valida que la evaluación cubra el monto financiado y la marca como usada por la venta.</summary>
    public async Task<CreditEvaluation> RequireForSaleAsync(int? evaluationId, int customerId, decimal financedAmount, CancellationToken cancellationToken)
    {
        if (evaluationId is null)
        {
            throw new BusinessRuleException("La venta a crédito requiere una evaluación crediticia aprobada.", "credit.evaluation_required");
        }

        var evaluation = await db.CreditEvaluations.FirstOrDefaultAsync(item => item.Id == evaluationId, cancellationToken)
                         ?? throw new NotFoundException($"No existe la evaluación crediticia #{evaluationId}.", "credit.evaluation_not_found");

        if (evaluation.CustomerId != customerId)
        {
            throw new BusinessRuleException("La evaluación crediticia corresponde a otro cliente.", "credit.evaluation_customer_mismatch");
        }

        if (evaluation.Decision == CreditDecision.Rejected)
        {
            throw new BusinessRuleException($"El crédito fue rechazado: {evaluation.Reasons}", "credit.rejected");
        }

        if (evaluation.ConsumedByOrderId is not null)
        {
            throw new ConflictException($"La evaluación ya se usó en el pedido #{evaluation.ConsumedByOrderId}; evalúa de nuevo.", "credit.evaluation_used");
        }

        if (evaluation.ExpiresAtUtc <= clock.UtcNow)
        {
            throw new BusinessRuleException("La evaluación crediticia venció; evalúa de nuevo al cliente.", "credit.evaluation_expired");
        }

        if (financedAmount > evaluation.MaxApprovedAmount)
        {
            var missing = financedAmount - evaluation.MaxApprovedAmount;
            throw new BusinessRuleException(
                $"El monto a financiar ({financedAmount.ToString("C", Mx)}) supera lo aprobado ({evaluation.MaxApprovedAmount.ToString("C", Mx)}). " +
                $"Solicita un anticipo adicional de al menos {missing.ToString("C", Mx)}.",
                "credit.exceeds_approval");
        }

        return evaluation;
    }

    public static CreditEvaluationResponse ToResponse(CreditEvaluation evaluation, string customerName, CreditPolicy policy) => new(
        evaluation.Id,
        evaluation.CustomerId,
        customerName,
        evaluation.RequestedAmount,
        evaluation.DeclaredMonthlyIncome,
        evaluation.Score,
        evaluation.Score > 0 ? ScoreBand(evaluation.Score) : "Sin score (dictamen del revisor)",
        evaluation.MinimumScore,
        300,
        850,
        evaluation.PaymentCapacity,
        evaluation.CurrentOpenBalance,
        evaluation.ExternalDebt,
        evaluation.MaxApprovedAmount,
        evaluation.Decision.ToString(),
        evaluation.Reasons.Split(" | ", StringSplitOptions.RemoveEmptyEntries),
        evaluation.BureauProvider,
        evaluation.BureauReference,
        evaluation.EvaluatedAtUtc,
        evaluation.ExpiresAtUtc,
        policy.DefaultCreditDays,
        evaluation.Score > 0,
        evaluation.CreditHistoryReviewId);

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
}
