using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Accounting;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Digipac.Tests;

/// <summary>Devoluciones a proveedor · Etapa 5 (020): recepción facturada, doble autorización, salida de kárdex, póliza y saldo a favor.</summary>
public sealed class SupplierReturnTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Purchasing, "buyer-1");
    private readonly PurchaseOrderService _purchases;
    private readonly PayablesService _payables;
    private readonly TreasuryService _treasury;
    private readonly SupplierReturnService _returns;

    public SupplierReturnTests()
    {
        var posting = new AccountingPostingService(_harness.Db, _harness.Clock);
        var company = new CompanyFiscalProfile("EMPRESA DE PRUEBAS", "EKU9003173C9", "601", "97000", "A", "P");
        _purchases = new PurchaseOrderService(_harness.Db, _harness.User, _harness.Posting, _harness.Reservations, posting, new ConfigurationBuilder().Build());
        _treasury = new TreasuryService(_harness.Db, _harness.User, _harness.Clock, posting);
        _payables = new PayablesService(_harness.Db, _harness.User, _harness.Clock, posting, company, new ConfigurationBuilder().Build(), _treasury);
        _returns = new SupplierReturnService(_harness.Db, _harness.User, _harness.Clock, new InventoryPostingService(_harness.Db), posting, _treasury);
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task Return_needs_an_invoiced_receipt_two_people_and_leaves_a_credit_that_is_applied_or_refunded()
    {
        var (receiptId, supplier, lineId) = await ReceivedAsync();
        var notInvoiced = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(receiptId, lineId, 3m));
        Assert.Equal("supplier_return.receipt_not_invoiced", notInvoiced.ErrorCode);
        var invoice = await InvoiceAsync(supplier.Id, receiptId);

        _harness.ActAs(AppRoles.Inventory, "almacen-1");
        var tooMany = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(receiptId, lineId, 11m));
        Assert.Equal("supplier_return.quantity_exceeded", tooMany.ErrorCode);
        var created = await CreateAsync(receiptId, lineId, 3m);
        Assert.Equal(("Requested", 300m), (created.Status, created.CreditAmount));
        Assert.Contains("DPR-", created.Folio, StringComparison.Ordinal);

        var self = await Assert.ThrowsAsync<ForbiddenException>(() => _returns.ApproveAsync(created.Id, TestHarness.Ct));
        Assert.Equal("supplier_return.not_approver", self.ErrorCode); // Inventario captura pero no autoriza
        _harness.ActAs(AppRoles.Purchasing, "buyer-2");
        var approved = await _returns.ApproveAsync(created.Id, TestHarness.Ct);
        Assert.Equal("Approved", approved.Status);
        Assert.NotNull(approved.AccountingEntryFolio);
        var stock = await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal(7m, stock.QuantityOnHand);
        Assert.True(await _harness.Db.InventoryMovements.AnyAsync(item => item.MovementType == InventoryMovementType.SupplierReturn && item.Quantity == -3m, TestHarness.Ct));
        var lines = await _harness.Db.AccountingEntries.AsNoTracking().Where(entry => entry.SourceType == AccountingSources.SupplierReturn)
            .SelectMany(entry => entry.Lines).ToListAsync(TestHarness.Ct);
        Assert.Equal(300m, lines.Where(line => line.AccountCode == "201.01").Sum(line => line.Debit));
        Assert.Equal(300m, lines.Where(line => line.AccountCode == "115.01").Sum(line => line.Credit));

        // Cuando llega la nota de crédito se aplica a la factura; el resto lo reembolsa el proveedor a un banco.
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var bank = await _treasury.CreateAccountAsync(new UpsertTreasuryAccountRequest { Code = "BAN-1", Name = "BBVA" }, TestHarness.Ct);
        var over = await Assert.ThrowsAsync<BusinessRuleException>(() => _returns.SettleAsync(created.Id,
            new SettleSupplierReturnRequest { SupplierInvoiceId = invoice.Id, Amount = 400m, Reference = "NC-1" }, TestHarness.Ct));
        Assert.Equal("supplier_return.amount_exceeded", over.ErrorCode);
        Assert.Equal((0.16m, 48m), (approved.TaxRate, approved.OpenCreditVat));
        // La nota de crédito trae el IVA (16 % de la factura de origen): baja la factura 232 y cancela 32 de IVA pendiente.
        var applied = await _returns.SettleAsync(created.Id, new SettleSupplierReturnRequest { SupplierInvoiceId = invoice.Id, Amount = 200m, Reference = "NC-1" }, TestHarness.Ct);
        Assert.Equal(928m, (await _harness.Db.SupplierInvoices.AsNoTracking().SingleAsync(TestHarness.Ct)).Balance);
        Assert.Equal((100m, 232m), (applied.OpenCredit, applied.Settlements.Single().Amount));

        // Reembolso con la factura de origen aún con saldo: debe aplicarse a la factura.
        var early = await Assert.ThrowsAsync<BusinessRuleException>(() => _returns.SettleAsync(created.Id, new SettleSupplierReturnRequest
        {
            Kind = SupplierReturnSettlementKind.Refund, TreasuryAccountId = bank.Id, Amount = 100m, Reference = "SPEI-REEMB",
        }, TestHarness.Ct));
        Assert.Equal("supplier_return.refund_source_unpaid", early.ErrorCode);

        // El pago final de la factura no vuelve a cargar a 201.01 lo ya compensado por la devolución.
        _harness.Db.ChangeTracker.Clear();
        await _payables.CreatePaymentAsync(new CreateSupplierPaymentRequest
        {
            SupplierId = supplier.Id, Method = SupplierPaymentMethod.Transfer, Reference = "SPEI-FINAL", TreasuryAccountId = bank.Id,
            Applications = [new SupplierPaymentApplicationRequest { InvoiceId = invoice.Id, Amount = 928m }],
        }, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        var settled = await _returns.SettleAsync(created.Id, new SettleSupplierReturnRequest
        {
            Kind = SupplierReturnSettlementKind.Refund, TreasuryAccountId = bank.Id, Amount = 100m, Reference = "SPEI-REEMB",
        }, TestHarness.Ct);
        Assert.Equal(("Settled", 0m, 2), (settled.Status, settled.OpenCredit, settled.Settlements.Count));
        Assert.Equal(-928m + 116m, (await _treasury.GetAccountAsync(bank.Id, TestHarness.Ct)).Balance);

        // 201.01 queda en cero; 119.01 se vacía y 118.01 conserva solo el IVA de lo que sí se quedó (160 − 48).
        var all = await _harness.Db.AccountingEntries.AsNoTracking().SelectMany(entry => entry.Lines).ToListAsync(TestHarness.Ct);
        Assert.Equal(0m, all.Where(line => line.AccountCode == "201.01").Sum(line => line.Debit - line.Credit));
        Assert.Equal(0m, all.Where(line => line.AccountCode == "119.01").Sum(line => line.Debit - line.Credit));
        Assert.Equal(112m, all.Where(line => line.AccountCode == "118.01").Sum(line => line.Debit - line.Credit));
    }

    [Fact]
    public async Task Receipt_search_lists_invoiced_receipts_with_pending_quantities_and_the_source_invoice_first()
    {
        var (receiptId, supplier, lineId) = await ReceivedAsync();
        Assert.Empty(await _returns.SearchReceiptsAsync(null, null, TestHarness.Ct)); // sin factura no aparece
        var invoice = await InvoiceAsync(supplier.Id, receiptId);

        var found = Assert.Single(await _returns.SearchReceiptsAsync("golfo", null, TestHarness.Ct));
        Assert.Equal((receiptId, invoice.Id, 10m), (found.PurchaseReceiptId, found.InvoiceId, found.PendingQuantity));
        Assert.Single(await _returns.SearchReceiptsAsync(found.ReceiptFolio, null, TestHarness.Ct));
        Assert.Single(await _returns.SearchReceiptsAsync("F-77", supplier.Id, TestHarness.Ct));
        Assert.Empty(await _returns.SearchReceiptsAsync("otro proveedor", null, TestHarness.Ct));

        _harness.ActAs(AppRoles.Inventory, "almacen-1");
        var created = await CreateAsync(receiptId, lineId, 10m);
        Assert.Empty(await _returns.SearchReceiptsAsync(null, null, TestHarness.Ct)); // ya no queda nada por devolver
        var targets = await _returns.OpenInvoicesAsync(created.Id, TestHarness.Ct);
        Assert.True(Assert.Single(targets).IsSourceInvoice);
    }

    [Fact]
    public async Task Only_requested_returns_are_cancelled_and_cancelled_quantities_are_free_again()
    {
        var (receiptId, supplier, lineId) = await ReceivedAsync();
        await InvoiceAsync(supplier.Id, receiptId);
        _harness.ActAs(AppRoles.Inventory, "almacen-1");
        var first = await CreateAsync(receiptId, lineId, 10m);
        var none = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(receiptId, lineId, 1m));
        Assert.Equal("supplier_return.quantity_exceeded", none.ErrorCode);
        var cancelled = await _returns.CancelAsync(first.Id, new CancelPayablesDocumentRequest { Reason = "Se negoció descuento en su lugar" }, TestHarness.Ct);
        Assert.Equal("Cancelled", cancelled.Status);
        var again = await CreateAsync(receiptId, lineId, 2m);
        Assert.Equal("Requested", again.Status);
        Assert.Equal(10m, (await _returns.ReturnableAsync(receiptId, TestHarness.Ct)).Lines.Single().AcceptedQuantity);
    }

    // ------------------------------------------------------------------ Apoyo

    private Task<SupplierReturnResponse> CreateAsync(int receiptId, int lineId, decimal quantity) =>
        _returns.CreateAsync(new CreateSupplierReturnRequest
        {
            PurchaseReceiptId = receiptId, Reason = "Material con defecto de fábrica",
            Lines = [new SupplierReturnLineRequest { PurchaseReceiptLineId = lineId, Quantity = quantity }],
        }, TestHarness.Ct);

    /// <summary>OC aprobada y recibida completa (10 piezas a 100 MXN).</summary>
    private async Task<(int ReceiptId, Supplier Supplier, int LineId)> ReceivedAsync()
    {
        _harness.ActAs(AppRoles.Purchasing, "buyer-1");
        var supplier = new Supplier { SupplierCode = "PRV-R", LegalName = "Cementos del Golfo", TaxId = "CGO010101AA1", IsActive = true, Country = "MX", CreditDays = 30 };
        _harness.Db.Suppliers.Add(supplier);
        var stock = await _harness.AddStockAsync(onHand: 0m);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        material.IsPurchasable = true;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        var request = await _purchases.CreateRequestAsync(new CreatePurchaseRequestRequest
        {
            DestinationWarehouseId = 1, SupplierId = supplier.Id, Lines = [new PurchaseRequestLineRequest { MaterialId = material.Id, Quantity = 10m, UnitCost = 100m }],
        }, TestHarness.Ct);
        await _purchases.ConvertToOrderAsync(request.Id, TestHarness.Ct);
        await _purchases.ApproveAsync(request.Id, TestHarness.Ct);
        await _purchases.ReceiveAsync(request.Id, new ReceivePurchaseOrderRequest(), TestHarness.Ct);
        var receipt = await _harness.Db.PurchaseReceipts.AsNoTracking().Include(item => item.Lines).SingleAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        return (receipt.Id, supplier, receipt.Lines.Single().Id);
    }

    /// <summary>Factura manual de 1,000 + IVA ligada a la recepción y autorizada por Dirección.</summary>
    private async Task<SupplierInvoiceResponse> InvoiceAsync(int supplierId, int receiptId)
    {
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplierId, ReceiptIds = [receiptId], SupplierFolio = "F-77", IssueDate = new DateTime(2026, 11, 5), Subtotal = 1_000m, TaxAmount = 160m,
            ManualJustification = "Proveedor sin CFDI disponible (prueba de devoluciones)",
        }, TestHarness.Ct);
        _harness.ActAs(AppRoles.Direction, "direccion-1");
        invoice = await _payables.AuthorizeInvoiceAsync(invoice.Id, new ReviewSupplierInvoiceRequest { Notes = "Autorizada para pruebas" }, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        return invoice;
    }
}
