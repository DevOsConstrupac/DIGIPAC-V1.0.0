using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Accounting;
using Digipac.Services.Commercial;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

public sealed class CommercialModuleTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Sales, "seller-1");
    private readonly SalesAccountingStack _stack;
    private readonly QuoteService _quotes;
    private readonly CustomerDirectoryService _directory;

    public CommercialModuleTests()
    {
        _stack = new SalesAccountingStack(_harness);
        _quotes = new QuoteService(_harness.Db, new PriceListService(_harness.Db, _harness.User, _harness.Clock), _stack.Sales,
            _harness.Clock, _harness.User, NullLogger<QuoteService>.Instance);
        _directory = new CustomerDirectoryService(_harness.Db, _harness.Clock, _harness.User);
    }

    public void Dispose() => _harness.Dispose();

    private async Task<Material> MaterialAsync(decimal onHand, decimal price = 100m)
    {
        var stock = await _harness.AddStockAsync(onHand);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        material.TaxRate = 16m;
        material.SuggestedPrice = price;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return material;
    }

    private static ConvertQuoteRequest Delivery(SalesPaymentRequest payment) => new()
    {
        Customer = string.Empty, CustomerPhone = "9991234567", Weight = 100m, DeliveryAddress = "Calle 60 #500, Centro", Sector = "Centro",
        DeliveryLatitude = 20.9674m, DeliveryLongitude = -89.6243m, Payment = payment,
    };

    // ---- Cotización → Venta → Factura

    [Fact]
    public async Task Quote_uses_frequent_customer_offers_and_converts_into_a_stamped_sale_with_frozen_prices()
    {
        var cement = await MaterialAsync(onHand: 100m, price: 100m);
        _harness.Db.PriceLists.Add(new PriceList
        {
            Code = "FREC", Name = "Clientes frecuentes", FrequentCustomersOnly = true, CreatedByUserId = "seed", RowVersion = TestHarness.NewVersion(),
            Items = [new PriceListItem { MaterialId = cement.Id, UnitPrice = 90m, MinQuantity = 1m }],
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);

        var regular = await _quotes.CreateAsync(new CreateQuoteRequest { CustomerId = customer.Id, WarehouseId = 1, Lines = [new() { MaterialId = cement.Id, Quantity = 10m }] }, TestHarness.Ct);
        Assert.Equal(100m, Assert.Single(regular.Lines).UnitPrice);

        var reclassified = await _directory.ReclassifyAsync(customer.Id, new ReclassifyCustomerRequest { IsFrequent = true, Reason = "Cliente de muchos años sin historial" }, TestHarness.Ct);
        Assert.True(reclassified.IsFrequent);
        Assert.Equal("Manual", reclassified.ClassificationSource);

        var quote = await _quotes.CreateAsync(new CreateQuoteRequest { CustomerId = customer.Id, WarehouseId = 1, Lines = [new() { MaterialId = cement.Id, Quantity = 10m }] }, TestHarness.Ct);
        Assert.Equal((90m, 1_044m, 100m), (quote.Lines[0].UnitPrice, quote.Total, quote.Lines[0].AvailableInWarehouse));
        Assert.Equal(nameof(QuoteStatus.Draft), quote.Status);

        // Aunque la lista cambie después, la venta respeta el precio cotizado.
        var list = await _harness.Db.PriceListItems.SingleAsync(TestHarness.Ct);
        list.UnitPrice = 50m;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var sale = await _quotes.ConvertAsync(quote.Id, Delivery(new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 1_100m }), TestHarness.Ct);
        Assert.Equal((90m, 1_044m), (sale.Lines[0].UnitPrice, sale.Total));
        Assert.Equal((nameof(CfdiStatus.Stamped), SatCatalogs.Pue), (sale.Fiscal!.InvoiceStatus, sale.Fiscal.PaymentMethodCode));
        var invoice = await _harness.Db.CfdiInvoices.AsNoTracking().SingleAsync(item => item.Id == sale.Fiscal.InvoiceId, TestHarness.Ct);
        Assert.Equal((SalesAccountingStack.CreditRfc, "G01"), (invoice.ReceiverRfc, invoice.CfdiUse));

        var converted = await _quotes.GetAsync(quote.Id, TestHarness.Ct);
        Assert.Equal((nameof(QuoteStatus.Converted), sale.Id, nameof(CfdiStatus.Stamped)), (converted.Status, converted.ConvertedOrderId, converted.InvoiceStatus));
        await Assert.ThrowsAsync<ConflictException>(() => _quotes.ConvertAsync(quote.Id,
            Delivery(new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 1_100m }), TestHarness.Ct));
    }

    [Fact]
    public async Task Expired_quotes_cannot_be_converted_and_a_failed_conversion_keeps_the_quote_open()
    {
        var cement = await MaterialAsync(onHand: 5m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        var quote = await _quotes.CreateAsync(new CreateQuoteRequest { CustomerId = customer.Id, WarehouseId = 1, Lines = [new() { MaterialId = cement.Id, Quantity = 10m }] }, TestHarness.Ct);

        var noStock = await Assert.ThrowsAsync<ConflictException>(() => _quotes.ConvertAsync(quote.Id,
            Delivery(new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 2_000m }), TestHarness.Ct));
        Assert.Equal("sales.insufficient_stock", noStock.ErrorCode);
        Assert.Equal(nameof(QuoteStatus.Draft), (await _quotes.GetAsync(quote.Id, TestHarness.Ct)).Status);

        var entity = await _harness.Db.Quotes.SingleAsync(TestHarness.Ct);
        entity.ValidUntil = _harness.Clock.Today.AddDays(-1);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        Assert.True((await _quotes.GetAsync(quote.Id, TestHarness.Ct)).IsExpired);
        var expired = await Assert.ThrowsAsync<BusinessRuleException>(() => _quotes.ConvertAsync(quote.Id,
            Delivery(new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 2_000m }), TestHarness.Ct));
        Assert.Equal("quote.expired", expired.ErrorCode);
    }

    // ---- Buró, sugerencia de crédito y autorización de Dirección

    [Fact]
    public void Credit_suggestion_uses_history_income_and_score()
    {
        var newCustomer = new CustomerHistorySummary(0, 0m, 0m, 0, 100m, 0m, 0m, 0);
        var good = CustomerCreditService.Suggest(CreditPolicy.Default, 720, newCustomer, 90_000m, validRfc: true);
        Assert.Equal((true, 33_000m, 30), (good.Eligible, good.SuggestedLimit, good.SuggestedDays)); // 90,000 × 0.5 × 75 %

        var loyal = CustomerCreditService.Suggest(CreditPolicy.Default, 780, new CustomerHistorySummary(24, 480_000m, 40_000m, 10, 100m, 0m, 0m, 0), 200_000m, true);
        Assert.Equal((80_000m, 45), (loyal.SuggestedLimit, loyal.SuggestedDays));

        Assert.False(CustomerCreditService.Suggest(CreditPolicy.Default, 540, newCustomer, 90_000m, true).Eligible);
        Assert.False(CustomerCreditService.Suggest(CreditPolicy.Default, 720, newCustomer with { MaxDaysOverdue = 45 }, 90_000m, true).Eligible);
        Assert.False(CustomerCreditService.Suggest(CreditPolicy.Default, 720, newCustomer, 90_000m, validRfc: false).Eligible);
        Assert.Equal(["Red", "Yellow", "Green"], new[] { 540, 640, 720 }.Select(score => CustomerCreditService.RiskFor(score, 600)));
    }

    [Fact]
    public async Task Accepting_the_suggestion_applies_it_but_a_manual_edit_waits_for_direction()
    {
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 90_000m, candidate: false);
        var report = await _stack.CustomerCredit.CreditReportAsync(customer.Id, TestHarness.Ct);
        Assert.Equal(((int?)720, "Green", 33_000m), (report.Score, report.Risk, report.Suggestion.SuggestedLimit));
        Assert.Equal("BC-" + SalesAccountingStack.CreditRfc, report.CreditHistory?.DocumentReference);

        var auto = await _stack.CustomerCredit.RequestLineAsync(customer.Id, new RequestCreditLineRequest(), TestHarness.Ct);
        Assert.Equal(nameof(CreditLineRequestStatus.AutoApplied), auto.Status);
        var applied = await _harness.Db.Customers.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((true, 33_000m, 30), (applied.IsCreditCandidate, applied.CreditLimit, applied.CreditDays));

        await Assert.ThrowsAsync<BadRequestException>(() => _stack.CustomerCredit.RequestLineAsync(customer.Id, new RequestCreditLineRequest { Limit = 60_000m }, TestHarness.Ct));
        var pending = await _stack.CustomerCredit.RequestLineAsync(customer.Id,
            new RequestCreditLineRequest { Limit = 60_000m, Days = 45, Reason = "Cliente histórico de la empresa" }, TestHarness.Ct);
        Assert.Equal(nameof(CreditLineRequestStatus.Pending), pending.Status);
        Assert.Equal(33_000m, (await _harness.Db.Customers.AsNoTracking().SingleAsync(TestHarness.Ct)).CreditLimit);
        Assert.Equal(pending.Id, (await _directory.GetAsync(customer.Id, TestHarness.Ct)).PendingCreditRequestId);

        await Assert.ThrowsAsync<ForbiddenException>(() => _stack.CustomerCredit.ReviewAsync(pending.Id, true, new ReviewCreditLineRequest(), TestHarness.Ct));

        _harness.ActAs(AppRoles.Direction, "seller-1");
        var self = await Assert.ThrowsAsync<ForbiddenException>(() => _stack.CustomerCredit.ReviewAsync(pending.Id, true, new ReviewCreditLineRequest(), TestHarness.Ct));
        Assert.Equal("credit_line.self_approval", self.ErrorCode);

        _harness.ActAs(AppRoles.Direction, "owner-1");
        var approved = await _stack.CustomerCredit.ReviewAsync(pending.Id, true, new ReviewCreditLineRequest { Notes = "Autorizado" }, TestHarness.Ct);
        Assert.Equal((nameof(CreditLineRequestStatus.Approved), "owner-1"), (approved.Status, approved.ReviewedByUserId));
        var final = await _harness.Db.Customers.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((60_000m, 45), (final.CreditLimit, final.CreditDays));
        await Assert.ThrowsAsync<ConflictException>(() => _stack.CustomerCredit.ReviewAsync(pending.Id, false, new ReviewCreditLineRequest { Notes = "x" }, TestHarness.Ct));
    }

    [Fact]
    public async Task Credit_changes_in_the_fiscal_profile_are_queued_for_approval_instead_of_applied()
    {
        var created = await _stack.Customers.UpsertAsync(null, new UpsertFiscalCustomerRequest
        {
            LegalName = "Constructora Nueva", TaxId = "CNU0101011A1", FiscalRegime = "601", CfdiUse = "G03", FiscalPostalCode = "97000",
            IsCreditCandidate = true, CreditLimit = 80_000m, CreditDays = 30, DeclaredMonthlyIncome = 90_000m,
        }, TestHarness.Ct);

        Assert.False(created.IsCreditCandidate);
        Assert.Null(created.CreditLimit);
        var request = await _harness.Db.CreditLineRequests.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((CreditLineRequestStatus.Pending, 80_000m, 30), (request.Status, request.RequestedLimit, request.RequestedDays));
    }

    [Fact]
    public async Task Approving_a_candidate_without_a_fixed_limit_enables_credit_decided_by_the_bureau()
    {
        // Regresión E2E: candidato con CreditLimit = null llegaba como monto 0 y la aprobación lo dejaba sin crédito.
        var created = await _stack.Customers.UpsertAsync(null, new UpsertFiscalCustomerRequest
        {
            LegalName = "Constructora Sin Tope", TaxId = "CST0101011A1", FiscalRegime = "601", CfdiUse = "G03", FiscalPostalCode = "97000",
            IsCreditCandidate = true, CreditLimit = null, CreditDays = 30, DeclaredMonthlyIncome = 90_000m,
        }, TestHarness.Ct);
        var request = await _harness.Db.CreditLineRequests.AsNoTracking().SingleAsync(TestHarness.Ct);

        _harness.ActAs(AppRoles.Direction, "owner-1");
        await _stack.CustomerCredit.ReviewAsync(request.Id, approve: true, new ReviewCreditLineRequest(), TestHarness.Ct);

        var customer = await _harness.Db.Customers.AsNoTracking().SingleAsync(item => item.Id == created.Id, TestHarness.Ct);
        Assert.Equal((true, (decimal?)null, 30), (customer.IsCreditCandidate, customer.CreditLimit, customer.CreditDays));
    }

    // ---- Clasificación, tarjetas, inventario e insumos

    [Fact]
    public async Task Customers_with_three_sales_in_180_days_are_frequent_unless_reclassified()
    {
        var cement = await MaterialAsync(onHand: 100m);
        var customer = await _stack.CreditCustomerAsync(monthlyIncome: 50_000m);
        Assert.False((await _directory.GetAsync(customer.Id, TestHarness.Ct)).IsFrequent);

        for (var index = 0; index < 3; index++)
        {
            await _stack.Sales.CreateAsync(new CreateSalesOrderRequest
            {
                Customer = customer.LegalName, CustomerId = customer.Id, CustomerPhone = "9991234567", Weight = 10m, DeliveryAddress = "Calle 60",
                Sector = "Centro", WarehouseId = 1, Payment = new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 200m },
                Lines = [new SalesOrderLineRequest { MaterialId = cement.Id, Quantity = 1m, UnitPrice = 100m }],
            }, TestHarness.Ct);
        }

        var frequent = await _directory.GetAsync(customer.Id, TestHarness.Ct);
        Assert.Equal((true, "Automatic", 3), (frequent.IsFrequent, frequent.ClassificationSource, frequent.SalesLast180Days));
        await Assert.ThrowsAsync<BadRequestException>(() => _directory.ReclassifyAsync(customer.Id, new ReclassifyCustomerRequest { IsFrequent = false }, TestHarness.Ct));
        Assert.False((await _directory.ReclassifyAsync(customer.Id, new ReclassifyCustomerRequest { IsFrequent = false, Reason = "Prueba" }, TestHarness.Ct)).IsFrequent);
        Assert.True((await _directory.ReclassifyAsync(customer.Id, new ReclassifyCustomerRequest { IsFrequent = null }, TestHarness.Ct)).IsFrequent);
    }

    [Fact]
    public async Task Card_data_is_stored_only_as_the_last_four_digits()
    {
        Assert.Equal("************1234", CardMasking.Mask("4111 1111 1111 1234"));
        Assert.Equal("************1234", CardMasking.Mask("1234"));
        Assert.Null(CardMasking.Mask("12"));
        Assert.Equal("Pagó con ************1234 aut 883421", CardMasking.Scrub("Pagó con 4111-1111-1111-1234 aut 883421"));

        var cement = await MaterialAsync(onHand: 10m);
        var sale = await _stack.Sales.CreateAsync(new CreateSalesOrderRequest
        {
            Customer = "Mostrador", CustomerPhone = "9991234567", Weight = 10m, DeliveryAddress = "Calle 60", Sector = "Centro", WarehouseId = 1,
            Payment = new SalesPaymentRequest
            {
                Method = SalesPaymentMethod.Card, Instrument = PaymentInstrument.CreditCard, Reference = "4111111111111234", CardNumber = "4111 1111 1111 1234",
            },
            Lines = [new SalesOrderLineRequest { MaterialId = cement.Id, Quantity = 1m, UnitPrice = 100m }],
        }, TestHarness.Ct);

        var payment = Assert.Single(sale.Payments);
        Assert.Equal(("************1234", "************1234"), (payment.MaskedCardNumber, payment.Reference));
        var stored = await _harness.Db.SalesPayments.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.DoesNotContain("4111", $"{stored.Reference}{stored.Notes}{stored.MaskedCardNumber}");
    }

    [Fact]
    public async Task Bulk_delete_removes_unused_materials_retires_referenced_ones_and_blocks_stocked_ones()
    {
        var bulk = new MaterialBulkService(_harness.Db, _harness.Clock, _harness.User, NullLogger<MaterialBulkService>.Instance);
        var stocked = await MaterialAsync(onHand: 5m);
        var sold = await MaterialAsync(onHand: 0m);
        _harness.Db.InventoryMovements.Add(new InventoryMovement { WarehouseId = 1, MaterialId = sold.Id, MovementType = InventoryMovementType.SaleDispatch, Quantity = 1m, UserId = "seed" });
        var unused = new Material { SourceKey = "UNUSED", PartNumber = "U", Group = "X", Description = "Sin uso", UnitOfMeasure = "PZA", IsActive = true };
        _harness.Db.Materials.Add(unused);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var preview = await bulk.DeleteAsync(new BulkDeleteMaterialsRequest { AllMaterials = true, DryRun = true }, TestHarness.Ct);
        Assert.Equal((3, 1, 1, 1, true), (preview.Requested, preview.Deleted, preview.Deactivated, preview.Blocked, preview.DryRun));
        Assert.Equal(3, await _harness.Db.Materials.CountAsync(item => item.IsActive, TestHarness.Ct));

        await Assert.ThrowsAsync<BadRequestException>(() => bulk.DeleteAsync(new BulkDeleteMaterialsRequest { AllMaterials = true, DryRun = false }, TestHarness.Ct));
        await bulk.DeleteAsync(new BulkDeleteMaterialsRequest { AllMaterials = true, DryRun = false, Confirmation = "ELIMINAR" }, TestHarness.Ct);

        var remaining = await _harness.Db.Materials.AsNoTracking().ToDictionaryAsync(item => item.Id, TestHarness.Ct);
        Assert.False(remaining.ContainsKey(unused.Id));
        Assert.True(remaining[stocked.Id].IsActive);
        Assert.True(remaining[sold.Id] is { IsActive: false, IsObsolete: true });
    }

    [Fact]
    public async Task Inventory_audit_flags_reservations_above_stock_and_ledger_mismatches()
    {
        var audit = new InventoryAuditService(_harness.Db, _harness.Clock);
        var material = await MaterialAsync(onHand: 10m);
        var stock = await _harness.Db.WarehouseStocks.SingleAsync(TestHarness.Ct);
        stock.QuantityReserved = 12m;
        _harness.Db.InventoryMovements.Add(new InventoryMovement
        {
            WarehouseId = 1, MaterialId = material.Id, MovementType = InventoryMovementType.PurchaseReceipt, Quantity = 8m, PreviousBalance = 0m, NewBalance = 8m,
            UserId = "almacen-1", CreatedAtUtc = TestHarness.NowUtc.AddDays(-2),
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var report = await audit.BuildAsync(null, null, null, onlyFindings: false, TestHarness.Ct);
        var row = Assert.Single(report.Rows);
        Assert.Contains("Reservado mayor que la existencia", row.Findings);
        Assert.Contains("El kárdex no coincide con la existencia", row.Findings);
        Assert.Equal((8m, 1, 8m, "almacen-1"), (row.LedgerBalance, row.MovementsInPeriod, row.EntriesInPeriod, row.LastMovementUserId));
        Assert.Equal(1, report.ItemsWithFindings);
        Assert.Equal("PK", System.Text.Encoding.ASCII.GetString(InventoryAuditService.ToXlsx(report), 0, 2));
    }

    [Fact]
    public async Task Office_supplies_track_entries_issues_by_area_and_adjustments()
    {
        var supplies = new OfficeSupplyService(_harness.Db, _harness.Clock, _harness.User);
        var paper = await supplies.UpsertAsync(null, new UpsertOfficeSupplyRequest { Code = "pap-carta", Name = "Hojas carta", UnitOfMeasure = "paq", MinimumQuantity = 5m }, TestHarness.Ct);
        Assert.Equal(("PAP-CARTA", true), (paper.Code, paper.IsLow));

        await supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Entry", Quantity = 20m }, TestHarness.Ct);
        await Assert.ThrowsAsync<BadRequestException>(() => supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Issue", Quantity = 3m }, TestHarness.Ct));
        await Assert.ThrowsAsync<BusinessRuleException>(() => supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Issue", Quantity = 30m, Area = "Ventas" }, TestHarness.Ct));
        var issued = await supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Issue", Quantity = 6m, Area = "Ventas" }, TestHarness.Ct);
        Assert.Equal((14m, false), (issued.Quantity, issued.IsLow));
        var adjusted = await supplies.MoveAsync(paper.Id, new OfficeSupplyMovementRequest { Type = "Adjustment", Quantity = 4m, Notes = "Conteo físico" }, TestHarness.Ct);
        Assert.Equal((4m, true), (adjusted.Quantity, adjusted.IsLow));

        var movements = await supplies.MovementsAsync(paper.Id, TestHarness.Ct);
        Assert.Equal([("Adjustment", -10m, 4m), ("Issue", 6m, 14m), ("Entry", 20m, 20m)], movements.Select(item => (item.Type, item.Quantity, item.Balance)));
        await Assert.ThrowsAsync<ConflictException>(() => supplies.UpsertAsync(null, new UpsertOfficeSupplyRequest { Code = "PAP-CARTA", Name = "Otra" }, TestHarness.Ct));
    }

    [Fact]
    public void Google_optimized_stop_order_is_kept_within_each_priority_tier()
    {
        DeliveryOrder Order(int id, bool priority = false, int level = 3) => new() { Id = id, IsPriority = priority, PriorityLevel = level };
        var googleOrder = new[] { Order(1), Order(2, priority: true, level: 1), Order(3), Order(4, level: 2) };
        Assert.Equal([2, 4, 1, 3], RoutePlanningService.OrderByPriorityTier(googleOrder).Select(order => order.Id));
    }
}
