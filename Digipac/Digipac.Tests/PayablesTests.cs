using System.Globalization;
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

/// <summary>Cuentas por pagar · Etapa 2 (017): CFDI de proveedor, match de tres vías, autorizaciones, pagos, USD y antigüedad.</summary>
public sealed class PayablesTests : IDisposable
{
    private const string CompanyRfc = "EKU9003173C9";
    private readonly TestHarness _harness = new(AppRoles.Purchasing, "buyer-1");
    private readonly PurchaseOrderService _purchases;
    private readonly PayablesService _payables;

    public PayablesTests()
    {
        _purchases = new PurchaseOrderService(_harness.Db, _harness.User, _harness.Posting, _harness.Reservations,
            new AccountingPostingService(_harness.Db, _harness.Clock), new ConfigurationBuilder().Build());
        _payables = new PayablesService(_harness.Db, _harness.User, _harness.Clock, new AccountingPostingService(_harness.Db, _harness.Clock),
            new CompanyFiscalProfile("EMPRESA DE PRUEBAS", CompanyRfc, "601", "97000", "A", "P"), new ConfigurationBuilder().Build());
    }

    public void Dispose() => _harness.Dispose();

    // ------------------------------------------------------------------ Facturas y match de tres vías

    [Fact]
    public async Task Matched_xml_invoice_is_open_and_reclassifies_201_02_to_201_01_with_pending_vat()
    {
        var (receiptId, supplier) = await ReceivedAsync(); // 10 × 100 = 1,000 MXN
        _harness.ActAs(AppRoles.Accounting, "conta-1");

        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1000m, 160m),
        }, TestHarness.Ct);

        Assert.Equal("Open", invoice.Status);
        Assert.Equal("Matched", invoice.MatchStatus);
        Assert.Equal("Xml", invoice.CaptureMode);
        Assert.Equal(1160m, invoice.Balance);
        Assert.Equal(1160m, invoice.TotalMxn);
        Assert.Contains("FPR-", invoice.Folio);
        Assert.Equal(new DateTime(2026, 12, 5), invoice.DueDate); // emisión 05/11 + 30 días de crédito
        Assert.NotNull(invoice.AccountingEntryFolio);
        Assert.Contains(PayablesActions.Pay, invoice.AvailableActions);

        var lines = await EntryLinesAsync(AccountingSources.SupplierInvoice, invoice.Id);
        Assert.Equal(lines.Sum(line => line.Debit), lines.Sum(line => line.Credit));
        Assert.Equal(1000m, Debit(lines, "201.02"));
        Assert.Equal(160m, Debit(lines, "119.01"));
        Assert.Equal(1160m, Credit(lines, "201.01"));

        var pending = await _payables.UninvoicedReceiptsAsync(null, null, TestHarness.Ct);
        Assert.Empty(pending.Items);
        Assert.Equal(0m, pending.LedgerBalanceMxn); // 201.02 queda en cero: provisión de la recepción menos factura
    }

    [Fact]
    public async Task Invoice_above_tolerance_waits_for_direction_and_posts_the_price_variance()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1050m, 168m),
        }, TestHarness.Ct);

        Assert.Equal("PendingAuthorization", invoice.Status);
        Assert.Equal("Variance", invoice.MatchStatus);
        Assert.Equal(50m, invoice.MatchVariance);
        Assert.Equal(5m, invoice.MatchVariancePercent);
        Assert.Null(invoice.AccountingEntryFolio);
        Assert.DoesNotContain(PayablesActions.Pay, invoice.AvailableActions);
        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(() => PayAsync(supplier.Id, invoice.Id, 100m));
        Assert.Equal("payables.invoice_pending_authorization", blocked.ErrorCode);

        _harness.ActAs(AppRoles.Direction, "dir-1");
        var authorized = await _payables.AuthorizeInvoiceAsync(invoice.Id, new ReviewSupplierInvoiceRequest { Notes = "Aumento de lista aceptado por Dirección" }, TestHarness.Ct);
        Assert.Equal("Open", authorized.Status);
        Assert.Equal("dir-1", authorized.ReviewedByUserId);

        var lines = await EntryLinesAsync(AccountingSources.SupplierInvoice, invoice.Id);
        Assert.Equal(lines.Sum(line => line.Debit), lines.Sum(line => line.Credit));
        Assert.Equal(1000m, Debit(lines, "201.02"));
        Assert.Equal(50m, Debit(lines, "504.01"));
        Assert.Equal(1218m, Credit(lines, "201.01"));
    }

    [Fact]
    public async Task Small_difference_within_tolerance_does_not_need_authorization()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1005m, 160.80m),
        }, TestHarness.Ct);

        Assert.Equal("Open", invoice.Status);
        Assert.Equal("WithinTolerance", invoice.MatchStatus); // 0.5% ≤ 1%
    }

    [Fact]
    public async Task Capturer_cannot_authorize_and_rejection_releases_the_receipt()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        _harness.ActAs(AppRoles.Accounting, "dir-1");
        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1300m, 208m),
        }, TestHarness.Ct);

        _harness.ActAs(AppRoles.Direction, "dir-1");
        var self = await Assert.ThrowsAsync<ForbiddenException>(() =>
            _payables.AuthorizeInvoiceAsync(invoice.Id, new ReviewSupplierInvoiceRequest { Notes = "Me autorizo a mí mismo" }, TestHarness.Ct));
        Assert.Equal("payables.self_authorization", self.ErrorCode);

        _harness.ActAs(AppRoles.Administrator, "admin-1");
        var rejected = await _payables.RejectInvoiceAsync(invoice.Id, new ReviewSupplierInvoiceRequest { Notes = "Precio no pactado con Compras" }, TestHarness.Ct);
        Assert.Equal("Rejected", rejected.Status);
        Assert.False(rejected.Receipts.Single().IsActive);

        var pending = await _payables.UninvoicedReceiptsAsync(null, null, TestHarness.Ct);
        Assert.Equal(receiptId, pending.Items.Single().PurchaseReceiptId);
        Assert.Equal(1000m, pending.LedgerBalanceMxn);
    }

    [Fact]
    public async Task Manual_capture_requires_justification_and_authorization()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var request = new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], SupplierFolio = "B-77", IssueDate = new DateTime(2026, 11, 6),
            Subtotal = 1000m, TaxAmount = 160m,
        };

        var missing = await Assert.ThrowsAsync<BadRequestException>(() => _payables.CreateInvoiceAsync(request, TestHarness.Ct));
        Assert.Equal("payables.manual_justification_required", missing.ErrorCode);

        request.ManualJustification = "El proveedor no ha enviado el XML; se paga contra remisión firmada";
        var invoice = await _payables.CreateInvoiceAsync(request, TestHarness.Ct);
        Assert.Equal("Manual", invoice.CaptureMode);
        Assert.Equal("PendingAuthorization", invoice.Status);
        Assert.Equal("Matched", invoice.MatchStatus);
        Assert.StartsWith("Captura manual", invoice.AuthorizationReason);
        Assert.Equal(1160m, invoice.Total);
    }

    [Theory]
    [InlineData("XAXX010101000", CompanyRfc, "payables.xml_issuer_mismatch")]
    [InlineData(null, "AAA010101AAA", "payables.xml_receiver_mismatch")]
    public async Task Xml_must_be_issued_by_the_supplier_to_the_company(string? issuer, string receiver, string code)
    {
        var (receiptId, supplier) = await ReceivedAsync();
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(issuer ?? supplier.TaxId, 1000m, 160m, receiver: receiver),
        }, TestHarness.Ct));
        Assert.Equal(code, error.ErrorCode);
    }

    [Fact]
    public async Task Same_uuid_and_same_receipt_cannot_be_invoiced_twice()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        var (otherReceipt, _) = await ReceivedAsync(supplier);
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var uuid = Guid.NewGuid().ToString().ToUpperInvariant();
        await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1000m, 160m, uuid: uuid),
        }, TestHarness.Ct);

        var duplicate = await Assert.ThrowsAsync<ConflictException>(() => _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [otherReceipt], Xml = Cfdi(supplier.TaxId, 1000m, 160m, uuid: uuid, folio: "F-200"),
        }, TestHarness.Ct));
        Assert.Equal("payables.duplicate_uuid", duplicate.ErrorCode);

        var taken = await Assert.ThrowsAsync<ConflictException>(() => _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1000m, 160m, folio: "F-300"),
        }, TestHarness.Ct));
        Assert.Equal("payables.receipt_already_invoiced", taken.ErrorCode);
    }

    [Fact]
    public void Reader_rejects_dtd_unstamped_non_income_and_unbalanced_cfdi()
    {
        const string rfc = "CGO010101AAA";
        Assert.Equal("payables.xml_invalid", Assert.Throws<BadRequestException>(() => SupplierCfdiReader.Read(
            "<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY e SYSTEM \"file:///etc/passwd\">]><x>&e;</x>")).ErrorCode);
        Assert.Equal("payables.xml_not_stamped", Assert.Throws<BadRequestException>(() => SupplierCfdiReader.Read(Cfdi(rfc, 100m, 16m, uuid: ""))).ErrorCode);
        Assert.Equal("payables.xml_not_income", Assert.Throws<BadRequestException>(() => SupplierCfdiReader.Read(Cfdi(rfc, 100m, 16m, type: "E"))).ErrorCode);
        Assert.Equal("payables.xml_totals_mismatch", Assert.Throws<BadRequestException>(() => SupplierCfdiReader.Read(Cfdi(rfc, 100m, 16m, total: 120m))).ErrorCode);
        Assert.Equal("payables.xml_not_cfdi", Assert.Throws<BadRequestException>(() => SupplierCfdiReader.Read("<Comprobante/>")).ErrorCode);

        var cfdi = SupplierCfdiReader.Read(Cfdi(rfc, 1000m, 160m, retIsr: 100m, retIva: 106.67m));
        Assert.Equal(953.33m, cfdi.Total);
        Assert.Equal(100m, cfdi.WithheldIsr);
        Assert.Equal(106.67m, cfdi.WithheldVat);
        Assert.Equal("PPD", cfdi.PaymentMethod);
    }

    // ------------------------------------------------------------------ Pagos

    [Fact]
    public async Task Partial_then_total_payment_settles_the_invoice_and_moves_all_the_vat_to_paid()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1000m, 160m),
        }, TestHarness.Ct);

        var first = await PayAsync(supplier.Id, invoice.Id, 580m);
        Assert.Contains("PPR-", first.Folio);
        Assert.Equal(580m, first.AmountMxn);
        var afterFirst = await _payables.GetInvoiceAsync(invoice.Id, null, TestHarness.Ct);
        Assert.Equal("Open", afterFirst.Status);
        Assert.Equal(580m, afterFirst.Balance);

        var over = await Assert.ThrowsAsync<BusinessRuleException>(() => PayAsync(supplier.Id, invoice.Id, 600m));
        Assert.Equal("payables.overpayment", over.ErrorCode);

        await PayAsync(supplier.Id, invoice.Id, 580m);
        var paid = await _payables.GetInvoiceAsync(invoice.Id, null, TestHarness.Ct);
        Assert.Equal("Paid", paid.Status);
        Assert.Equal(0m, paid.Balance);
        Assert.Equal(2, paid.Payments.Count);

        var all = await AllLinesAsync();
        Assert.Equal(0m, Net(all, "201.01"));
        Assert.Equal(0m, Net(all, "119.01"));
        Assert.Equal(160m, Net(all, "118.01"));
        Assert.Equal(-1160m, Net(all, "102.01"));
    }

    [Fact]
    public async Task Payment_requires_reference_and_same_currency_and_rejects_other_suppliers()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        var (_, other) = await ReceivedAsync();
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1000m, 160m),
        }, TestHarness.Ct);

        var noReference = await Assert.ThrowsAsync<BadRequestException>(() => _payables.CreatePaymentAsync(new CreateSupplierPaymentRequest
        {
            SupplierId = supplier.Id, Method = SupplierPaymentMethod.Transfer, Applications = [new() { InvoiceId = invoice.Id, Amount = 10m }],
        }, TestHarness.Ct));
        Assert.Equal("payables.reference_required", noReference.ErrorCode);

        var usd = await Assert.ThrowsAsync<BusinessRuleException>(() => _payables.CreatePaymentAsync(new CreateSupplierPaymentRequest
        {
            SupplierId = supplier.Id, Method = SupplierPaymentMethod.Cash, Currency = Currencies.Usd, ExchangeRate = 18m,
            Applications = [new() { InvoiceId = invoice.Id, Amount = 10m }],
        }, TestHarness.Ct));
        Assert.Equal("payables.currency_mismatch", usd.ErrorCode);

        var foreign = await Assert.ThrowsAsync<BusinessRuleException>(() => PayAsync(other.Id, invoice.Id, 10m));
        Assert.Equal("payables.invoice_other_supplier", foreign.ErrorCode);
    }

    [Fact]
    public async Task Usd_cycle_books_exchange_differences_and_clears_201_accounts()
    {
        var supplier = await AddSupplierAsync(foreign: true);
        var (receiptId, _) = await ReceivedAsync(supplier, Currencies.Usd, orderRate: 18m, unitCost: 5.5m, receiptRate: 18.5m); // 55 USD → 1,017.50 MXN
        _harness.ActAs(AppRoles.Accounting, "conta-1");

        var xml = await Assert.ThrowsAsync<BusinessRuleException>(() => _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 55m, 0m, currency: "USD", rate: 19m),
        }, TestHarness.Ct));
        Assert.Equal("payables.xml_foreign_supplier", xml.ErrorCode);

        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], SupplierFolio = "INV-5501", IssueDate = new DateTime(2026, 11, 7),
            Currency = Currencies.Usd, ExchangeRate = 19m, Subtotal = 55m,
            ManualJustification = "Proveedor extranjero (Texas): factura comercial sin CFDI",
        }, TestHarness.Ct);
        Assert.Equal(1045m, invoice.TotalMxn);

        _harness.ActAs(AppRoles.Direction, "dir-1");
        await _payables.AuthorizeInvoiceAsync(invoice.Id, new ReviewSupplierInvoiceRequest { Notes = "Importación de varilla autorizada" }, TestHarness.Ct);

        var invoiceLines = await EntryLinesAsync(AccountingSources.SupplierInvoice, invoice.Id);
        Assert.Equal(1017.5m, Debit(invoiceLines, "201.02"));
        Assert.Equal(27.5m, Debit(invoiceLines, "701.01")); // TC 18.5 → 19
        Assert.Equal(1045m, Credit(invoiceLines, "201.01"));

        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var payment = await _payables.CreatePaymentAsync(new CreateSupplierPaymentRequest
        {
            SupplierId = supplier.Id, Method = SupplierPaymentMethod.Transfer, Reference = "WIRE-1", Currency = Currencies.Usd, ExchangeRate = 18m,
            Applications = [new() { InvoiceId = invoice.Id, Amount = 55m }],
        }, TestHarness.Ct);
        Assert.Equal(990m, payment.AmountMxn);
        Assert.Equal(55m, payment.ExchangeDifferenceMxn); // 1,045 − 990: utilidad cambiaria

        var all = await AllLinesAsync();
        Assert.Equal(0m, Net(all, "201.01"));
        Assert.Equal(0m, Net(all, "201.02"));
        Assert.Equal(-55m, Net(all, "702.01"));
        Assert.Equal(-990m, Net(all, "102.01"));
    }

    [Fact]
    public async Task Cancelling_a_payment_restores_the_balance_and_reverses_its_entry()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        var invoice = await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1000m, 160m),
        }, TestHarness.Ct);
        var payment = await PayAsync(supplier.Id, invoice.Id, 1160m);

        var blocked = await Assert.ThrowsAsync<ConflictException>(() =>
            _payables.CancelInvoiceAsync(invoice.Id, new CancelPayablesDocumentRequest { Reason = "Factura duplicada por error" }, TestHarness.Ct));
        Assert.Equal("payables.invoice_not_cancellable", blocked.ErrorCode); // pagada

        var cancelled = await _payables.CancelPaymentAsync(payment.Id, new CancelPayablesDocumentRequest { Reason = "Transferencia devuelta por el banco" }, TestHarness.Ct);
        Assert.Equal("Cancelled", cancelled.Status);
        var reopened = await _payables.GetInvoiceAsync(invoice.Id, null, TestHarness.Ct);
        Assert.Equal("Open", reopened.Status);
        Assert.Equal(1160m, reopened.Balance);
        Assert.Contains(PayablesActions.Cancel, reopened.AvailableActions);

        var all = await AllLinesAsync();
        Assert.Equal(-1160m, Net(all, "201.01"));
        Assert.Equal(0m, Net(all, "102.01"));
        Assert.Equal(0m, Net(all, "118.01"));

        await _payables.CancelInvoiceAsync(invoice.Id, new CancelPayablesDocumentRequest { Reason = "Proveedor emitió nota de crédito total" }, TestHarness.Ct);
        all = await AllLinesAsync();
        Assert.Equal(0m, Net(all, "201.01"));
        Assert.Equal(-1000m, Net(all, "201.02")); // la recepción vuelve a estar por facturar
        Assert.Single((await _payables.UninvoicedReceiptsAsync(null, null, TestHarness.Ct)).Items);
    }

    // ------------------------------------------------------------------ Antigüedad y periodo

    [Fact]
    public async Task Aging_groups_open_balances_by_supplier_and_bucket()
    {
        var (firstReceipt, supplier) = await ReceivedAsync();
        var (secondReceipt, _) = await ReceivedAsync(supplier);
        _harness.ActAs(AppRoles.Accounting, "conta-1");
        await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [firstReceipt], Xml = Cfdi(supplier.TaxId, 1000m, 160m, issued: "2026-09-01"),
            DueDate = new DateTime(2026, 9, 20),
        }, TestHarness.Ct);
        await _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [secondReceipt], Xml = Cfdi(supplier.TaxId, 1000m, 160m, folio: "F-101"),
        }, TestHarness.Ct);

        var aging = await _payables.AgingAsync(null, null, TestHarness.Ct);
        var row = aging.Rows.Single();
        Assert.Equal(2, row.OpenInvoices);
        Assert.Equal(1160m, row.Current);
        Assert.Equal(1160m, row.Days31To60); // vencida el 20/09: 49 días al 08/11
        Assert.Equal(2320m, aging.Totals.TotalMxn);

        var overdue = await _payables.ListInvoicesAsync(null, null, null, null, overdueOnly: true, null, TestHarness.Ct);
        Assert.Equal(49, overdue.Single().DaysOverdue);

        var payable = await _payables.ListInvoicesAsync("Payable", null, null, null, false, null, TestHarness.Ct);
        var xlsx = PayablesService.AgingToXlsx(aging, payable);
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(xlsx), System.IO.Compression.ZipArchiveMode.Read);
        using var workbook = new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());
        var workbookXml = await workbook.ReadToEndAsync(TestHarness.Ct);
        Assert.Contains("name=\"Por proveedor\"", workbookXml);
        Assert.Contains("name=\"Facturas por pagar\"", workbookXml);
        using var detail = new StreamReader(zip.GetEntry("xl/worksheets/sheet2.xml")!.Open());
        var detailXml = await detail.ReadToEndAsync(TestHarness.Ct);
        Assert.Contains(overdue.Single().Folio, detailXml);
        Assert.Contains("31-60 días", detailXml);
    }

    [Fact]
    public async Task Closed_period_blocks_new_payables_documents()
    {
        var (receiptId, supplier) = await ReceivedAsync();
        _harness.Db.AccountingPeriodCloses.Add(new AccountingPeriodClose { Year = 2026, Month = 11, ClosedAtUtc = TestHarness.NowUtc, ClosedByUserId = "conta-1" });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.ActAs(AppRoles.Accounting, "conta-1");

        var error = await Assert.ThrowsAsync<ConflictException>(() => _payables.CreateInvoiceAsync(new CreateSupplierInvoiceRequest
        {
            SupplierId = supplier.Id, ReceiptIds = [receiptId], Xml = Cfdi(supplier.TaxId, 1000m, 160m),
        }, TestHarness.Ct));
        Assert.Equal("period.closed", error.ErrorCode);
    }

    // ------------------------------------------------------------------ Apoyo

    private async Task<Supplier> AddSupplierAsync(bool foreign = false)
    {
        var count = await _harness.Db.Suppliers.CountAsync(TestHarness.Ct) + 1;
        var supplier = new Supplier
        {
            SupplierCode = $"PRV-{count}", LegalName = foreign ? $"Steel Supply {count} Inc" : $"Cementos del Golfo {count}",
            TaxId = foreign ? $"98-77{count:000}" : $"CGO0101{count:00}AA{count % 10}", IsActive = true, IsForeign = foreign,
            Country = foreign ? "US" : "MX", DefaultCurrency = foreign ? Currencies.Usd : Currencies.Mxn, CreditDays = 30,
        };
        _harness.Db.Suppliers.Add(supplier);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return supplier;
    }

    /// <summary>OC aprobada y recibida completa (10 piezas) como Compras; devuelve la recepción y el proveedor.</summary>
    private async Task<(int ReceiptId, Supplier Supplier)> ReceivedAsync(Supplier? supplier = null, string currency = Currencies.Mxn,
        decimal? orderRate = null, decimal unitCost = 100m, decimal? receiptRate = null)
    {
        _harness.ActAs(AppRoles.Purchasing, "buyer-1");
        supplier ??= await AddSupplierAsync();
        var stock = await _harness.AddStockAsync(onHand: 0m);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        material.IsPurchasable = true;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var request = await _purchases.CreateRequestAsync(new CreatePurchaseRequestRequest
        {
            DestinationWarehouseId = 1, SupplierId = supplier.Id, Currency = currency, ExchangeRate = orderRate,
            Lines = [new PurchaseRequestLineRequest { MaterialId = material.Id, Quantity = 10m, UnitCost = unitCost }],
        }, TestHarness.Ct);
        await _purchases.ConvertToOrderAsync(request.Id, TestHarness.Ct);
        await _purchases.ApproveAsync(request.Id, TestHarness.Ct);
        await _purchases.ReceiveAsync(request.Id, new ReceivePurchaseOrderRequest { ExchangeRate = receiptRate }, TestHarness.Ct);
        var receipt = await _harness.Db.PurchaseReceipts.AsNoTracking().SingleAsync(item => item.PurchaseOrderId == request.Id, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
        return (receipt.Id, supplier);
    }

    private Task<SupplierPaymentResponse> PayAsync(int supplierId, int invoiceId, decimal amount) =>
        _payables.CreatePaymentAsync(new CreateSupplierPaymentRequest
        {
            SupplierId = supplierId, Method = SupplierPaymentMethod.Transfer, Reference = $"SPEI-{amount:0}",
            Applications = [new SupplierPaymentApplicationRequest { InvoiceId = invoiceId, Amount = amount }],
        }, TestHarness.Ct);

    private async Task<List<AccountingEntryLine>> EntryLinesAsync(string sourceType, int sourceId)
    {
        var id = sourceId.ToString();
        return await _harness.Db.AccountingEntries.AsNoTracking().Where(entry => entry.SourceType == sourceType && entry.SourceId == id)
            .SelectMany(entry => entry.Lines).ToListAsync(TestHarness.Ct);
    }

    private Task<List<AccountingEntryLine>> AllLinesAsync() =>
        _harness.Db.AccountingEntries.AsNoTracking().SelectMany(entry => entry.Lines).ToListAsync(TestHarness.Ct);

    private static decimal Debit(IEnumerable<AccountingEntryLine> lines, string account) => lines.Where(line => line.AccountCode == account).Sum(line => line.Debit);

    private static decimal Credit(IEnumerable<AccountingEntryLine> lines, string account) => lines.Where(line => line.AccountCode == account).Sum(line => line.Credit);

    private static decimal Net(IEnumerable<AccountingEntryLine> lines, string account) => Debit(lines, account) - Credit(lines, account);

    private static string F(decimal value) => value.ToString("0.00####", CultureInfo.InvariantCulture);

    /// <summary>CFDI 4.0 mínimo de ingreso (por omisión emitido el 05/11/2026), con o sin retenciones.</summary>
    private static string Cfdi(string issuer, decimal subtotal, decimal tax, string receiver = CompanyRfc, string currency = "MXN", decimal? rate = null,
        string? uuid = null, string type = "I", decimal? total = null, decimal retIsr = 0m, decimal retIva = 0m, string folio = "F-100",
        string issued = "2026-11-05")
    {
        uuid ??= Guid.NewGuid().ToString().ToUpperInvariant();
        var withholdings = retIsr + retIva == 0m ? "" :
            $"<cfdi:Retenciones><cfdi:Retencion Impuesto=\"001\" Importe=\"{F(retIsr)}\"/><cfdi:Retencion Impuesto=\"002\" Importe=\"{F(retIva)}\"/></cfdi:Retenciones>";
        var retained = retIsr + retIva == 0m ? "" : $" TotalImpuestosRetenidos=\"{F(retIsr + retIva)}\"";
        var stamp = uuid.Length == 0 ? "" : $"<cfdi:Complemento><tfd:TimbreFiscalDigital Version=\"1.1\" UUID=\"{uuid}\"/></cfdi:Complemento>";
        var exchange = rate is null ? "" : $" TipoCambio=\"{F(rate.Value)}\"";
        return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <cfdi:Comprobante xmlns:cfdi="http://www.sat.gob.mx/cfd/4" xmlns:tfd="http://www.sat.gob.mx/TimbreFiscalDigital" Version="4.0" Serie="A" Folio="{folio}" Fecha="{issued}T10:15:00" SubTotal="{F(subtotal)}" Moneda="{currency}"{exchange} Total="{F(total ?? subtotal + tax - retIsr - retIva)}" TipoDeComprobante="{type}" MetodoPago="PPD" FormaPago="99" Exportacion="01" LugarExpedicion="97000">
              <cfdi:Emisor Rfc="{issuer}" Nombre="PROVEEDOR DE PRUEBAS" RegimenFiscal="601"/>
              <cfdi:Receptor Rfc="{receiver}" Nombre="EMPRESA DE PRUEBAS" DomicilioFiscalReceptor="97000" RegimenFiscalReceptor="601" UsoCFDI="G01"/>
              <cfdi:Conceptos><cfdi:Concepto ClaveProdServ="30111601" Cantidad="10" ClaveUnidad="H87" Descripcion="Cemento" ValorUnitario="{F(subtotal / 10m)}" Importe="{F(subtotal)}" ObjetoImp="02"/></cfdi:Conceptos>
              <cfdi:Impuestos TotalImpuestosTrasladados="{F(tax)}"{retained}>{withholdings}<cfdi:Traslados><cfdi:Traslado Base="{F(subtotal)}" Impuesto="002" TipoFactor="Tasa" TasaOCuota="0.160000" Importe="{F(tax)}"/></cfdi:Traslados></cfdi:Impuestos>
              {stamp}
            </cfdi:Comprobante>
            """;
    }
}
