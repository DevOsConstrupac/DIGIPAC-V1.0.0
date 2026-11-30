using System.IO.Compression;
using System.Text;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Accounting;
using Digipac.Tests.TestSupport;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

public sealed class AccountingModuleTests : IDisposable
{
    private const string UuidV4 = "^[0-9A-F]{8}-[0-9A-F]{4}-4[0-9A-F]{3}-[89AB][0-9A-F]{3}-[0-9A-F]{12}$";

    private readonly TestHarness _harness = new(AppRoles.Sales, "seller-1");
    private readonly SalesAccountingStack _stack;

    public AccountingModuleTests() => _stack = new SalesAccountingStack(_harness);

    public void Dispose() => _harness.Dispose();

    private SalesOrderService Sales => _stack.Sales;

    private async Task<Material> MaterialAsync(decimal onHand, decimal taxRate = 16m, decimal iepsRate = 0m)
    {
        var stock = await _harness.AddStockAsync(onHand);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        material.TaxRate = taxRate;
        material.IepsRate = iepsRate;
        material.SuggestedPrice = 100m;
        material.SatCode = "30111601";
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return material;
    }

    private static CreateSalesOrderRequest Sale(SalesPaymentRequest payment, int? customerId, params SalesOrderLineRequest[] lines) => new()
    {
        Customer = "Constructora del Sureste",
        CustomerId = customerId,
        CustomerPhone = "9991234567",
        Weight = 500m,
        DeliveryAddress = "Calle 60 #500, Centro, Mérida",
        Sector = "Centro",
        WarehouseId = 1,
        Lines = [.. lines],
        Payment = payment,
    };

    private static SalesOrderLineRequest Line(Material material, decimal quantity, decimal price = 100m,
        string action = SalesOrderService.Reserve, decimal? discount = null) =>
        new() { MaterialId = material.Id, Quantity = quantity, UnitPrice = price, FulfillmentAction = action, DiscountAmount = discount };

    private static SalesPaymentRequest Cash(decimal tendered) => new() { Method = SalesPaymentMethod.Cash, AmountTendered = tendered };

    private static SalesPaymentRequest Credit(int evaluationId, decimal down = 0m, PaymentInstrument instrument = PaymentInstrument.Cash,
        decimal? tendered = null, string? reference = null) => new()
    {
        Method = SalesPaymentMethod.Credit,
        CreditEvaluationId = evaluationId,
        DownPayment = down,
        DownPaymentInstrument = instrument,
        AmountTendered = tendered,
        Reference = reference,
    };

    private async Task AssertEntriesBalancedAsync()
    {
        var entries = await _harness.Db.AccountingEntries.AsNoTracking().Include(item => item.Lines).ToListAsync(TestHarness.Ct);
        Assert.NotEmpty(entries);
        Assert.All(entries, entry => Assert.Equal(entry.Lines.Sum(line => line.Debit), entry.Lines.Sum(line => line.Credit)));
    }

    // ---- A. Inventario: bloqueo sin stock, traspaso y reserva

    [Fact]
    public async Task Sale_without_local_stock_is_blocked_and_transfer_reserves_stock_in_another_branch()
    {
        var cement = await MaterialAsync(onHand: 0m);
        await _harness.EnsureWarehouseAsync(2);
        _harness.Db.WarehouseStocks.Add(new WarehouseStock
        {
            WarehouseId = 2, MaterialId = cement.Id, QuantityOnHand = 40m, AverageUnitCost = 100m, RowVersion = TestHarness.NewVersion(),
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var blocked = await Assert.ThrowsAsync<ConflictException>(() => Sales.CreateAsync(Sale(Cash(1160m), null, Line(cement, 10m)), TestHarness.Ct));
        Assert.Equal("sales.insufficient_stock", blocked.ErrorCode);
        Assert.Empty(await _harness.Db.CfdiInvoices.ToListAsync(TestHarness.Ct));

        var sale = await Sales.CreateAsync(Sale(Cash(1160m), null, Line(cement, 10m, action: SalesOrderService.Transfer)), TestHarness.Ct);
        var transfer = await _harness.Db.WarehouseTransfers.AsNoTracking().Include(item => item.Lines)
            .SingleAsync(item => item.DeliveryOrderId == sale.Id, TestHarness.Ct);
        Assert.Equal((2, 1), (transfer.SourceWarehouseId, transfer.DestinationWarehouseId));
        Assert.Equal(10m, Assert.Single(transfer.Lines).Quantity);

        var origin = await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(item => item.WarehouseId == 2 && item.MaterialId == cement.Id, TestHarness.Ct);
        Assert.Equal(10m, origin.QuantityReserved);

        var nowhere = await Assert.ThrowsAsync<ConflictException>(() =>
            Sales.CreateAsync(Sale(Cash(5000m), null, Line(cement, 31m, action: SalesOrderService.Transfer)), TestHarness.Ct));
        Assert.Equal("sales.insufficient_transfer_stock", nowhere.ErrorCode);
    }

    // ---- B. Evaluación de crédito

    [Fact]
    public void Debt_rule_limits_a_100k_request_against_90k_monthly_income()
    {
        var result = CreditEvaluationService.Decide(CreditPolicy.Default, 720, 90_000m, 100_000m, openBalance: 0m, externalDebt: 0m, creditLimit: null);

        Assert.Equal(CreditDecision.Limited, result.Decision);
        Assert.Equal(90_000m, result.MaxApprovedAmount);
        Assert.Contains("supera la capacidad de pago", Assert.Single(result.Reasons));

        var withDebt = CreditEvaluationService.Decide(CreditPolicy.Default, 720, 90_000m, 25_000m, openBalance: 30_000m, externalDebt: 20_000m, creditLimit: 60_000m);
        Assert.Equal((CreditDecision.Approved, 30_000m, 25_000m), (withDebt.Decision, withDebt.PaymentCapacity, withDebt.MaxApprovedAmount));
    }

    [Fact]
    public async Task Credit_sale_beyond_payment_capacity_is_rejected_until_the_difference_is_paid_upfront()
    {
        var rebar = await MaterialAsync(onHand: 2_000m, taxRate: 0m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m);
        var evaluation = await _stack.EvaluateAsync(customer, 100_000m);

        Assert.Equal(nameof(CreditDecision.Limited), evaluation.Decision);
        Assert.Equal(90_000m, evaluation.MaxApprovedAmount);
        Assert.Equal((720, "Bueno"), (evaluation.Score, evaluation.ScoreBand));

        var rejected = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Sales.CreateAsync(Sale(Credit(evaluation.Id), customer.Id, Line(rebar, 1_000m)), TestHarness.Ct));
        Assert.Equal("credit.exceeds_approval", rejected.ErrorCode);
        Assert.Contains("10,000.00", rejected.Message);
        Assert.Empty(await _harness.Db.DeliveryOrders.ToListAsync(TestHarness.Ct));
        Assert.Equal(0m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityReserved);

        var sale = await Sales.CreateAsync(Sale(
            Credit(evaluation.Id, down: 10_000m, instrument: PaymentInstrument.BankTransfer, reference: "SPEI-77120"), customer.Id, Line(rebar, 1_000m)), TestHarness.Ct);
        Assert.Equal(90_000m, sale.BalanceDue);
        Assert.Equal(90_000m, sale.Fiscal!.ReceivableBalance);
    }

    [Fact]
    public async Task Low_score_in_the_delivered_history_rejects_credit()
    {
        var stack = new SalesAccountingStack(_harness, historyScore: 540);
        var cement = await MaterialAsync(onHand: 50m);
        var customer = await stack.CreditCustomerAsync(monthlyIncome: 500_000m);

        var evaluation = await stack.EvaluateAsync(customer, 5_000m);
        Assert.Equal(nameof(CreditDecision.Rejected), evaluation.Decision);
        Assert.Equal(0m, evaluation.MaxApprovedAmount);
        Assert.Equal("Deficiente", evaluation.ScoreBand);
        Assert.Contains(evaluation.Reasons, reason => reason.Contains("540"));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            stack.Sales.CreateAsync(Sale(Credit(evaluation.Id), customer.Id, Line(cement, 1m)), TestHarness.Ct));
        Assert.Equal("credit.rejected", error.ErrorCode);
    }

    [Fact]
    public async Task Credit_requires_a_candidate_customer_and_an_evaluation()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var regular = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, candidate: false);

        var notCandidate = await Assert.ThrowsAsync<BusinessRuleException>(() => _stack.EvaluateAsync(regular, 1_000m));
        Assert.Equal("credit.not_candidate", notCandidate.ErrorCode);

        var anonymous = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Sales.CreateAsync(Sale(new SalesPaymentRequest { Method = SalesPaymentMethod.Credit }, null, Line(cement, 1m)), TestHarness.Ct));
        Assert.Equal("credit.customer_required", anonymous.ErrorCode);

        var candidate = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, rfc: "GODE561231GR8");
        var missing = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Sales.CreateAsync(Sale(new SalesPaymentRequest { Method = SalesPaymentMethod.Credit }, candidate.Id, Line(cement, 1m)), TestHarness.Ct));
        Assert.Equal("credit.evaluation_required", missing.ErrorCode);
    }

    // ---- C. Venta a crédito (PPD), CxC a 30 días y complementos de pago

    [Fact]
    public async Task Credit_sale_issues_stamped_ppd_invoice_and_moves_the_balance_to_receivables_due_in_30_days()
    {
        var cement = await MaterialAsync(onHand: 100m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var evaluation = await _stack.EvaluateAsync(customer, 1_000m);
        Assert.Equal(nameof(CreditDecision.Approved), evaluation.Decision);

        var sale = await Sales.CreateAsync(Sale(Credit(evaluation.Id, down: 160m, tendered: 200m), customer.Id, Line(cement, 10m)), TestHarness.Ct);

        Assert.Equal((1_160m, 1_000m, 40m), (sale.Total, sale.BalanceDue, sale.ChangeGiven));
        var fiscal = sale.Fiscal!;
        Assert.Equal((SatCatalogs.Ppd, nameof(CfdiStatus.Stamped)), (fiscal.PaymentMethodCode, fiscal.InvoiceStatus));
        Assert.Matches(UuidV4, fiscal.InvoiceUuid!);
        Assert.Equal(new DateTime(2026, 12, 8), fiscal.DueDate);
        Assert.Equal(1_000m, fiscal.ReceivableBalance);

        var downPayment = Assert.Single(fiscal.Complements);
        Assert.Equal((1, 1_160m, 160m, 1_000m, "01"), (downPayment.PartialityNumber, downPayment.PreviousBalance, downPayment.Amount, downPayment.NewBalance, downPayment.PaymentFormCode));
        Assert.Equal(nameof(CfdiStatus.Stamped), downPayment.ComplementStatus);

        var invoice = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(item => item.Id == fiscal.InvoiceId, TestHarness.Ct);
        Assert.Equal(("99", "G01", SalesAccountingStack.CreditRfc), (invoice.PaymentFormCode, invoice.CfdiUse, invoice.ReceiverRfc));
        Assert.Contains("MetodoPago=\"PPD\"", invoice.Xml);
        Assert.Contains($"UUID=\"{invoice.Uuid}\"", invoice.Xml);
        Assert.Contains("ClaveProdServ=\"30111601\"", invoice.Xml);

        var rep = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(item => item.Type == CfdiType.Payment, TestHarness.Ct);
        Assert.Contains("TipoDeComprobante=\"P\"", rep.Xml);
        Assert.Contains($"IdDocumento=\"{invoice.Uuid}\"", rep.Xml);
        Assert.Contains("ImpSaldoAnt=\"1160.00\"", rep.Xml);
        Assert.Contains("ImpSaldoInsoluto=\"1000.00\"", rep.Xml);
        Assert.Contains("UsoCFDI=\"CP01\"", rep.Xml);

        var used = await Assert.ThrowsAsync<ConflictException>(() =>
            Sales.CreateAsync(Sale(Credit(evaluation.Id), customer.Id, Line(cement, 1m)), TestHarness.Ct));
        Assert.Equal("credit.evaluation_used", used.ErrorCode);

        var cut = Assert.Single((await _stack.Cash.SummaryAsync(null, null, 1, TestHarness.Ct)).Cuts);
        Assert.Equal((160m, 160m), (cut.Cash, cut.Total));
        await AssertEntriesBalancedAsync();
    }

    [Fact]
    public async Task Receivable_payments_issue_prorated_payment_complements_until_settled()
    {
        var cement = await MaterialAsync(onHand: 100m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var evaluation = await _stack.EvaluateAsync(customer, 1_160m);
        var sale = await Sales.CreateAsync(Sale(Credit(evaluation.Id), customer.Id, Line(cement, 10m)), TestHarness.Ct);
        Assert.Empty(sale.Fiscal!.Complements);

        var half = await Sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.BankTransfer, Amount = 580m, Reference = "SPEI-4471" }, TestHarness.Ct);
        var first = Assert.Single(half.Fiscal!.Complements);
        Assert.Equal((1, 1_160m, 580m, 580m, "03"), (first.PartialityNumber, first.PreviousBalance, first.Amount, first.NewBalance, first.PaymentFormCode));
        Assert.Equal(nameof(CfdiStatus.Stamped), first.ComplementStatus);
        Assert.Matches(UuidV4, first.ComplementUuid!);

        var xml = (await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(item => item.Id == first.ComplementInvoiceId, TestHarness.Ct)).Xml!;
        Assert.Contains("TotalTrasladosBaseIVA16=\"500.00\"", xml);
        Assert.Contains("TotalTrasladosImpuestoIVA16=\"80.00\"", xml);
        Assert.Contains("MontoTotalPagos=\"580.00\"", xml);
        Assert.Contains("FormaDePagoP=\"03\"", xml);

        var settled = await Sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.DebitCard, Amount = 580m, Reference = "AUT-7781" }, TestHarness.Ct);
        Assert.Equal(2, settled.Fiscal!.Complements.Count);
        Assert.Equal("28", settled.Fiscal.Complements[1].PaymentFormCode);

        var receivable = await _stack.Receivables.GetAsync(settled.Fiscal.ReceivableId!.Value, TestHarness.Ct);
        Assert.Equal((nameof(ReceivableStatus.Paid), ReceivableSemaphores.Paid, 0m), (receivable.Status, receivable.Semaphore, receivable.Balance));

        var pendingVat = await _harness.Db.AccountingEntryLines.AsNoTracking()
            .Where(line => line.AccountCode == ChartOfAccounts.VatPending.Code).ToListAsync(TestHarness.Ct);
        Assert.Equal(pendingVat.Sum(line => line.Credit), pendingVat.Sum(line => line.Debit));
        await AssertEntriesBalancedAsync();
    }

    [Fact]
    public async Task Payment_complement_can_be_issued_later_for_a_payment_registered_without_it()
    {
        var cement = await MaterialAsync(onHand: 100m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var evaluation = await _stack.EvaluateAsync(customer, 1_160m);
        var sale = await Sales.CreateAsync(Sale(Credit(evaluation.Id), customer.Id, Line(cement, 10m)), TestHarness.Ct);

        var paid = await Sales.RegisterPaymentAsync(sale.Id, new RegisterSalesPaymentRequest
        {
            Instrument = PaymentInstrument.Cash, Amount = 300m, AmountTendered = 300m, GenerateComplement = false,
        }, TestHarness.Ct);
        var payment = Assert.Single(paid.Fiscal!.Complements);
        Assert.Null(payment.ComplementInvoiceId);

        var rep = await _stack.Accounting.GenerateComplementAsync(payment.Id, "seller-1", TestHarness.Ct);
        Assert.Equal((nameof(CfdiType.Payment), nameof(CfdiStatus.Stamped), 300m), (rep.Type, rep.Status, rep.Total));

        await Assert.ThrowsAsync<ConflictException>(() => _stack.Accounting.GenerateComplementAsync(payment.Id, "seller-1", TestHarness.Ct));
    }

    [Fact]
    public async Task Due_date_semaphore_and_aging_bucket_rules()
    {
        Assert.Equal(new DateTime(2026, 12, 8), ReceivablesService.DueDateFor(new DateTime(2026, 11, 8), 30));

        var today = new DateTime(2026, 11, 8);
        Assert.Equal(ReceivableSemaphores.Current, ReceivablesService.SemaphoreFor(ReceivableStatus.Open, new DateTime(2026, 12, 8), today, 7));
        Assert.Equal(ReceivableSemaphores.DueSoon, ReceivablesService.SemaphoreFor(ReceivableStatus.Open, new DateTime(2026, 11, 12), today, 7));
        Assert.Equal(ReceivableSemaphores.DueSoon, ReceivablesService.SemaphoreFor(ReceivableStatus.Open, today, today, 7));
        Assert.Equal(ReceivableSemaphores.Overdue, ReceivablesService.SemaphoreFor(ReceivableStatus.Open, new DateTime(2026, 11, 7), today, 7));
        Assert.Equal(ReceivableSemaphores.Paid, ReceivablesService.SemaphoreFor(ReceivableStatus.Paid, new DateTime(2026, 1, 1), today, 7));

        Assert.Equal(
            [AgingBuckets.Current, AgingBuckets.Days1To30, AgingBuckets.Days31To60, AgingBuckets.Days61To90, AgingBuckets.Over90],
            new[] { 0, 15, 45, 75, 120 }.Select(AgingBuckets.For));
        Assert.Equal([AgingRisk.Green, AgingRisk.Yellow, AgingRisk.Red], new[] { 0, 30, 31 }.Select(AgingRisk.For));

        var cement = await MaterialAsync(onHand: 100m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var evaluation = await _stack.EvaluateAsync(customer, 1_160m);
        await Sales.CreateAsync(Sale(Credit(evaluation.Id), customer.Id, Line(cement, 10m)), TestHarness.Ct);

        var receivable = await _harness.Db.AccountsReceivable.SingleAsync(TestHarness.Ct);
        receivable.DueDate = new DateTime(2026, 9, 1);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var page = await _stack.Receivables.ListAsync(null, null, null, null, null, TestHarness.Ct);
        var item = Assert.Single(page.Items);
        Assert.Equal((ReceivableSemaphores.Overdue, 68, AgingBuckets.Days61To90), (item.Semaphore, item.DaysOverdue, item.AgingBucket));
        Assert.Equal((1_160m, 1_160m, 1), (page.Summary.TotalBalance, page.Summary.Overdue, page.Summary.OverdueAccounts));
    }

    // ---- D. Contado (PUE), métodos de pago, pasarela y corte de caja

    [Theory]
    [InlineData(PaymentInstrument.Cash, "01", SalesPaymentMethod.Cash)]
    [InlineData(PaymentInstrument.CreditCard, "04", SalesPaymentMethod.Card)]
    [InlineData(PaymentInstrument.DebitCard, "28", SalesPaymentMethod.Card)]
    [InlineData(PaymentInstrument.BankTransfer, "03", SalesPaymentMethod.Cash)]
    [InlineData(PaymentInstrument.ElectronicWallet, "05", SalesPaymentMethod.Cash)]
    public async Task Cash_sale_is_stamped_as_pue_with_its_sat_payment_form_and_lands_in_the_daily_cash_cut(
        PaymentInstrument instrument, string paymentForm, SalesPaymentMethod method)
    {
        var cement = await MaterialAsync(onHand: 50m);
        var payment = new SalesPaymentRequest
        {
            Method = method,
            Instrument = instrument,
            AmountTendered = instrument == PaymentInstrument.Cash ? 1_200m : null,
            Reference = instrument == PaymentInstrument.Cash ? null : "883421",
        };

        var sale = await Sales.CreateAsync(Sale(payment, null, Line(cement, 10m)), TestHarness.Ct);

        Assert.Equal(nameof(SalesPaymentStatus.Paid), sale.PaymentStatus);
        Assert.Equal((SatCatalogs.Pue, nameof(CfdiStatus.Stamped)), (sale.Fiscal!.PaymentMethodCode, sale.Fiscal.InvoiceStatus));
        Assert.Null(sale.Fiscal.ReceivableId);

        var invoice = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((paymentForm, SatCatalogs.GenericRfc, "616", "S01", "42501"),
            (invoice.PaymentFormCode, invoice.ReceiverRfc, invoice.ReceiverFiscalRegime, invoice.CfdiUse, invoice.ReceiverPostalCode));
        Assert.Contains($"FormaPago=\"{paymentForm}\"", invoice.Xml);
        Assert.Contains("TotalImpuestosTrasladados=\"160.00\"", invoice.Xml);

        var cut = Assert.Single((await _stack.Cash.SummaryAsync(null, null, 1, TestHarness.Ct)).Cuts);
        var byInstrument = instrument switch
        {
            PaymentInstrument.Cash => cut.Cash,
            PaymentInstrument.CreditCard => cut.CreditCard,
            PaymentInstrument.DebitCard => cut.DebitCard,
            PaymentInstrument.BankTransfer => cut.Transfer,
            _ => cut.Wallet,
        };
        Assert.Equal((1_160m, 1_160m, 1), (byInstrument, cut.Total, cut.PaymentsCount));

        var entry = await _harness.Db.AccountingEntries.AsNoTracking().Include(item => item.Lines).SingleAsync(TestHarness.Ct);
        Assert.Equal(AccountingEntryType.Income, entry.Type);
        var expectedAccount = instrument == PaymentInstrument.Cash ? ChartOfAccounts.Cash.Code : ChartOfAccounts.Banks.Code;
        Assert.Equal(1_160m, entry.Lines.Single(line => line.AccountCode == expectedAccount).Debit);
        Assert.Equal(160m, entry.Lines.Single(line => line.AccountCode == ChartOfAccounts.VatCollected.Code).Credit);
        await AssertEntriesBalancedAsync();
    }

    [Fact]
    public async Task Gateway_card_payment_is_authorized_online_and_a_decline_blocks_the_sale()
    {
        var cement = await MaterialAsync(onHand: 50m);
        SalesPaymentRequest Card(string token) => new()
        {
            Method = SalesPaymentMethod.Card, Instrument = PaymentInstrument.CreditCard, CardEntryMode = CardEntryModes.Gateway, GatewayToken = token,
        };

        var declined = await Assert.ThrowsAsync<BusinessRuleException>(() => Sales.CreateAsync(Sale(Card("tok_chargeDeclined"), null, Line(cement, 2m)), TestHarness.Ct));
        Assert.Equal("payment.declined", declined.ErrorCode);
        Assert.Empty(await _harness.Db.DeliveryOrders.ToListAsync(TestHarness.Ct));
        Assert.Equal(0m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityReserved);

        var sale = await Sales.CreateAsync(Sale(Card("tok_visa"), null, Line(cement, 2m)), TestHarness.Ct);
        Assert.Matches("^[0-9]{6}$", Assert.Single(sale.Payments).Reference!);
        Assert.Equal(nameof(CfdiStatus.Stamped), sale.Fiscal!.InvoiceStatus);
    }

    [Fact]
    public async Task Card_terminal_requires_the_authorization_number()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var error = await Assert.ThrowsAsync<BadRequestException>(() => Sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Card, Instrument = PaymentInstrument.DebitCard, CardEntryMode = CardEntryModes.Terminal },
            null, Line(cement, 1m)), TestHarness.Ct));
        Assert.Equal("sales.card_reference_required", error.ErrorCode);

        var mismatch = await Assert.ThrowsAsync<BadRequestException>(() => Sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Card, Instrument = PaymentInstrument.BankTransfer, Reference = "1234" }, null, Line(cement, 1m)), TestHarness.Ct));
        Assert.Equal("sales.instrument_mismatch", mismatch.ErrorCode);
    }

    [Fact]
    public async Task Closing_a_cash_cut_freezes_the_count_and_later_payments_open_a_new_cut()
    {
        var cement = await MaterialAsync(onHand: 50m);
        await Sales.CreateAsync(Sale(Cash(1_160m), null, Line(cement, 10m)), TestHarness.Ct);
        var open = Assert.Single((await _stack.Cash.SummaryAsync(null, null, null, TestHarness.Ct)).Cuts);

        var closed = await _stack.Cash.CloseAsync(open.Id, new CloseCashCutRequest { CountedCash = 1_150m, Notes = "Faltante de caja" }, TestHarness.Ct);
        Assert.Equal((nameof(CashCutStatus.Closed), 1_160m, -10m), (closed.Status, closed.Cash, closed.CashDifference));
        await Assert.ThrowsAsync<ConflictException>(() => _stack.Cash.CloseAsync(open.Id, new CloseCashCutRequest(), TestHarness.Ct));

        await Sales.CreateAsync(Sale(Cash(116m), null, Line(cement, 1m)), TestHarness.Ct);
        var summary = await _stack.Cash.SummaryAsync(null, null, null, TestHarness.Ct);
        Assert.Equal([1, 2], summary.Cuts.Select(cut => cut.Sequence));
        Assert.Equal(1_276m, summary.Totals.Total);
    }

    // ---- E. Timbrado Sandbox, validaciones fiscales, reintento y cancelación

    [Fact]
    public async Task Sandbox_pac_returns_a_v4_uuid_and_rejects_inconsistent_totals_like_the_sat()
    {
        var pac = new SandboxPacService(new FixedTimeProvider(TestHarness.NowUtc));
        var invoice = new CfdiInvoice
        {
            Id = 7, Serie = "A", PaymentMethodCode = "PUE", PaymentFormCode = "01", Subtotal = 100m, IvaAmount = 16m, Total = 200m,
            IssuerRfc = "EKU9003173C9", IssuerName = "ESCUELA KEMPER URGATE", IssuerFiscalRegime = "601", ExpeditionPostalCode = "42501",
            ReceiverRfc = SatCatalogs.GenericRfc, ReceiverName = SatCatalogs.GenericName, ReceiverFiscalRegime = "616", ReceiverPostalCode = "42501", CfdiUse = "S01",
        };
        CfdiLineInput[] lines = [new("01010101", "MAT-1", 1m, "H87", "PZA", "Cemento", 100m, 100m, 0m, true, 16m, 16m, 0m, 0m)];
        var local = new DateTime(2026, 11, 8, 12, 0, 0);

        var bad = await pac.TimbrarAsync(CfdiXmlBuilder.BuildIncome(invoice, lines, local), TestHarness.Ct);
        Assert.False(bad.Success);
        Assert.Equal("CFDI40108", bad.ErrorCode);

        invoice.Total = 116m;
        var good = await pac.TimbrarAsync(CfdiXmlBuilder.BuildIncome(invoice, lines, local), TestHarness.Ct);
        Assert.True(good.Success);
        Assert.Matches(UuidV4, good.Uuid!);
        Assert.Equal(good.Uuid, CfdiXmlBuilder.ReadUuid(good.StampedXml));
        Assert.Contains("Version=\"4.0\"", good.StampedXml);

        var twice = await pac.TimbrarAsync(good.StampedXml!, TestHarness.Ct);
        Assert.Equal("CFDI40103", twice.ErrorCode);
    }

    [Fact]
    public async Task Discount_and_ieps_are_computed_before_vat_and_stamp_consistently()
    {
        var beverage = await MaterialAsync(onHand: 50m, taxRate: 16m, iepsRate: 8m);
        var sale = await Sales.CreateAsync(Sale(Cash(2_000m), null, Line(beverage, 10m, price: 100m, discount: 100m)), TestHarness.Ct);

        Assert.Equal((900m, 100m, 72m, 155.52m, 1_127.52m), (sale.Subtotal, sale.DiscountAmount, sale.IepsAmount, sale.TaxAmount, sale.Total));
        var invoice = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal(CfdiStatus.Stamped, invoice.Status);
        Assert.Contains("Descuento=\"100.00\"", invoice.Xml);
        Assert.Contains("Impuesto=\"003\"", invoice.Xml);
        Assert.Equal((1_000m, 100m, 72m, 155.52m), (invoice.Subtotal, invoice.Discount, invoice.IepsAmount, invoice.IvaAmount));
    }

    [Theory]
    [InlineData("CSU0101011A1", "601", "97000", "G01", true)]
    [InlineData("GODE561231GR8", "612", "97000", "D01", true)]
    [InlineData("XAXX010101000", "616", "42501", "S01", true)]
    [InlineData("CSU010101", "601", "97000", "G01", false)]
    [InlineData("CSU0113011A1", "601", "97000", "G01", false)]
    [InlineData("CSU0101011A1", "612", "97000", "G01", false)]
    [InlineData("CSU0101011A1", "601", "9700", "G01", false)]
    [InlineData("CSU0101011A1", "601", "97000", "D01", false)]
    [InlineData("CSU0101011A1", "601", "97000", "X99", false)]
    [InlineData("XAXX010101000", "616", "42501", "G03", false)]
    public void Receiver_fiscal_data_is_validated_like_the_sat(string rfc, string regime, string postalCode, string use, bool valid)
    {
        var problems = SatCatalogs.ValidateReceiver(rfc, "RECEPTOR", regime, postalCode, use, CfdiType.Income, "42501");
        Assert.Equal(valid, problems.Count == 0);
    }

    [Fact]
    public async Task Invalid_customer_fiscal_data_blocks_the_sale_before_charging()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        customer.FiscalRegime = "612";
        customer.FiscalPostalCode = "970";
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => Sales.CreateAsync(Sale(Cash(200m), customer.Id, Line(cement, 1m)), TestHarness.Ct));
        Assert.Equal("cfdi.receiver_invalid", error.ErrorCode);
        Assert.Contains("612", error.Message);
        Assert.Contains("código postal", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await _harness.Db.DeliveryOrders.ToListAsync(TestHarness.Ct));
    }

    [Fact]
    public async Task Pac_outage_leaves_the_invoice_in_error_and_the_monitor_retry_stamps_it_with_corrected_data()
    {
        var pac = new ToggleablePac(new SandboxPacService(new FixedTimeProvider(TestHarness.NowUtc))) { Fail = true };
        var stack = new SalesAccountingStack(_harness, pac: pac);
        var cement = await MaterialAsync(onHand: 50m);
        var customer = await stack.CreditCustomerAsync(monthlyIncome: 50_000m);

        var sale = await stack.Sales.CreateAsync(Sale(Cash(200m), customer.Id, Line(cement, 1m)), TestHarness.Ct);
        Assert.Equal(nameof(CfdiStatus.Error), sale.Fiscal!.InvoiceStatus);
        Assert.Contains("PAC_UNAVAILABLE", sale.Fiscal.InvoiceError);
        var invoiceId = sale.Fiscal.InvoiceId!.Value;
        Assert.Equal(CfdiErrorKind.Pac, (await stack.Cfdi.GetEntityAsync(invoiceId, TestHarness.Ct)).ErrorKind);

        var tracked = await _harness.Db.CfdiInvoices.SingleAsync(item => item.Id == invoiceId, TestHarness.Ct);
        tracked.ReceiverRfc = "RFC-INVALIDO";
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        pac.Fail = false;

        var validation = await stack.Cfdi.StampAsync(invoiceId, TestHarness.Ct);
        Assert.Equal((CfdiStatus.Error, CfdiErrorKind.Validation), (validation.Status, validation.ErrorKind));
        Assert.Contains("RFC del receptor inválido", validation.LastError);

        var retried = await stack.Cfdi.RetryAsync(invoiceId,
            new StampInvoiceRequest { ReceiverRfc = SalesAccountingStack.CreditRfc, CfdiUse = "G03", UpdateCustomerProfile = true }, TestHarness.Ct);
        Assert.Equal(nameof(CfdiStatus.Stamped), retried.Status);
        Assert.Matches(UuidV4, retried.Uuid!);
        Assert.Equal(3, retried.StampAttempts);
        Assert.Equal("G03", (await _harness.Db.Customers.AsNoTracking().SingleAsync(TestHarness.Ct)).CfdiUse);

        await Assert.ThrowsAsync<ConflictException>(() => stack.Cfdi.RetryAsync(invoiceId, null, TestHarness.Ct));
    }

    [Fact]
    public async Task Cancelling_with_reason_03_reverses_the_accounting_entries()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var sale = await Sales.CreateAsync(Sale(Cash(1_160m), null, Line(cement, 10m)), TestHarness.Ct);
        var invoiceId = sale.Fiscal!.InvoiceId!.Value;

        await Assert.ThrowsAsync<BadRequestException>(() => _stack.Cfdi.CancelAsync(invoiceId, new CancelInvoiceRequest { Reason = "01" }, TestHarness.Ct));

        var cancelled = await _stack.Cfdi.CancelAsync(invoiceId, new CancelInvoiceRequest { Reason = "03" }, TestHarness.Ct);
        Assert.Equal((nameof(CfdiStatus.Cancelled), "03"), (cancelled.Status, cancelled.CancellationReason));

        var lines = await _harness.Db.AccountingEntryLines.AsNoTracking().ToListAsync(TestHarness.Ct);
        Assert.All(lines.GroupBy(line => line.AccountCode), account => Assert.Equal(0m, account.Sum(line => line.Debit - line.Credit)));
        await AssertEntriesBalancedAsync();

        await Assert.ThrowsAsync<ConflictException>(() => _stack.Cfdi.CancelAsync(invoiceId, new CancelInvoiceRequest { Reason = "02" }, TestHarness.Ct));
    }

    // ---- Regresión E2E: Contabilidad consolida todas las sucursales y no requiere almacén asignado

    [Fact]
    public async Task Accounting_role_has_global_warehouse_scope_without_an_assigned_branch()
    {
        Assert.True(AppRoles.HasGlobalScope(AppRoles.Accounting));
        Assert.True(AppRoles.HasGlobalScope(" it "));
        Assert.False(AppRoles.HasGlobalScope(AppRoles.Sales));
        Assert.False(AppRoles.SeesEverything(AppRoles.Accounting));
        Assert.Contains(AppRoles.Accounting, AppRoles.All);

        var scope = await new UserScope(_harness.Db, new FakeCurrentUser("conta-1", AppRoles.Accounting)).RequireAsync(TestHarness.Ct);
        Assert.True(scope.IsGlobal);

        var seller = await new UserScope(_harness.Db, new FakeCurrentUser("seller-x", AppRoles.Sales)).GetAsync(TestHarness.Ct);
        Assert.True(seller.IsUnassigned);
    }

    // ---- Auditoría: cancelación de pedidos, cola de timbrado y corte de caja concurrente

    private OrderTransitionService TransitionsWithAccounting(SalesAccountingStack stack) =>
        new(_harness.Db, _harness.Loads, _harness.Notifications, _harness.Reservations, _harness.Assignment, stack.Accounting);

    [Fact]
    public async Task Cancelling_an_order_releases_the_reservation_and_voids_invoices_never_sent_to_the_sat()
    {
        var pac = new ToggleablePac(new SandboxPacService(new FixedTimeProvider(TestHarness.NowUtc))) { Fail = true };
        var stack = new SalesAccountingStack(_harness, pac: pac);
        var cement = await MaterialAsync(onHand: 50m);
        var sale = await stack.Sales.CreateAsync(Sale(Cash(1_160m), null, Line(cement, 10m)), TestHarness.Ct);
        Assert.Equal(nameof(CfdiStatus.Error), sale.Fiscal!.InvoiceStatus);
        Assert.Equal(10m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityReserved);

        var order = await _harness.Db.DeliveryOrders.SingleAsync(item => item.Id == sale.Id, TestHarness.Ct);
        await TransitionsWithAccounting(stack).ApplyAsync(order, OrderStatus.Cancelled, "seller-1", "Cliente desistió", TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.Equal(0m, (await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(TestHarness.Ct)).QuantityReserved);
        var invoice = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((CfdiStatus.Cancelled, "03"), (invoice.Status, invoice.CancellationReason));

        // La cola ya no lo timbra aunque el PAC vuelva.
        pac.Fail = false;
        Assert.Equal(CfdiStatus.Cancelled, (await stack.Cfdi.StampAsync(invoice.Id, TestHarness.Ct)).Status);

        var lines = await _harness.Db.AccountingEntryLines.AsNoTracking().ToListAsync(TestHarness.Ct);
        Assert.All(lines.GroupBy(line => line.AccountCode), account => Assert.Equal(0m, account.Sum(line => line.Debit - line.Credit)));
    }

    [Fact]
    public async Task Cancelling_a_credit_order_closes_the_receivable_and_flags_its_stamped_invoice_in_the_monitor()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var evaluation = await _stack.EvaluateAsync(customer, 1_160m);
        var sale = await Sales.CreateAsync(Sale(Credit(evaluation.Id), customer.Id, Line(cement, 10m)), TestHarness.Ct);

        var order = await _harness.Db.DeliveryOrders.SingleAsync(item => item.Id == sale.Id, TestHarness.Ct);
        await TransitionsWithAccounting(_stack).ApplyAsync(order, OrderStatus.Cancelled, "seller-1", "Obra suspendida", TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.Equal(ReceivableStatus.Cancelled, (await _harness.Db.AccountsReceivable.AsNoTracking().SingleAsync(TestHarness.Ct)).Status);
        var monitor = await _stack.Cfdi.ListAsync(null, null, null, null, null, null, 1, 50, TestHarness.Ct);
        var ppd = Assert.Single(monitor.Items);
        Assert.Equal((nameof(CfdiStatus.Stamped), true), (ppd.Status, ppd.OrderCancelled));

        await Assert.ThrowsAsync<ConflictException>(() => Sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.Cash, Amount = 100m, AmountTendered = 100m }, TestHarness.Ct));

        // Al cancelarlo ante el SAT con motivo 03 se revierten las pólizas (una sola vez).
        await _stack.Cfdi.CancelAsync(ppd.Id, new CancelInvoiceRequest { Reason = "03" }, TestHarness.Ct);
        var lines = await _harness.Db.AccountingEntryLines.AsNoTracking().ToListAsync(TestHarness.Ct);
        Assert.All(lines.GroupBy(line => line.AccountCode), account => Assert.Equal(0m, account.Sum(line => line.Debit - line.Credit)));
    }

    [Fact]
    public async Task Payment_complement_of_a_cancelled_ppd_invoice_is_not_retried_by_the_queue()
    {
        var pac = new ToggleablePac(new SandboxPacService(new FixedTimeProvider(TestHarness.NowUtc)));
        var stack = new SalesAccountingStack(_harness, pac: pac);
        var cement = await MaterialAsync(onHand: 50m);
        var customer = await stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var evaluation = await stack.EvaluateAsync(customer, 1_160m);
        var sale = await stack.Sales.CreateAsync(Sale(Credit(evaluation.Id), customer.Id, Line(cement, 10m)), TestHarness.Ct);

        pac.Fail = true;
        var paid = await stack.Sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.Cash, Amount = 100m, AmountTendered = 100m }, TestHarness.Ct);
        var repId = paid.Fiscal!.Complements.Single().ComplementInvoiceId!.Value;
        Assert.Equal(CfdiErrorKind.Pac, (await stack.Cfdi.GetEntityAsync(repId, TestHarness.Ct)).ErrorKind);

        var ppd = await _harness.Db.CfdiInvoices.SingleAsync(item => item.Type == CfdiType.Income, TestHarness.Ct);
        ppd.Status = CfdiStatus.Cancelled;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        pac.Fail = false;

        var rep = await stack.Cfdi.StampAsync(repId, TestHarness.Ct);
        Assert.Equal((CfdiStatus.Error, CfdiErrorKind.Validation), (rep.Status, rep.ErrorKind));
    }

    [Fact]
    public async Task Opening_the_daily_cash_cut_is_idempotent_so_simultaneous_first_sales_share_it()
    {
        await _harness.EnsureWarehouseAsync();
        await _stack.Cash.EnsureOpenCutAsync(1, TestHarness.Ct);
        await _stack.Cash.EnsureOpenCutAsync(1, TestHarness.Ct);
        var cut = Assert.Single(await _harness.Db.CashRegisterCuts.AsNoTracking().ToListAsync(TestHarness.Ct));

        var cement = await MaterialAsync(onHand: 50m);
        await Sales.CreateAsync(Sale(Cash(116m), null, Line(cement, 1m)), TestHarness.Ct);
        await Sales.CreateAsync(Sale(Cash(116m), null, Line(cement, 1m)), TestHarness.Ct);

        var summary = await _stack.Cash.SummaryAsync(null, null, 1, TestHarness.Ct);
        var only = Assert.Single(summary.Cuts);
        Assert.Equal((cut.Id, 232m, 2), (only.Id, only.Total, only.PaymentsCount));
    }

    // ---- F. Reporte contable y fiscal descargable

    [Fact]
    public async Task Fiscal_report_contains_every_section_and_downloads_as_pdf_and_xlsx()
    {
        var cement = await MaterialAsync(onHand: 100m);
        await Sales.CreateAsync(Sale(new SalesPaymentRequest
        {
            Method = SalesPaymentMethod.Card, Instrument = PaymentInstrument.DebitCard, Reference = "AUT-1001",
        }, null, Line(cement, 10m)), TestHarness.Ct);

        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var evaluation = await _stack.EvaluateAsync(customer, 1_000m);
        var credit = await Sales.CreateAsync(Sale(Credit(evaluation.Id, down: 160m, tendered: 160m), customer.Id, Line(cement, 10m)), TestHarness.Ct);
        await Sales.RegisterPaymentAsync(credit.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.BankTransfer, Amount = 500m, Reference = "SPEI-9001" }, TestHarness.Ct);

        var receivable = await _harness.Db.AccountsReceivable.SingleAsync(TestHarness.Ct);
        receivable.DueDate = new DateTime(2026, 9, 24);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var report = await _stack.Reports.BuildAsync(null, null, null, TestHarness.Ct);

        Assert.Equal(("EKU9003173C9", "ESCUELA KEMPER URGATE", "Todas las sucursales", true),
            (report.Header.Rfc, report.Header.LegalName, report.Header.Branch, report.Header.IsSandbox));
        Assert.Contains("General de Ley Personas Morales", report.Header.FiscalRegimeLabel);
        Assert.Equal((new DateTime(2026, 11, 1), new DateTime(2026, 11, 8)), (report.Header.From, report.Header.To));

        Assert.Equal((2, 2_000m, 320m, 2_320m, 1_160m, 1_160m),
            (report.Income.Orders, report.Income.NetSales, report.Income.Iva, report.Income.Total, report.Income.CashSales, report.Income.CreditSales));

        Assert.Equal((2, 1, 1, 0, 0, 2),
            (report.Cfdi.Issued, report.Cfdi.StampedPue, report.Cfdi.StampedPpd, report.Cfdi.Pending, report.Cfdi.Errors, report.Cfdi.PaymentComplements));
        Assert.All(report.Cfdi.Invoices, row => Assert.Matches(UuidV4, row.Uuid!));

        var aging = Assert.Single(report.Aging.Customers);
        Assert.Equal((500m, 500m, 45, AgingRisk.Red), (aging.Days31To60, aging.Total, aging.MaxDaysOverdue, aging.Risk));

        Assert.Equal((1_160m, 160m, 500m, 1_820m, 3),
            (report.Collections.Totals.DebitCard, report.Collections.Totals.Cash, report.Collections.Totals.Transfer, report.Collections.Totals.Total,
             report.Collections.Totals.PaymentsCount));

        Assert.Equal([1, 2], report.Complements.Select(row => row.PartialityNumber));
        Assert.All(report.Complements, row => Assert.Equal(nameof(CfdiStatus.Stamped), row.ComplementStatus));

        var pdf = FiscalDocumentRenderer.FiscalReportPdf(report, _harness.Clock.TimeZone);
        var pdfText = Encoding.Latin1.GetString(pdf);
        Assert.StartsWith("%PDF-1.4", pdfText);
        Assert.EndsWith("%%EOF\n", pdfText);
        foreach (var section in new[] { "1. Encabezado fiscal", "2. Resumen de ingresos", "3. Control de facturaci", "4. Antig", "5. Corte y recaudaci", "6. Relaci" })
        {
            Assert.Contains(section, pdfText);
        }

        Assert.Contains("EKU9003173C9", pdfText);

        var xlsx = FiscalDocumentRenderer.FiscalReportXlsx(report, _harness.Clock.TimeZone);
        using var zip = new ZipArchive(new MemoryStream(xlsx), ZipArchiveMode.Read);
        Assert.Equal(5, zip.Entries.Count(entry => entry.FullName.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal)));
        using var workbook = new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());
        var workbookXml = await workbook.ReadToEndAsync(TestHarness.Ct);
        foreach (var sheet in new[] { "Resumen", "CFDI", "Antigüedad CxC", "Recaudación", "Complementos REP" })
        {
            Assert.Contains($"name=\"{sheet}\"", workbookXml);
        }

        using var summarySheet = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        Assert.Contains("EKU9003173C9", await summarySheet.ReadToEndAsync(TestHarness.Ct));
    }

    [Fact]
    public async Task Invoice_and_partial_sale_ticket_render_as_pdf()
    {
        var cement = await MaterialAsync(onHand: 100m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var evaluation = await _stack.EvaluateAsync(customer, 1_000m);
        var sale = await Sales.CreateAsync(Sale(Credit(evaluation.Id, down: 160m, tendered: 160m), customer.Id, Line(cement, 10m)), TestHarness.Ct);

        var invoice = await _stack.Cfdi.GetEntityAsync(sale.Fiscal!.InvoiceId!.Value, TestHarness.Ct);
        var invoicePdf = Encoding.Latin1.GetString(FiscalDocumentRenderer.InvoicePdf(
            invoice, await _stack.Cfdi.LinesForAsync(invoice, TestHarness.Ct), null, null, _harness.Clock.TimeZone));
        Assert.StartsWith("%PDF-1.4", invoicePdf);
        Assert.Contains(invoice.Uuid!, invoicePdf);

        var ticket = Encoding.Latin1.GetString(FiscalDocumentRenderer.SaleTicketPdf(sale, _stack.Company, "Almacén 1", _harness.Clock.TimeZone));
        Assert.Contains("Ticket de venta parcial", ticket);
        Assert.Contains("Saldo a cr", ticket);

        var (xml, stamped) = await _stack.Cfdi.GetXmlAsync(invoice.Id, TestHarness.Ct);
        Assert.True(stamped);
        Assert.Contains("TimbreFiscalDigital", xml);
    }
}
