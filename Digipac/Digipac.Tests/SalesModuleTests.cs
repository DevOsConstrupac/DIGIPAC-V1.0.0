using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

public sealed class SalesModuleTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Sales, "seller-1");
    private readonly SalesAccountingStack _stack;
    private readonly SalesOrderService _sales;

    public SalesModuleTests()
    {
        _stack = new SalesAccountingStack(_harness);
        _sales = _stack.Sales;
    }

    public void Dispose() => _harness.Dispose();

    /// <summary>Venta a crédito con cliente candidato y evaluación aprobada para el monto financiado.</summary>
    private async Task<CreateSalesOrderRequest> CreditSaleAsync(SalesPaymentRequest payment, decimal financed, params SalesOrderLineRequest[] lines)
    {
        var (customer, evaluationId) = await _stack.ApprovedCreditAsync(financed);
        payment.CreditEvaluationId = evaluationId;
        var request = Sale(payment, lines);
        request.CustomerId = customer.Id;
        return request;
    }

    private SalesAnalyticsService Analytics => new(_harness.Db, _harness.Clock);
    private CustomerPortalService Portal => new(_harness.Db, NullLogger<CustomerPortalService>.Instance);

    private async Task<Material> MaterialAsync(decimal onHand, decimal suggestedPrice = 100m)
    {
        var stock = await _harness.AddStockAsync(onHand);
        var material = await _harness.Db.Materials.SingleAsync(item => item.Id == stock.MaterialId, TestHarness.Ct);
        material.TaxRate = 16m;
        material.SuggestedPrice = suggestedPrice;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return material;
    }

    private static CreateSalesOrderRequest Sale(SalesPaymentRequest payment, params SalesOrderLineRequest[] lines) => new()
    {
        Customer = "Constructora del Sureste",
        CustomerPhone = "+52 (999) 123-4567",
        Weight = 500m,
        DeliveryAddress = "Calle 60 #500, Centro, Mérida",
        Sector = "Centro",
        WarehouseId = 1,
        Lines = [.. lines],
        Payment = payment,
    };

    private static SalesOrderLineRequest Line(Material material, decimal quantity, decimal? price = null) =>
        new() { MaterialId = material.Id, Quantity = quantity, UnitPrice = price, FulfillmentAction = SalesOrderService.Reserve };

    // ---- Venta multi-producto y pagos

    [Fact]
    public async Task Multi_line_cash_sale_reserves_each_material_and_returns_change()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var rebar = await MaterialAsync(onHand: 20m);

        var sale = await _sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 1000m },
            Line(cement, 2m, 150m), Line(rebar, 3m, 100m)), TestHarness.Ct);

        Assert.Equal($"ALM-VENTA-{sale.Id:000000}", sale.Folio); // prefijo del almacén (ALM1 → ALM)
        Assert.Equal("9991234567", sale.CustomerPhone);
        Assert.Equal(2, sale.Lines.Count);
        Assert.Equal((600m, 96m, 696m), (sale.Subtotal, sale.TaxAmount, sale.Total));
        Assert.Equal("Paid", sale.PaymentStatus);
        Assert.Equal(0m, sale.BalanceDue);
        Assert.Equal(304m, sale.ChangeGiven);

        var reserved = await _harness.Db.WarehouseStocks.AsNoTracking()
            .ToDictionaryAsync(item => item.MaterialId, item => item.QuantityReserved, TestHarness.Ct);
        Assert.Equal(2m, reserved[cement.Id]);
        Assert.Equal(3m, reserved[rebar.Id]);
    }

    [Fact]
    public async Task Cash_must_cover_total_and_nothing_is_saved_otherwise()
    {
        var cement = await MaterialAsync(onHand: 50m);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 100m }, Line(cement, 1m, 150m)), TestHarness.Ct));

        Assert.Equal("sales.cash_insufficient", error.ErrorCode);
        Assert.Equal(0, await _harness.Db.DeliveryOrders.CountAsync(TestHarness.Ct));
    }

    [Fact]
    public async Task Card_requires_authorization_reference()
    {
        var cement = await MaterialAsync(onHand: 50m);

        await Assert.ThrowsAsync<BadRequestException>(() => _sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Card }, Line(cement, 1m, 100m)), TestHarness.Ct));

        var sale = await _sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Card, Reference = "AUT-883421" }, Line(cement, 1m, 100m)), TestHarness.Ct);
        Assert.Equal("Card", Assert.Single(sale.Payments).Instrument);
        Assert.Equal("Paid", sale.PaymentStatus);
    }

    [Fact]
    public async Task Credit_sale_tracks_balance_until_settled()
    {
        var cement = await MaterialAsync(onHand: 50m);

        var sale = await _sales.CreateAsync(await CreditSaleAsync(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Credit, DownPayment = 116m, DownPaymentInstrument = PaymentInstrument.Cash, AmountTendered = 200m },
            464m, Line(cement, 5m, 100m)), TestHarness.Ct); // 500 + 16 % = 580

        Assert.Equal("Partial", sale.PaymentStatus);
        Assert.Equal(464m, sale.BalanceDue);
        Assert.Equal(84m, sale.ChangeGiven);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.Cash, Amount = 500m }, TestHarness.Ct));
        await Assert.ThrowsAsync<BadRequestException>(() => _sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.BankTransfer, Amount = 100m }, TestHarness.Ct));

        var partial = await _sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.BankTransfer, Amount = 264m, Reference = "SPEI-55120" }, TestHarness.Ct);
        Assert.Equal(200m, partial.BalanceDue);

        var settled = await _sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.Card, Amount = 200m, Reference = "AUT-1234" }, TestHarness.Ct);
        Assert.Equal("Paid", settled.PaymentStatus);
        Assert.Equal(3, settled.Payments.Count);

        await Assert.ThrowsAsync<ConflictException>(() => _sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.Cash, Amount = 1m }, TestHarness.Ct));
    }

    [Fact]
    public async Task Credit_rejects_down_payment_that_covers_total()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var request = await CreditSaleAsync(new SalesPaymentRequest { Method = SalesPaymentMethod.Credit, DownPayment = 116m }, 116m, Line(cement, 1m, 100m));
        await Assert.ThrowsAsync<BadRequestException>(() => _sales.CreateAsync(request, TestHarness.Ct));
    }

    [Theory]
    [InlineData("999 123 456")]
    [InlineData("")]
    [InlineData("abcdefghij")]
    public void Phone_must_have_ten_digits(string phone)
    {
        Assert.Throws<BadRequestException>(() => SalesOrderService.NormalizePhone(phone));
    }

    [Theory]
    [InlineData("9991234567")]
    [InlineData("999-123-4567")]
    [InlineData("+52 999 123 4567")]
    [InlineData("+521 999 123 4567")]
    public void Phone_is_normalized(string phone)
    {
        Assert.Equal("9991234567", SalesOrderService.NormalizePhone(phone));
    }

    [Fact]
    public async Task Fails_whole_sale_when_one_line_lacks_stock_and_rejects_duplicates()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var rebar = await MaterialAsync(onHand: 1m);

        await Assert.ThrowsAsync<ConflictException>(() => _sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 5000m },
            Line(cement, 2m, 100m), Line(rebar, 5m, 100m)), TestHarness.Ct));

        await Assert.ThrowsAsync<BadRequestException>(() => _sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 5000m },
            Line(cement, 1m, 100m), Line(cement, 1m, 100m)), TestHarness.Ct));
    }

    [Fact]
    public async Task Unit_price_falls_back_to_price_quote()
    {
        var cement = await MaterialAsync(onHand: 50m, suggestedPrice: 50m);

        var sale = await _sales.CreateAsync(Sale(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 500m }, Line(cement, 4m)), TestHarness.Ct);

        Assert.Equal(50m, sale.Lines.Single().UnitPrice);
        Assert.Equal(232m, sale.Total); // 200 + 16 %
    }

    // ---- Portal público

    [Fact]
    public async Task Portal_finds_order_only_with_matching_phone_and_folio()
    {
        var cement = await MaterialAsync(onHand: 50m);
        var sale = await _sales.CreateAsync(await CreditSaleAsync(
            new SalesPaymentRequest { Method = SalesPaymentMethod.Credit }, 232m, Line(cement, 2m, 100m)), TestHarness.Ct);

        var byId = await Portal.LookupAsync("999 123 4567", sale.Id.ToString(), TestHarness.Ct);
        Assert.Equal(sale.Id, byId.Id);
        Assert.Equal(232m, byId.BalanceDue);
        Assert.Equal("Pending", byId.PaymentStatus);
        Assert.Single(byId.Items);

        var byFolio = await Portal.LookupAsync("9991234567", sale.Folio!.ToLowerInvariant(), TestHarness.Ct);
        Assert.Equal(sale.Folio, byFolio.Folio);

        // Tickets anteriores al prefijo: "VENTA-000123" sigue encontrando el pedido.
        var legacyTicket = await Portal.LookupAsync("9991234567", $"VENTA-{sale.Id:000000}", TestHarness.Ct);
        Assert.Equal(sale.Id, legacyTicket.Id);
        Assert.Equal(sale.Folio, legacyTicket.Folio);

        var wrongPhone = await Assert.ThrowsAsync<NotFoundException>(() => Portal.LookupAsync("9990000000", sale.Id.ToString(), TestHarness.Ct));
        var wrongFolio = await Assert.ThrowsAsync<NotFoundException>(() => Portal.LookupAsync("9991234567", "99999", TestHarness.Ct));
        Assert.Equal(wrongPhone.Message, wrongFolio.Message);

        await Assert.ThrowsAsync<BadRequestException>(() => Portal.LookupAsync("123", "1", TestHarness.Ct));
    }

    // ---- Analítica

    [Fact]
    public async Task Analytics_rank_materials_heatmap_and_warehouses()
    {
        var cement = await MaterialAsync(onHand: 100m);
        var rebar = await MaterialAsync(onHand: 100m);

        await _sales.CreateAsync(Sale(new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 10_000m },
            Line(cement, 10m, 10m), Line(rebar, 2m, 500m)), TestHarness.Ct);
        await _sales.CreateAsync(Sale(new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 10_000m },
            Line(cement, 5m, 10m)), TestHarness.Ct);

        var top = await Analytics.TopMaterialsAsync(null, null, 10, null, TestHarness.Ct);
        Assert.Equal(cement.Id, top.ByQuantity[0].MaterialId); // 15 piezas
        Assert.Equal(2, top.ByQuantity[0].Orders);
        Assert.Equal(rebar.Id, top.ByAmount[0].MaterialId); // 1,160 vs 174

        // 2026-11-08 18:00 UTC = domingo 12:00 en Mérida.
        var heatmap = await Analytics.HeatmapAsync(null, null, null, TestHarness.Ct);
        Assert.Equal(2, heatmap.Orders[6][12]);
        Assert.Equal(1334m, heatmap.Amount[6][12]);
        Assert.Equal(1334m, heatmap.AmountByWeekday[6]);
        Assert.Equal(0m, heatmap.AmountByHour[11]);

        var warehouses = await Analytics.WarehouseComparisonAsync(null, null, 7, TestHarness.Ct);
        var main = Assert.Single(warehouses.Warehouses);
        Assert.Equal(100m, main.SharePercent);
        Assert.Equal(2, main.Orders);
        // Cemento: 15 vendidas en 30 días (0.5/día) y 85 disponibles → 170 días: no requiere traspaso.
        Assert.DoesNotContain(main.LowCoverage, item => item.MaterialId == cement.Id);
    }

    [Fact]
    public async Task Analytics_validate_range()
    {
        await Assert.ThrowsAsync<BadRequestException>(() =>
            Analytics.TopMaterialsAsync(new DateTime(2026, 11, 8), new DateTime(2026, 11, 1), 10, null, TestHarness.Ct));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            Analytics.HeatmapAsync(new DateTime(2024, 1, 1), new DateTime(2026, 11, 1), null, TestHarness.Ct));
    }
}
