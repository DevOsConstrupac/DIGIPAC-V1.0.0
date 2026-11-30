using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public sealed record SaleAccountingPlan(bool IsCredit, Customer? Customer, CfdiReceiver Receiver, CreditEvaluation? Evaluation);

/// <summary>
/// Punto único entre Ventas y Contabilidad. Antes de escribir valida crédito y datos fiscales; dentro de la
/// transacción de la venta registra corte de caja, factura, cuenta por cobrar, abonos y pólizas; después del commit
/// timbra (el timbrado nunca revierte una venta ya cobrada: si falla, la factura queda en Error y se reintenta).
/// </summary>
public sealed class SalesAccountingService(
    AppDbContext db,
    CfdiService cfdi,
    ReceivablesService receivables,
    CashRegisterService cashRegister,
    AccountingPostingService posting,
    CreditEvaluationService credit,
    CompanyFiscalProfile company,
    ILogger<SalesAccountingService> logger)
{
    /// <summary>Se llama fuera de la transacción del cobro (ver CashRegisterService.EnsureOpenCutAsync).</summary>
    public Task PrepareCashCutAsync(int warehouseId, CancellationToken cancellationToken) =>
        cashRegister.EnsureOpenCutAsync(warehouseId, cancellationToken);

    public async Task<SaleAccountingPlan> PlanAsync(CreateSalesOrderRequest request, decimal total, CancellationToken cancellationToken)
    {
        var customer = request.CustomerId is { } customerId
            ? await db.Customers.FirstOrDefaultAsync(item => item.Id == customerId, cancellationToken)
            : null;

        var isCredit = request.Payment.Method == SalesPaymentMethod.Credit;
        CreditEvaluation? evaluation = null;

        if (isCredit)
        {
            if (customer is null)
            {
                throw new BusinessRuleException("La venta a crédito requiere un cliente registrado con perfil fiscal.", "credit.customer_required");
            }

            if (!customer.IsCreditCandidate)
            {
                throw new BusinessRuleException($"{customer.LegalName} no es candidato a crédito.", "credit.not_candidate");
            }

            var downPayment = Math.Round(request.Payment.DownPayment ?? 0m, 2, MidpointRounding.AwayFromZero);
            evaluation = await credit.RequireForSaleAsync(request.Payment.CreditEvaluationId, customer.Id, total - downPayment, cancellationToken);
        }

        var receiver = CfdiService.ReceiverFor(customer, company);
        var problems = cfdi.Validate(receiver, CfdiType.Income);
        if (problems.Count > 0)
        {
            throw new BusinessRuleException(
                $"No se puede facturar a {receiver.Name}: {string.Join(" ", problems)} Corrige el perfil fiscal o vende a público en general.",
                "cfdi.receiver_invalid");
        }

        return new SaleAccountingPlan(isCredit, customer, receiver, evaluation);
    }

    public async Task<IReadOnlyList<CfdiInvoice>> RegisterSaleAsync(DeliveryOrder order, SaleAccountingPlan plan, string userId, CancellationToken cancellationToken)
    {
        foreach (var payment in order.Payments)
        {
            await cashRegister.AssignAsync(payment, order.SalesWarehouseId!.Value, cancellationToken);
        }

        var invoice = cfdi.CreateIncome(order, plan.Receiver, plan.IsCredit, userId);
        var pending = new List<CfdiInvoice> { invoice };
        posting.PostSale(order, order.Payments, plan.IsCredit, userId);

        if (plan.IsCredit)
        {
            plan.Evaluation!.ConsumedByOrderId = order.Id;
            var receivable = receivables.CreateForCreditSale(order, plan.Customer!, plan.Evaluation);
            invoice.AccountReceivable = receivable;

            var paidBefore = 0m;
            foreach (var payment in order.Payments.OrderBy(item => item.ReceivedAtUtc))
            {
                var applied = receivables.ApplyPayment(receivable, payment);
                posting.PostCollection(order, payment, paidBefore, userId);
                paidBefore += payment.Amount;
                pending.Add(cfdi.CreatePaymentComplement(receivable, applied, invoice, userId));
            }
        }

        return pending;
    }

    public async Task<IReadOnlyList<CfdiInvoice>> RegisterPaymentAsync(
        DeliveryOrder order, SalesPayment payment, decimal paidBefore, bool generateComplement, string userId, CancellationToken cancellationToken)
    {
        if (order.SalesWarehouseId is { } warehouseId)
        {
            await cashRegister.AssignAsync(payment, warehouseId, cancellationToken);
        }

        var receivable = await db.AccountsReceivable.Include(item => item.Payments)
            .FirstOrDefaultAsync(item => item.DeliveryOrderId == order.Id, cancellationToken);

        if (receivable is null)
        {
            // Ventas a crédito previas al módulo contable: solo entran al corte de caja.
            return [];
        }

        var applied = receivables.ApplyPayment(receivable, payment);
        posting.PostCollection(order, payment, paidBefore, userId);

        if (!generateComplement) return [];

        var related = await RelatedInvoiceAsync(receivable.Id, cancellationToken);
        if (related is null)
        {
            logger.LogWarning("La cuenta por cobrar {Id} no tiene factura PPD vigente: el abono no genera REP.", receivable.Id);
            return [];
        }

        return [cfdi.CreatePaymentComplement(receivable, applied, related, userId)];
    }

    /// <summary>Genera el REP de un abono registrado sin complemento.</summary>
    public async Task<CfdiInvoiceResponse> GenerateComplementAsync(int creditPaymentId, string userId, CancellationToken cancellationToken)
    {
        var payment = await db.CreditPayments.Include(item => item.AccountReceivable)
                          .FirstOrDefaultAsync(item => item.Id == creditPaymentId, cancellationToken)
                      ?? throw new NotFoundException($"No existe el abono #{creditPaymentId}.", "receivable.payment_not_found");

        if (await db.CfdiInvoices.AnyAsync(item => item.CreditPaymentId == creditPaymentId && item.Type == CfdiType.Payment && item.Status != CfdiStatus.Cancelled, cancellationToken))
        {
            throw new ConflictException("El abono ya tiene complemento de pago vigente.", "cfdi.complement_exists");
        }

        var related = await RelatedInvoiceAsync(payment.AccountReceivableId, cancellationToken)
                      ?? throw new BusinessRuleException("La cuenta por cobrar no tiene factura PPD vigente.", "cfdi.ppd_missing");

        var complement = cfdi.CreatePaymentComplement(payment.AccountReceivable, payment, related, userId);
        await db.SaveChangesAsync(cancellationToken);
        var stamped = await cfdi.StampAsync(complement.Id, cancellationToken);
        return await cfdi.ToResponseAsync(stamped, cancellationToken);
    }

    /// <summary>
    /// Pedido cancelado en el flujo de órdenes: los CFDI que nunca llegaron al SAT (pendientes o con error) se cancelan
    /// localmente para que la cola no los timbre; la CxC se cancela y, si no hay CFDI timbrado, se revierten las pólizas.
    /// Un CFDI ya timbrado no se cancela solo (requiere motivo y, a veces, aceptación del receptor): queda señalado en el
    /// monitor fiscal con «pedido cancelado» y al cancelarlo con motivo 03 se revierten las pólizas.
    /// </summary>
    public async Task OnOrderCancelledAsync(int orderId, string userId, string reason, CancellationToken cancellationToken)
    {
        var invoices = await db.CfdiInvoices.Where(item => item.DeliveryOrderId == orderId).ToListAsync(cancellationToken);
        var receivable = await db.AccountsReceivable.FirstOrDefaultAsync(item => item.DeliveryOrderId == orderId, cancellationToken);
        if (invoices.Count == 0 && receivable is null) return;

        var now = DateTime.UtcNow;
        foreach (var invoice in invoices.Where(item => item.Status is CfdiStatus.Pending or CfdiStatus.Error))
        {
            invoice.Status = CfdiStatus.Cancelled;
            invoice.CancellationReason = "03";
            invoice.CancelledAtUtc = now;
            invoice.CancelledByUserId = userId;
            invoice.LastError = $"Pedido cancelado antes de timbrar: {reason}";
        }

        if (receivable is { Status: ReceivableStatus.Open })
        {
            receivable.Status = ReceivableStatus.Cancelled;
        }

        var stampedIncome = invoices.Any(item => item.Type == CfdiType.Income && item.Status == CfdiStatus.Stamped);
        var alreadyReversed = await db.AccountingEntries.AnyAsync(
            item => item.DeliveryOrderId == orderId && item.SourceType == AccountingSources.Cancellation, cancellationToken);
        if (!stampedIncome && !alreadyReversed)
        {
            await posting.ReverseOrderAsync(orderId, $"Pedido #{orderId} cancelado: {reason}", userId, cancellationToken);
        }

        logger.LogInformation("Pedido {OrderId} cancelado: {Pending} CFDI sin timbrar cancelados, CxC {Receivable}, CFDI timbrado vigente: {Stamped}",
            orderId, invoices.Count(item => item.CancelledAtUtc == now), receivable?.Status, stampedIncome);
    }

    /// <summary>Después del commit: primero la factura de ingreso, luego sus complementos.</summary>
    public async Task StampAllAsync(IEnumerable<CfdiInvoice> invoices, CancellationToken cancellationToken)
    {
        foreach (var invoice in invoices.OrderBy(item => item.Type).ThenBy(item => item.Id))
        {
            try
            {
                await cfdi.StampAsync(invoice.Id, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Error inesperado al timbrar el CFDI {Id}; queda pendiente para el reintento automático.", invoice.Id);
            }
        }
    }

    public async Task<SalesFiscalSummary?> SummaryAsync(int orderId, CancellationToken cancellationToken)
    {
        var invoice = await db.CfdiInvoices.AsNoTracking()
            .Where(item => item.DeliveryOrderId == orderId && item.Type == CfdiType.Income)
            .OrderByDescending(item => item.Status != CfdiStatus.Cancelled).ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
        var receivable = await db.AccountsReceivable.AsNoTracking().Include(item => item.Payments)
            .FirstOrDefaultAsync(item => item.DeliveryOrderId == orderId, cancellationToken);

        if (invoice is null && receivable is null) return null;

        var detail = receivable is null ? null : (await receivables.ToResponsesAsync([receivable], cancellationToken))[0];
        return new SalesFiscalSummary(
            invoice?.Id, invoice?.Serie, invoice?.Folio, invoice?.Status.ToString(), invoice?.Uuid, invoice?.PaymentMethodCode, invoice?.LastError,
            receivable?.Id, receivable?.DueDate, receivable?.Balance, detail?.Payments ?? []);
    }

    private Task<CfdiInvoice?> RelatedInvoiceAsync(int receivableId, CancellationToken cancellationToken) =>
        db.CfdiInvoices
            .Where(item => item.AccountReceivableId == receivableId && item.Type == CfdiType.Income && item.Status != CfdiStatus.Cancelled)
            .OrderByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
}
