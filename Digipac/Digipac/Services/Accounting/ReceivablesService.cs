using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public static class ReceivableSemaphores
{
    public const string Current = "Current";
    public const string DueSoon = "DueSoon";
    public const string Overdue = "Overdue";
    public const string Paid = "Paid";
    public const string Cancelled = "Cancelled";
}

public static class AgingBuckets
{
    public const string Current = "Current";
    public const string Days1To30 = "1-30";
    public const string Days31To60 = "31-60";
    public const string Days61To90 = "61-90";
    public const string Over90 = "90+";

    public static string For(int daysOverdue) => daysOverdue switch
    {
        <= 0 => Current,
        <= 30 => Days1To30,
        <= 60 => Days31To60,
        <= 90 => Days61To90,
        _ => Over90,
    };
}

public sealed class ReceivablesService(AppDbContext db, IBusinessClock clock, CreditPolicy policy)
{
    /// <summary>Vencimiento = día de negocio de la venta + días de crédito del cliente (30 por omisión).</summary>
    public static DateTime DueDateFor(DateTime businessDate, int creditDays) => businessDate.Date.AddDays(creditDays);

    public static string SemaphoreFor(ReceivableStatus status, DateTime dueDate, DateTime today, int dueSoonDays) => status switch
    {
        ReceivableStatus.Paid => ReceivableSemaphores.Paid,
        ReceivableStatus.Cancelled => ReceivableSemaphores.Cancelled,
        _ when today.Date > dueDate.Date => ReceivableSemaphores.Overdue,
        _ when (dueDate.Date - today.Date).TotalDays <= dueSoonDays => ReceivableSemaphores.DueSoon,
        _ => ReceivableSemaphores.Current,
    };

    public AccountReceivable CreateForCreditSale(DeliveryOrder order, Customer customer, CreditEvaluation evaluation)
    {
        var creditDays = customer.CreditDays > 0 ? customer.CreditDays : policy.DefaultCreditDays;
        var receivable = new AccountReceivable
        {
            DeliveryOrderId = order.Id,
            CustomerId = customer.Id,
            CustomerName = customer.LegalName,
            CustomerRfc = customer.TaxId,
            WarehouseId = order.SalesWarehouseId,
            CreditEvaluationId = evaluation.Id,
            OriginalAmount = order.Total,
            Balance = order.Total,
            IssuedAtUtc = order.CreatedAt,
            CreditDays = creditDays,
            DueDate = DueDateFor(clock.ToBusinessDate(order.CreatedAt), creditDays),
            Status = ReceivableStatus.Open,
        };

        db.AccountsReceivable.Add(receivable);
        return receivable;
    }

    /// <summary>Registra la parcialidad (ABONOSCREDITO) con saldo anterior e insoluto para el REP.</summary>
    public CreditPayment ApplyPayment(AccountReceivable receivable, SalesPayment payment)
    {
        if (receivable.Status != ReceivableStatus.Open)
        {
            throw new ConflictException("La cuenta por cobrar no está abierta.", "receivable.not_open");
        }

        if (payment.Amount > receivable.Balance)
        {
            throw new BusinessRuleException(
                $"El abono ({payment.Amount:0.00}) excede el saldo de la cuenta por cobrar ({receivable.Balance:0.00}).", "receivable.overpayment");
        }

        var previous = receivable.Balance;
        receivable.Balance = previous - payment.Amount;
        if (receivable.Balance <= 0)
        {
            receivable.Balance = 0;
            receivable.Status = ReceivableStatus.Paid;
            receivable.PaidAtUtc = payment.ReceivedAtUtc;
        }

        var credit = new CreditPayment
        {
            AccountReceivable = receivable,
            SalesPayment = payment,
            PartialityNumber = receivable.Payments.Count + 1,
            Amount = payment.Amount,
            PreviousBalance = previous,
            NewBalance = receivable.Balance,
            Instrument = payment.Instrument,
            PaymentFormCode = SatCatalogs.PaymentFormFor(payment.Instrument),
            Reference = payment.Reference,
            PaidAtUtc = payment.ReceivedAtUtc,
            ReceivedByUserId = payment.ReceivedByUserId,
        };

        receivable.Payments.Add(credit);
        return credit;
    }

    public async Task<ReceivablePage> ListAsync(string? status, string? semaphore, int? customerId, int? warehouseId, string? search, CancellationToken cancellationToken)
    {
        var query = db.AccountsReceivable.AsNoTracking().Include(item => item.Payments).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReceivableStatus>(status, true, out var parsed))
        {
            query = query.Where(item => item.Status == parsed);
        }
        else if (string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(item => item.Status == ReceivableStatus.Open);
        }

        if (customerId is { } customer) query = query.Where(item => item.CustomerId == customer);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.CustomerName.Contains(term) || (item.CustomerRfc != null && item.CustomerRfc.Contains(term)));
        }

        var items = await query.OrderBy(item => item.DueDate).Take(1000).ToListAsync(cancellationToken);
        var responses = await ToResponsesAsync(items, cancellationToken);

        if (!string.IsNullOrWhiteSpace(semaphore))
        {
            responses = responses.Where(item => string.Equals(item.Semaphore, semaphore, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var open = responses.Where(item => item.Status == nameof(ReceivableStatus.Open)).ToList();
        var summary = new ReceivablesSummary(
            open.Sum(item => item.Balance),
            open.Where(item => item.Semaphore == ReceivableSemaphores.Current).Sum(item => item.Balance),
            open.Where(item => item.Semaphore == ReceivableSemaphores.DueSoon).Sum(item => item.Balance),
            open.Where(item => item.Semaphore == ReceivableSemaphores.Overdue).Sum(item => item.Balance),
            open.Count,
            open.Count(item => item.Semaphore == ReceivableSemaphores.Overdue));

        return new ReceivablePage(responses, summary);
    }

    public async Task<ReceivableResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var receivable = await db.AccountsReceivable.AsNoTracking().Include(item => item.Payments)
                             .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                         ?? throw new NotFoundException($"No existe la cuenta por cobrar #{id}.", "receivable.not_found");
        return (await ToResponsesAsync([receivable], cancellationToken))[0];
    }

    public async Task<List<ReceivableResponse>> ToResponsesAsync(IReadOnlyList<AccountReceivable> items, CancellationToken cancellationToken)
    {
        var ids = items.Select(item => item.Id).ToList();
        var orderIds = items.Select(item => item.DeliveryOrderId).ToList();
        var paymentIds = items.SelectMany(item => item.Payments).Select(item => item.Id).ToList();

        var folios = await db.DeliveryOrders.AsNoTracking().Where(item => orderIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.ExternalFolio, cancellationToken);
        var invoices = await db.CfdiInvoices.AsNoTracking()
            .Where(item => item.Type == CfdiType.Income && item.AccountReceivableId != null && ids.Contains(item.AccountReceivableId.Value))
            .Select(item => new { item.Id, item.AccountReceivableId, item.Uuid, item.Status })
            .ToListAsync(cancellationToken);
        var complements = await db.CfdiInvoices.AsNoTracking()
            .Where(item => item.Type == CfdiType.Payment && item.CreditPaymentId != null && paymentIds.Contains(item.CreditPaymentId.Value)
                           && item.Status != CfdiStatus.Cancelled)
            .Select(item => new { item.Id, item.CreditPaymentId, item.Uuid, item.Status, item.LastError })
            .ToListAsync(cancellationToken);

        var today = clock.Today;
        return items.Select(item =>
        {
            var invoice = invoices.Where(row => row.AccountReceivableId == item.Id).OrderByDescending(row => row.Id).FirstOrDefault();
            var daysToDue = (int)(item.DueDate.Date - today).TotalDays;
            var overdue = item.Status == ReceivableStatus.Open ? Math.Max(0, -daysToDue) : 0;
            return new ReceivableResponse(
                item.Id, item.DeliveryOrderId, folios.GetValueOrDefault(item.DeliveryOrderId), item.CustomerId, item.CustomerName, item.CustomerRfc,
                item.WarehouseId, item.OriginalAmount, item.OriginalAmount - item.Balance, item.Balance, item.IssuedAtUtc, item.DueDate,
                item.CreditDays, daysToDue, overdue, SemaphoreFor(item.Status, item.DueDate, today, policy.DueSoonDays), AgingBuckets.For(overdue),
                item.Status.ToString(), invoice?.Id, invoice?.Uuid, invoice?.Status.ToString(),
                item.Payments.OrderBy(payment => payment.PartialityNumber).Select(payment =>
                {
                    var rep = complements.Where(row => row.CreditPaymentId == payment.Id).OrderByDescending(row => row.Id).FirstOrDefault();
                    return new CreditPaymentResponse(payment.Id, payment.PartialityNumber, payment.Amount, payment.PreviousBalance, payment.NewBalance,
                        payment.Instrument.ToString(), payment.PaymentFormCode, payment.Reference, payment.PaidAtUtc,
                        rep?.Id, rep?.Status.ToString(), rep?.Uuid, rep?.LastError);
                }).ToList());
        }).ToList();
    }
}
