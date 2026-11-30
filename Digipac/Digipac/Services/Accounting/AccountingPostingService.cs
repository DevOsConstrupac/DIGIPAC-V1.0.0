using Digipac.Data;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public sealed record LedgerAccount(string Code, string Name);

/// <summary>Cuentas mínimas, alineadas al código agrupador del SAT (Anexo 24).</summary>
public static class ChartOfAccounts
{
    public static readonly LedgerAccount Cash = new("101.01", "Caja y efectivo");
    public static readonly LedgerAccount Banks = new("102.01", "Bancos nacionales");
    public static readonly LedgerAccount ForeignBanks = new("102.02", "Bancos extranjeros");
    public static readonly LedgerAccount Customers = new("105.01", "Clientes nacionales");
    public static readonly LedgerAccount VatCollected = new("208.01", "IVA trasladado cobrado");
    public static readonly LedgerAccount VatPending = new("209.01", "IVA trasladado no cobrado");
    public static readonly LedgerAccount IepsCollected = new("210.01", "IEPS trasladado cobrado");
    public static readonly LedgerAccount IepsPending = new("211.01", "IEPS trasladado no cobrado");
    public static readonly LedgerAccount Sales = new("401.01", "Ventas y/o servicios gravados a la tasa general");
    public static readonly LedgerAccount SalesReturns = new("402.01", "Devoluciones, descuentos o bonificaciones sobre ventas");
    public static readonly LedgerAccount Inventory = new("115.01", "Inventarios");
    public static readonly LedgerAccount Suppliers = new("201.01", "Proveedores nacionales y extranjeros");
    public static readonly LedgerAccount UninvoicedReceipts = new("201.02", "Recepciones por facturar");
    public static readonly LedgerAccount NonInventoryPurchases = new("601.84", "Otros gastos generales (compras no inventariables)");
    public static readonly LedgerAccount VatCreditablePaid = new("118.01", "IVA acreditable pagado");
    public static readonly LedgerAccount VatCreditablePending = new("119.01", "IVA pendiente de pago");
    public static readonly LedgerAccount WithheldIsr = new("216.04", "ISR retenido a proveedores");
    public static readonly LedgerAccount WithheldVat = new("216.10", "IVA retenido a proveedores");
    public static readonly LedgerAccount PurchasePriceVariance = new("504.01", "Otras cuentas de costos (diferencias en compras)");
    public static readonly LedgerAccount ExchangeLoss = new("701.01", "Pérdida cambiaria");
    public static readonly LedgerAccount ExchangeGain = new("702.01", "Utilidad cambiaria");

    /// <summary>Tarjetas, SPEI y monederos se liquidan en banco; solo el efectivo queda en caja.</summary>
    public static LedgerAccount ForInstrument(PaymentInstrument instrument) => instrument == PaymentInstrument.Cash ? Cash : Banks;
}

/// <summary>Genera las pólizas automáticas de cada venta y cada cobro. Toda póliza debe cuadrar (cargos = abonos).</summary>
public sealed class AccountingPostingService(AppDbContext db, IBusinessClock clock)
{
    /// <summary>
    /// Contado (PUE): cargo a caja/bancos contra ventas e impuestos cobrados.
    /// Crédito (PPD): cargo a clientes contra ventas e impuestos no cobrados (se reclasifican al cobrar).
    /// </summary>
    public AccountingEntry PostSale(DeliveryOrder order, IReadOnlyList<SalesPayment> payments, bool isCredit, string userId)
    {
        var builder = new EntryBuilder();
        var income = order.Subtotal + order.DeliverySurcharge;

        if (isCredit)
        {
            builder.Debit(ChartOfAccounts.Customers, order.Total, order.Customer);
            builder.Credit(ChartOfAccounts.Sales, income);
            builder.Credit(ChartOfAccounts.VatPending, order.TaxAmount);
            builder.Credit(ChartOfAccounts.IepsPending, order.IepsAmount);
        }
        else
        {
            foreach (var group in payments.GroupBy(payment => ChartOfAccounts.ForInstrument(payment.Instrument)))
            {
                builder.Debit(group.Key, group.Sum(payment => payment.Amount), string.Join(", ", group.Select(payment => payment.Instrument).Distinct()));
            }

            builder.Credit(ChartOfAccounts.Sales, income);
            builder.Credit(ChartOfAccounts.VatCollected, order.TaxAmount);
            builder.Credit(ChartOfAccounts.IepsCollected, order.IepsAmount);
        }

        return Add(builder, isCredit ? AccountingEntryType.Journal : AccountingEntryType.Income,
            $"Venta {order.ExternalFolio} · {(isCredit ? "crédito PPD" : "contado PUE")}",
            AccountingSources.Sale, order.Id.ToString(), order, order.CreatedAt, userId);
    }

    /// <summary>
    /// Cobro a crédito: cargo a caja/bancos contra clientes y traspaso del IVA/IEPS no cobrado al cobrado.
    /// El traspaso se calcula acumulado (lo cobrado después menos lo cobrado antes) para que al liquidar quede en cero.
    /// </summary>
    public AccountingEntry PostCollection(DeliveryOrder order, SalesPayment payment, decimal paidBefore, string userId)
    {
        var builder = new EntryBuilder();
        builder.Debit(ChartOfAccounts.ForInstrument(payment.Instrument), payment.Amount, payment.Reference);
        builder.Credit(ChartOfAccounts.Customers, payment.Amount, order.Customer);

        var paidAfter = paidBefore + payment.Amount;
        var vat = Proportion(order.TaxAmount, paidAfter, order.Total) - Proportion(order.TaxAmount, paidBefore, order.Total);
        builder.Debit(ChartOfAccounts.VatPending, vat);
        builder.Credit(ChartOfAccounts.VatCollected, vat);

        var ieps = Proportion(order.IepsAmount, paidAfter, order.Total) - Proportion(order.IepsAmount, paidBefore, order.Total);
        builder.Debit(ChartOfAccounts.IepsPending, ieps);
        builder.Credit(ChartOfAccounts.IepsCollected, ieps);

        return Add(builder, AccountingEntryType.Income, $"Cobro a {order.ExternalFolio} ({payment.Instrument})",
            AccountingSources.Collection, order.Id.ToString(), order, payment.ReceivedAtUtc, userId);
    }

    /// <summary>
    /// Devolución con nota de crédito: cargo a devoluciones sobre ventas e impuestos, abono a caja/bancos por lo
    /// reembolsado y a clientes por lo aplicado a la CxC. El IVA/IEPS se reparte en la misma proporción: lo reembolsado
    /// ya se había cobrado (trasladado cobrado) y lo aplicado a la CxC aún no (trasladado no cobrado).
    /// </summary>
    public AccountingEntry PostReturn(DeliveryOrder order, SalesReturn salesReturn, PaymentInstrument? refundInstrument, string userId)
    {
        var builder = new EntryBuilder();
        var refundVat = Proportion(salesReturn.TaxAmount, salesReturn.RefundAmount, salesReturn.Total);
        var refundIeps = Proportion(salesReturn.IepsAmount, salesReturn.RefundAmount, salesReturn.Total);

        builder.Debit(ChartOfAccounts.SalesReturns, salesReturn.Subtotal, $"Devolución {salesReturn.Folio}");
        builder.Debit(ChartOfAccounts.VatCollected, refundVat);
        builder.Debit(ChartOfAccounts.VatPending, salesReturn.TaxAmount - refundVat);
        builder.Debit(ChartOfAccounts.IepsCollected, refundIeps);
        builder.Debit(ChartOfAccounts.IepsPending, salesReturn.IepsAmount - refundIeps);
        if (salesReturn.RefundAmount > 0)
        {
            builder.Credit(ChartOfAccounts.ForInstrument(refundInstrument ?? PaymentInstrument.Cash), salesReturn.RefundAmount, $"Reembolso {salesReturn.RefundMethod}");
        }

        builder.Credit(ChartOfAccounts.Customers, salesReturn.AppliedToReceivable, order.Customer);

        return Add(builder, AccountingEntryType.Expense, $"Devolución {salesReturn.Folio} de {order.ExternalFolio}",
            AccountingSources.Return, salesReturn.Id.ToString(), order, clock.UtcNow, userId);
    }

    /// <summary>Cancelación por operación no realizada (motivo 03): se revierten todas las pólizas del pedido.</summary>
    public async Task<AccountingEntry?> ReverseOrderAsync(int orderId, string reason, string userId, CancellationToken cancellationToken)
    {
        var entries = await db.AccountingEntries.Include(entry => entry.Lines)
            .Where(entry => entry.DeliveryOrderId == orderId && entry.SourceType != AccountingSources.Cancellation)
            .ToListAsync(cancellationToken);
        if (entries.Count == 0) return null;

        var builder = new EntryBuilder();
        foreach (var line in entries.SelectMany(entry => entry.Lines))
        {
            var account = new LedgerAccount(line.AccountCode, line.AccountName);
            if (line.Debit > 0) builder.Credit(account, line.Debit, line.Description);
            if (line.Credit > 0) builder.Debit(account, line.Credit, line.Description);
        }

        return Add(builder, AccountingEntryType.Journal, $"Reversa por cancelación: {reason}", AccountingSources.Cancellation,
            orderId.ToString(), null, clock.UtcNow, userId, orderId, entries[0].WarehouseId);
    }

    /// <summary>
    /// Provisión de la recepción de compra en MXN (moneda base): cargo a inventarios (o gasto si el material no lleva
    /// inventario) y abono a «recepciones por facturar». La factura del proveedor la reclasifica a 201.01 con su IVA.
    /// Sin importe aceptado (todo rechazado) no hay póliza.
    /// </summary>
    public AccountingEntry? PostPurchaseReceipt(PurchaseReceipt receipt, string orderFolio, string userId)
    {
        var inventory = receipt.Lines.Where(line => line.IsInventoryTracked).Sum(line => line.TotalCostMxn);
        var nonInventory = receipt.Lines.Where(line => !line.IsInventoryTracked).Sum(line => line.TotalCostMxn);
        var total = inventory + nonInventory;
        if (total <= 0) return null;

        var builder = new EntryBuilder();
        builder.Debit(ChartOfAccounts.Inventory, inventory, $"Recepción {receipt.Folio}");
        builder.Debit(ChartOfAccounts.NonInventoryPurchases, nonInventory, $"Recepción {receipt.Folio}");
        builder.Credit(ChartOfAccounts.UninvoicedReceipts, total,
            receipt.Currency == Currencies.Mxn ? orderFolio : $"{orderFolio} · {receipt.Currency} a {receipt.ExchangeRate:0.######}");

        return Add(builder, AccountingEntryType.Journal, $"Recepción {receipt.Folio} de {orderFolio}", AccountingSources.PurchaseReceipt,
            receipt.Id.ToString(), null, receipt.ReceivedAtUtc, userId, warehouseId: receipt.WarehouseId);
    }

    /// <summary>
    /// Factura de proveedor (MXN al tipo de cambio de la factura): descarga 201.02 por lo provisionado en las recepciones,
    /// la diferencia de precio va a 504.01 y la de tipo de cambio a 701.01 / 702.01; el IVA queda pendiente de acreditar
    /// (119.01), las retenciones por enterar y el total a cargo en 201.01. Sin recepciones el neto va a 601.84.
    /// invoice.TotalMxn debe venir de <see cref="SupplierInvoiceMxn"/> para que 201.01 cuadre al centavo con los pagos.
    /// </summary>
    public AccountingEntry PostSupplierInvoice(SupplierInvoice invoice, string supplierName, string userId)
    {
        var amounts = SupplierInvoiceMxn(invoice);
        var builder = new EntryBuilder();
        if (invoice.Receipts.Any(link => link.IsActive))
        {
            builder.Debit(ChartOfAccounts.UninvoicedReceipts, invoice.ReceivedAmountMxn, string.Join(", ", invoice.Receipts.Where(link => link.IsActive)
                .Select(link => link.PurchaseReceipt?.Folio ?? $"REC #{link.PurchaseReceiptId}")));
            var priceVariance = Round((invoice.NetAmount - invoice.ReceivedAmount) * invoice.ExchangeRate);
            Signed(builder, ChartOfAccounts.PurchasePriceVariance, priceVariance, "Diferencia de precio factura vs recepción");
            var exchange = amounts.Net - invoice.ReceivedAmountMxn - priceVariance;
            if (exchange > 0) builder.Debit(ChartOfAccounts.ExchangeLoss, exchange, $"TC recepción vs factura {invoice.ExchangeRate:0.######}");
            if (exchange < 0) builder.Credit(ChartOfAccounts.ExchangeGain, -exchange, $"TC recepción vs factura {invoice.ExchangeRate:0.######}");
        }
        else
        {
            builder.Debit(ChartOfAccounts.NonInventoryPurchases, amounts.Net, "Factura sin recepción");
        }

        builder.Debit(ChartOfAccounts.VatCreditablePending, amounts.Tax);
        builder.Credit(ChartOfAccounts.WithheldVat, amounts.WithheldVat);
        builder.Credit(ChartOfAccounts.WithheldIsr, amounts.WithheldIsr);
        builder.Credit(ChartOfAccounts.Suppliers, amounts.Payable, supplierName);

        var reference = string.IsNullOrWhiteSpace(invoice.Uuid) ? $"{invoice.Series}{invoice.SupplierFolio}" : invoice.Uuid;
        return Add(builder, AccountingEntryType.Journal, $"Factura {invoice.Folio} de {supplierName} ({reference})", AccountingSources.SupplierInvoice,
            invoice.Id.ToString(), null, clock.UtcNow, userId, warehouseId: invoice.WarehouseId);
    }

    /// <summary>
    /// Pago a proveedor: cargo a 201.01 al tipo de cambio de cada factura, abono a bancos / caja al del pago (la diferencia
    /// es utilidad o pérdida cambiaria) y traspaso proporcional del IVA pendiente (119.01) al acreditable pagado (118.01).
    /// </summary>
    public AccountingEntry PostSupplierPayment(SupplierPayment payment, string supplierName, string userId, LedgerAccount? paidFrom = null)
    {
        var builder = new EntryBuilder();
        var invoiceSide = payment.Applications.Sum(application => application.AmountMxnAtInvoiceRate);
        builder.Debit(ChartOfAccounts.Suppliers, invoiceSide, string.Join(", ", payment.Applications.Select(application => application.SupplierInvoice.Folio)));
        builder.Credit(paidFrom ?? (payment.Method == SupplierPaymentMethod.Cash ? ChartOfAccounts.Cash : ChartOfAccounts.Banks), payment.AmountMxn,
            string.IsNullOrWhiteSpace(payment.Reference) ? payment.Method.ToString() : $"{payment.Method} {payment.Reference}");

        var exchange = invoiceSide - payment.AmountMxn;
        if (exchange > 0) builder.Credit(ChartOfAccounts.ExchangeGain, exchange, $"TC factura vs pago {payment.ExchangeRate:0.######}");
        if (exchange < 0) builder.Debit(ChartOfAccounts.ExchangeLoss, -exchange, $"TC factura vs pago {payment.ExchangeRate:0.######}");

        var vat = 0m;
        foreach (var application in payment.Applications)
        {
            var invoice = application.SupplierInvoice;
            var taxMxn = SupplierInvoiceMxn(invoice).Tax;
            vat += Proportion(taxMxn, invoice.Total - application.NewBalance, invoice.Total) - Proportion(taxMxn, invoice.Total - application.PreviousBalance, invoice.Total);
        }

        builder.Debit(ChartOfAccounts.VatCreditablePaid, vat);
        builder.Credit(ChartOfAccounts.VatCreditablePending, vat);

        return Add(builder, AccountingEntryType.Expense, $"Pago {payment.Folio} a {supplierName}", AccountingSources.SupplierPayment,
            payment.Id.ToString(), null, clock.UtcNow, userId, warehouseId: payment.WarehouseId);
    }

    /// <summary>
    /// Gasto pagado (MXN al tipo de cambio del gasto): cargo a la cuenta de la categoría por el neto; el IVA va a 118.01
    /// si el gasto es deducible (CFDI + categoría deducible) o se suma al gasto si no; retenciones por enterar y abono a
    /// la cuenta de tesorería por lo que realmente sale (TotalMxn).
    /// </summary>
    public AccountingEntry PostExpense(Expense expense, LedgerAccount paidFrom, string userId)
    {
        var amounts = ExpenseMxn(expense);
        var builder = new EntryBuilder();
        var category = new LedgerAccount(expense.Category.LedgerAccountCode, expense.Category.LedgerAccountName);
        if (expense.IsDeductible)
        {
            builder.Debit(category, amounts.Net, expense.Category.Name);
            builder.Debit(ChartOfAccounts.VatCreditablePaid, amounts.Tax);
        }
        else
        {
            builder.Debit(category, amounts.Net + amounts.Tax, $"{expense.Category.Name} (no deducible)");
        }

        builder.Credit(ChartOfAccounts.WithheldVat, amounts.WithheldVat);
        builder.Credit(ChartOfAccounts.WithheldIsr, amounts.WithheldIsr);
        builder.Credit(paidFrom, amounts.Paid, expense.PaymentReference);
        return Add(builder, AccountingEntryType.Expense, $"Gasto {expense.Folio}: {expense.Description}", AccountingSources.Expense,
            expense.Id.ToString(), null, clock.UtcNow, userId, warehouseId: expense.WarehouseId);
    }

    /// <summary>Devolución a proveedor autorizada: el material sale de inventario (115.01) y queda saldo a favor contra el proveedor (201.01).</summary>
    public AccountingEntry PostSupplierReturn(SupplierReturn supplierReturn, string supplierName, string userId)
    {
        var builder = new EntryBuilder();
        builder.Debit(ChartOfAccounts.Suppliers, supplierReturn.CreditAmount, supplierName);
        builder.Credit(ChartOfAccounts.Inventory, supplierReturn.CreditAmount, $"Recepción {supplierReturn.PurchaseReceipt?.Folio}");
        return Add(builder, AccountingEntryType.Journal, $"Devolución a proveedor {supplierReturn.Folio}: {supplierReturn.Reason}", AccountingSources.SupplierReturn,
            supplierReturn.Id.ToString(), null, clock.UtcNow, userId, warehouseId: supplierReturn.WarehouseId);
    }

    /// <summary>
    /// Nota de crédito del proveedor sobre una devolución ya autorizada (el neto se descargó de 201.01 contra 115.01 al
    /// autorizar). Aplicada a una factura: el IVA de la nota baja también el saldo de 201.01 y se cancela del IVA pendiente
    /// de esa factura (119.01) o, si ya se había acreditado, del acreditable pagado (118.01). Reembolso: entra el total a
    /// tesorería contra el neto en 201.01 y el IVA en 118.01 (la factura de origen ya está pagada). Null sin importes.
    /// </summary>
    public AccountingEntry? PostSupplierCreditNote(SupplierReturn supplierReturn, string supplierName, decimal net, decimal vatPending, decimal vatPaid,
        string reference, LedgerAccount? refundTo, string userId)
    {
        var vat = vatPending + vatPaid;
        var builder = new EntryBuilder();
        if (refundTo is null)
        {
            if (vat <= 0) return null;
            builder.Debit(ChartOfAccounts.Suppliers, vat, $"IVA nota de crédito {reference}");
        }
        else
        {
            builder.Debit(refundTo, net + vat, reference);
            builder.Credit(ChartOfAccounts.Suppliers, net, supplierName);
        }

        builder.Credit(ChartOfAccounts.VatCreditablePending, vatPending, $"IVA nota de crédito {reference}");
        builder.Credit(ChartOfAccounts.VatCreditablePaid, vatPaid, $"IVA nota de crédito {reference}");
        var concept = refundTo is null ? $"Nota de crédito {reference} de {supplierName} ({supplierReturn.Folio})" : $"Reembolso {reference} de {supplierName} ({supplierReturn.Folio})";
        return Add(builder, AccountingEntryType.Journal, concept, AccountingSources.SupplierReturn, supplierReturn.Id.ToString(), null, clock.UtcNow, userId,
            warehouseId: supplierReturn.WarehouseId);
    }

    /// <summary>Importes MXN del gasto redondeados por renglón; Paid es exactamente lo que sale de tesorería.</summary>
    public static (decimal Net, decimal Tax, decimal WithheldVat, decimal WithheldIsr, decimal Paid) ExpenseMxn(Expense expense)
    {
        var net = Round(expense.Subtotal * expense.ExchangeRate);
        var tax = Round(expense.TaxAmount * expense.ExchangeRate);
        var withheldVat = Round(expense.WithheldVat * expense.ExchangeRate);
        var withheldIsr = Round(expense.WithheldIsr * expense.ExchangeRate);
        return (net, tax, withheldVat, withheldIsr, net + tax - withheldVat - withheldIsr);
    }

    /// <summary>Traspaso o reposición entre cuentas con distinta cuenta contable (cargo a destino, abono a origen). Null si comparten cuenta.</summary>
    public AccountingEntry? PostTreasuryTransfer(TreasuryMovement outgoing, LedgerAccount from, LedgerAccount to, decimal amountMxn, int? warehouseId, string userId)
    {
        if (from.Code == to.Code) return null;
        var builder = new EntryBuilder();
        builder.Debit(to, amountMxn, outgoing.Reference);
        builder.Credit(from, amountMxn, outgoing.Reference);
        return Add(builder, AccountingEntryType.Journal, $"Traspaso {outgoing.Folio}: {outgoing.Description}", AccountingSources.Treasury,
            outgoing.Id.ToString(), null, clock.UtcNow, userId, warehouseId: warehouseId);
    }

    /// <summary>Depósito (cargo a la cuenta, abono a la contrapartida) o retiro manual (al revés), en MXN.</summary>
    public AccountingEntry PostTreasuryManual(TreasuryMovement movement, LedgerAccount account, LedgerAccount counterpart, decimal amountMxn, int? warehouseId, string userId)
    {
        var builder = new EntryBuilder();
        if (movement.Amount > 0)
        {
            builder.Debit(account, amountMxn, movement.Reference);
            builder.Credit(counterpart, amountMxn, movement.Description);
        }
        else
        {
            builder.Debit(counterpart, amountMxn, movement.Description);
            builder.Credit(account, amountMxn, movement.Reference);
        }

        return Add(builder, movement.Amount > 0 ? AccountingEntryType.Income : AccountingEntryType.Expense, $"{movement.Folio}: {movement.Description}",
            AccountingSources.Treasury, movement.Id.ToString(), null, clock.UtcNow, userId, warehouseId: warehouseId);
    }

    /// <summary>Reversa la póliza de una factura o pago de proveedor (cancelación). Null si nunca se provisionó.</summary>
    public Task<AccountingEntry?> ReversePayablesAsync(string sourceType, int sourceId, string reason, string userId, CancellationToken cancellationToken) =>
        ReverseAsync(sourceType, sourceId, AccountingSources.PayablesReversal, reason, userId, cancellationToken);

    /// <summary>Reversa (cargos ↔ abonos) de todas las pólizas de un documento, con su propio origen. Null si no tenía pólizas.</summary>
    public async Task<AccountingEntry?> ReverseAsync(string sourceType, int sourceId, string reversalSourceType, string reason, string userId,
        CancellationToken cancellationToken)
    {
        var id = sourceId.ToString();
        var entries = await db.AccountingEntries.Include(entry => entry.Lines)
            .Where(entry => entry.SourceType == sourceType && entry.SourceId == id)
            .ToListAsync(cancellationToken);
        if (entries.Count == 0) return null;

        var builder = new EntryBuilder();
        foreach (var line in entries.SelectMany(entry => entry.Lines))
        {
            var account = new LedgerAccount(line.AccountCode, line.AccountName);
            if (line.Debit > 0) builder.Credit(account, line.Debit, line.Description);
            if (line.Credit > 0) builder.Debit(account, line.Credit, line.Description);
        }

        return Add(builder, AccountingEntryType.Journal, $"Reversa {entries[0].Concept}: {reason}", reversalSourceType,
            $"{sourceType}:{id}", null, clock.UtcNow, userId, warehouseId: entries[0].WarehouseId);
    }

    /// <summary>Importes MXN de la factura redondeados por renglón; Payable es exactamente lo que se abona a 201.01.</summary>
    public static (decimal Net, decimal Tax, decimal WithheldVat, decimal WithheldIsr, decimal Payable) SupplierInvoiceMxn(SupplierInvoice invoice)
    {
        var net = Round(invoice.NetAmount * invoice.ExchangeRate);
        var tax = Round(invoice.TaxAmount * invoice.ExchangeRate);
        var withheldVat = Round(invoice.WithheldVat * invoice.ExchangeRate);
        var withheldIsr = Round(invoice.WithheldIsr * invoice.ExchangeRate);
        return (net, tax, withheldVat, withheldIsr, net + tax - withheldVat - withheldIsr);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static void Signed(EntryBuilder builder, LedgerAccount account, decimal amount, string? description)
    {
        if (amount > 0) builder.Debit(account, amount, description);
        if (amount < 0) builder.Credit(account, -amount, description);
    }

    public static decimal Proportion(decimal part, decimal paid, decimal total) =>
        total <= 0 ? 0m : Math.Round(part * paid / total, 2, MidpointRounding.AwayFromZero);

    private AccountingEntry Add(EntryBuilder builder, AccountingEntryType type, string concept, string sourceType, string sourceId,
        DeliveryOrder? order, DateTime whenUtc, string userId, int? orderId = null, int? warehouseId = null)
    {
        var entry = new AccountingEntry
        {
            Type = type,
            EntryDate = clock.ToBusinessDate(whenUtc),
            Concept = concept.Length > 300 ? concept[..300] : concept,
            SourceType = sourceType,
            SourceId = sourceId,
            DeliveryOrderId = order?.Id ?? orderId,
            WarehouseId = order?.SalesWarehouseId ?? warehouseId,
            CreatedAtUtc = clock.UtcNow,
            CreatedByUserId = userId,
            Lines = builder.Build(),
        };

        db.AccountingEntries.Add(entry);
        return entry;
    }

    private sealed class EntryBuilder
    {
        private readonly List<AccountingEntryLine> _lines = [];

        public void Debit(LedgerAccount account, decimal amount, string? description = null) => Add(account, amount, 0m, description);

        public void Credit(LedgerAccount account, decimal amount, string? description = null) => Add(account, 0m, amount, description);

        public List<AccountingEntryLine> Build()
        {
            var debits = _lines.Sum(line => line.Debit);
            var credits = _lines.Sum(line => line.Credit);
            if (debits != credits)
            {
                throw new InvalidOperationException($"Póliza descuadrada: cargos {debits:0.00} vs abonos {credits:0.00}.");
            }

            return _lines;
        }

        private void Add(LedgerAccount account, decimal debit, decimal credit, string? description)
        {
            if (debit == 0 && credit == 0) return;
            var text = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            _lines.Add(new AccountingEntryLine
            {
                LineNumber = _lines.Count + 1,
                AccountCode = account.Code,
                AccountName = account.Name,
                Debit = Math.Round(debit, 2, MidpointRounding.AwayFromZero),
                Credit = Math.Round(credit, 2, MidpointRounding.AwayFromZero),
                Description = text is { Length: > 300 } ? text[..300] : text,
            });
        }
    }
}
