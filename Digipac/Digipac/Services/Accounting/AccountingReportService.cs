using Digipac.Data;
using Digipac.DTOs;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public static class AgingRisk
{
    public const string Green = "Green";
    public const string Yellow = "Yellow";
    public const string Red = "Red";

    /// <summary>Verde: sin saldo vencido. Amarillo: vencido hasta 30 días. Rojo: vencido más de 30 días.</summary>
    public static string For(int maxDaysOverdue) => maxDaysOverdue switch
    {
        <= 0 => Green,
        <= 30 => Yellow,
        _ => Red,
    };
}

/// <summary>Reporte contable y fiscal del periodo: encabezado, ingresos, control CFDI, antigüedad CxC, recaudación y REP.</summary>
public sealed class AccountingReportService(
    AppDbContext db,
    CompanyFiscalProfile company,
    CashRegisterService cashRegister,
    IFacturacionPacService pac,
    IBusinessClock clock,
    ICurrentUser currentUser)
{
    public async Task<FiscalReport> BuildAsync(DateTime? from, DateTime? to, int? warehouseId, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var start = (from ?? new DateTime(today.Year, today.Month, 1)).Date;
        var end = (to ?? today).Date;
        if (end < start) (start, end) = (end, start);

        var startUtc = CfdiService.BusinessDayStartUtc(start, clock);
        var endUtc = CfdiService.BusinessDayStartUtc(end.AddDays(1), clock);

        var branch = warehouseId is { } id
            ? await db.Warehouses.AsNoTracking().Where(item => item.Id == id).Select(item => item.Code + " · " + item.Name).FirstOrDefaultAsync(cancellationToken) ?? $"Almacén {id}"
            : "Todas las sucursales";

        var header = new FiscalReportHeader(company.LegalName, company.Rfc, company.FiscalRegime, SatCatalogs.RegimeLabel(company.FiscalRegime),
            branch, start, end, clock.UtcNow, currentUser.Username ?? currentUser.Id ?? "sistema", pac.IsSandbox);

        return new FiscalReport(
            header,
            await IncomeAsync(startUtc, endUtc, warehouseId, cancellationToken),
            await CfdiAsync(startUtc, endUtc, warehouseId, cancellationToken),
            await AgingAsync(end < today ? end : today, warehouseId, cancellationToken),
            await CollectionsAsync(start, end, warehouseId, cancellationToken),
            await ComplementsAsync(startUtc, endUtc, warehouseId, cancellationToken));
    }

    private async Task<IncomeSummarySection> IncomeAsync(DateTime startUtc, DateTime endUtc, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.DeliveryOrders.AsNoTracking()
            .Where(item => item.PaymentMethod != null && item.Status != OrderStatus.Cancelled && item.CreatedAt >= startUtc && item.CreatedAt < endUtc);
        if (warehouseId is { } id) query = query.Where(item => item.SalesWarehouseId == id);

        var orders = await query.Select(item => new
        {
            item.Subtotal, item.DiscountAmount, item.DeliverySurcharge, item.TaxAmount, item.IepsAmount, item.Total, item.PaymentMethod,
        }).ToListAsync(cancellationToken);

        return new IncomeSummarySection(
            orders.Count,
            orders.Sum(item => item.Subtotal + item.DiscountAmount),
            orders.Sum(item => item.DiscountAmount),
            orders.Sum(item => item.Subtotal),
            orders.Sum(item => item.DeliverySurcharge),
            orders.Sum(item => item.TaxAmount),
            orders.Sum(item => item.IepsAmount),
            orders.Sum(item => item.Total),
            orders.Where(item => item.PaymentMethod != SalesPaymentMethod.Credit).Sum(item => item.Total),
            orders.Where(item => item.PaymentMethod == SalesPaymentMethod.Credit).Sum(item => item.Total));
    }

    private async Task<CfdiControlSection> CfdiAsync(DateTime startUtc, DateTime endUtc, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.CfdiInvoices.AsNoTracking().Where(item => item.CreatedAtUtc >= startUtc && item.CreatedAtUtc < endUtc);
        if (warehouseId is { } id) query = query.Where(item => item.WarehouseId == id);

        var invoices = await query.OrderBy(item => item.Id).ToListAsync(cancellationToken);
        var income = invoices.Where(item => item.Type == CfdiType.Income).ToList();
        var stamped = income.Where(item => item.Status == CfdiStatus.Stamped).ToList();

        return new CfdiControlSection(
            income.Count,
            stamped.Count(item => item.PaymentMethodCode == SatCatalogs.Pue),
            stamped.Count(item => item.PaymentMethodCode == SatCatalogs.Ppd),
            income.Count(item => item.Status == CfdiStatus.Cancelled),
            income.Count(item => item.Status == CfdiStatus.Pending),
            income.Count(item => item.Status == CfdiStatus.Error),
            stamped.Sum(item => item.Total),
            invoices.Count(item => item.Type == CfdiType.Payment && item.Status == CfdiStatus.Stamped),
            invoices.Select(item => new CfdiReportRow(item.Serie, item.Folio, item.CreatedAtUtc, item.Type == CfdiType.Income ? "Ingreso" : "Pago (REP)",
                item.PaymentMethodCode, item.ReceiverRfc, item.ReceiverName, item.Total, item.Status.ToString(), item.Uuid)).ToList());
    }

    private async Task<ReceivablesAgingSection> AgingAsync(DateTime asOf, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.AccountsReceivable.AsNoTracking().Where(item => item.Status == ReceivableStatus.Open && item.Balance > 0);
        if (warehouseId is { } id) query = query.Where(item => item.WarehouseId == id);
        var open = await query.ToListAsync(cancellationToken);

        var rows = open
            .GroupBy(item => new { item.CustomerId, item.CustomerName, item.CustomerRfc })
            .Select(group =>
            {
                decimal Bucket(Func<int, bool> predicate) => group.Where(item => predicate((asOf.Date - item.DueDate.Date).Days)).Sum(item => item.Balance);
                var maxOverdue = group.Max(item => Math.Max(0, (asOf.Date - item.DueDate.Date).Days));
                return new AgingRow(
                    group.Key.CustomerId, group.Key.CustomerName, group.Key.CustomerRfc, group.Count(),
                    Bucket(days => days <= 0), Bucket(days => days is >= 1 and <= 30), Bucket(days => days is >= 31 and <= 60),
                    Bucket(days => days is >= 61 and <= 90), Bucket(days => days > 90), group.Sum(item => item.Balance),
                    maxOverdue, AgingRisk.For(maxOverdue));
            })
            .OrderByDescending(row => row.MaxDaysOverdue).ThenByDescending(row => row.Total)
            .ToList();

        var totals = new AgingTotals(rows.Sum(row => row.Current), rows.Sum(row => row.Days1To30), rows.Sum(row => row.Days31To60),
            rows.Sum(row => row.Days61To90), rows.Sum(row => row.Over90), rows.Sum(row => row.Total));
        return new ReceivablesAgingSection(asOf, rows, totals);
    }

    private async Task<CollectionsSection> CollectionsAsync(DateTime start, DateTime end, int? warehouseId, CancellationToken cancellationToken)
    {
        var summary = await cashRegister.SummaryAsync(start, end, warehouseId, cancellationToken);
        return new CollectionsSection(summary.Totals, summary.Cuts);
    }

    private async Task<IReadOnlyList<PaymentComplementRow>> ComplementsAsync(DateTime startUtc, DateTime endUtc, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.CreditPayments.AsNoTracking().Include(item => item.AccountReceivable)
            .Where(item => item.PaidAtUtc >= startUtc && item.PaidAtUtc < endUtc);
        if (warehouseId is { } id) query = query.Where(item => item.AccountReceivable.WarehouseId == id);
        var payments = await query.OrderBy(item => item.PaidAtUtc).ToListAsync(cancellationToken);

        var receivableIds = payments.Select(item => item.AccountReceivableId).Distinct().ToList();
        var paymentIds = payments.Select(item => item.Id).ToList();
        var invoices = await db.CfdiInvoices.AsNoTracking()
            .Where(item => (item.Type == CfdiType.Income && item.AccountReceivableId != null && receivableIds.Contains(item.AccountReceivableId.Value))
                           || (item.Type == CfdiType.Payment && item.CreditPaymentId != null && paymentIds.Contains(item.CreditPaymentId.Value)))
            .ToListAsync(cancellationToken);

        return payments.Select(payment =>
        {
            var related = invoices.Where(item => item.Type == CfdiType.Income && item.AccountReceivableId == payment.AccountReceivableId)
                .OrderByDescending(item => item.Status != CfdiStatus.Cancelled).ThenByDescending(item => item.Id).FirstOrDefault();
            var rep = invoices.Where(item => item.Type == CfdiType.Payment && item.CreditPaymentId == payment.Id)
                .OrderByDescending(item => item.Status != CfdiStatus.Cancelled).ThenByDescending(item => item.Id).FirstOrDefault();
            return new PaymentComplementRow(
                payment.PaidAtUtc, payment.AccountReceivable.CustomerName, payment.AccountReceivable.CustomerRfc,
                related is null ? null : $"{related.Serie}-{related.Folio}", related?.Uuid, payment.PartialityNumber,
                payment.PreviousBalance, payment.Amount, payment.NewBalance, payment.PaymentFormCode,
                rep is null ? null : $"{rep.Serie}-{rep.Folio}", rep?.Uuid, rep?.Status.ToString());
        }).ToList();
    }
}
