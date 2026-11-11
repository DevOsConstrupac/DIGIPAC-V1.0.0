using System.Diagnostics;
using System.Text.Json;
using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using LOGAPI_CON.Tests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LOGAPI_CON.Tests;

/// <summary>Contrato JSON de ventas, datos iniciales y venta de principio a fin sobre ellos.</summary>
public sealed class SalesSeedAndContractTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Sales, "seller-1");
    private readonly SalesOrderService _sales;

    public SalesSeedAndContractTests()
    {
        var priceLists = new PriceListService(_harness.Db, _harness.User, _harness.Clock);
        _sales = new SalesOrderService(_harness.Db, _harness.Transitions, _harness.Notifications, _harness.User,
            _harness.Reservations, priceLists, _harness.Clock, NullLogger<SalesOrderService>.Instance,
            new NullMaps(), new MeridaZoning());
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Sale_payload_from_the_frontend_accepts_payment_methods_by_name()
    {
        // Mismo JSON que envía sales-page.ts. Antes "Cash" no se podía convertir al enum y la API respondía 400.
        const string json = """
        {
          "customer": "Constructora", "customerPhone": "9991234567", "weight": 120, "deliveryAddress": "Calle 60 #500",
          "sector": "Centro", "scheduledDate": null, "warehouseId": 1, "destinationWarehouseId": null,
          "lines": [{ "materialId": 1, "quantity": 2, "unitPrice": null, "fulfillmentAction": "Reserve", "supplierId": null }],
          "payment": { "method": "Credit", "amountTendered": 100, "reference": null, "downPayment": 100, "downPaymentInstrument": "Cash" }
        }
        """;

        var request = JsonSerializer.Deserialize<CreateSalesOrderRequest>(json, JsonSerializerOptions.Web)!;
        Assert.Equal(SalesPaymentMethod.Credit, request.Payment.Method);
        Assert.Equal(PaymentInstrument.Cash, request.Payment.DownPaymentInstrument);

        var payment = JsonSerializer.Deserialize<RegisterSalesPaymentRequest>(
            """{ "instrument": "BankTransfer", "amount": 50, "reference": "SPEI-1" }""", JsonSerializerOptions.Web)!;
        Assert.Equal(PaymentInstrument.BankTransfer, payment.Instrument);

        // También acepta el número y responde por nombre.
        Assert.Equal(SalesPaymentMethod.Card, JsonSerializer.Deserialize<SalesPaymentRequest>("""{ "method": 2 }""", JsonSerializerOptions.Web)!.Method);
        Assert.Contains("\"Cash\"", JsonSerializer.Serialize(new SalesPaymentRequest(), JsonSerializerOptions.Web));
    }

    [Fact]
    public async Task Seed_is_idempotent_and_leaves_every_material_ready_to_sell()
    {
        await SalesSampleDataSeed.ApplyAsync(_harness.Db, TestHarness.NowUtc, TestHarness.Ct);
        var counts = await CountsAsync();
        await SalesSampleDataSeed.ApplyAsync(_harness.Db, TestHarness.NowUtc, TestHarness.Ct);

        Assert.Equal(counts, await CountsAsync());
        Assert.Equal((2, 10, 20, 3, 2, 20), counts);

        var materials = await _harness.Db.Materials.AsNoTracking().ToListAsync(TestHarness.Ct);
        Assert.All(materials, item => Assert.True(item.IsActive && item.IsSellable && !item.IsObsolete && item.SuggestedPrice > 0 && item.WeightKg > 0));
        Assert.All(await _harness.Db.WarehouseStocks.AsNoTracking().ToListAsync(TestHarness.Ct), item => Assert.True(item.AvailableQuantity > 0));
        Assert.Equal(20, await _harness.Db.InventoryMovements.CountAsync(item => item.ReferenceType == "Seed", TestHarness.Ct));
    }

    [Fact]
    public async Task Seed_repairs_a_material_that_could_not_be_sold()
    {
        await SalesSampleDataSeed.ApplyAsync(_harness.Db, TestHarness.NowUtc, TestHarness.Ct);
        var cement = await _harness.Db.Materials.SingleAsync(item => item.SourceKey == "SEED-CEM-GRIS-50", TestHarness.Ct);
        cement.IsObsolete = true;
        cement.IsSellable = false;
        var mainId = await _harness.Db.Warehouses.Where(item => item.Code == SalesSampleDataSeed.MainWarehouseCode).Select(item => item.Id).SingleAsync(TestHarness.Ct);
        var stock = await _harness.Db.WarehouseStocks.SingleAsync(item => item.MaterialId == cement.Id && item.WarehouseId == mainId, TestHarness.Ct);
        stock.QuantityReserved = stock.QuantityOnHand; // todo reservado
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        await SalesSampleDataSeed.ApplyAsync(_harness.Db, TestHarness.NowUtc, TestHarness.Ct);

        var repaired = await _harness.Db.Materials.AsNoTracking().SingleAsync(item => item.Id == cement.Id, TestHarness.Ct);
        Assert.True(repaired.IsSellable && !repaired.IsObsolete);
        var restocked = await _harness.Db.WarehouseStocks.AsNoTracking().SingleAsync(item => item.Id == stock.Id, TestHarness.Ct);
        Assert.Equal(400m, restocked.AvailableQuantity); // nunca reduce: completa lo disponible
    }

    [Fact]
    public async Task Seeded_catalog_supports_a_full_multi_line_cash_sale_with_quoted_volume_prices()
    {
        await SalesSampleDataSeed.ApplyAsync(_harness.Db, TestHarness.NowUtc, TestHarness.Ct);
        var (warehouseId, materials) = await SeededAsync();

        var sale = await _sales.CreateAsync(Sale(warehouseId,
            new SalesPaymentRequest { Method = SalesPaymentMethod.Cash, AmountTendered = 20_000m },
            Line(materials["SEED-CEM-GRIS-50"], 60m), Line(materials["SEED-VAR-38"], 10m)), TestHarness.Ct);

        // Sin precio capturado: 60 bultos toman la escala por volumen (232) y la varilla el precio base (168).
        Assert.Equal([232m, 168m], sale.Lines.Select(line => line.UnitPrice));
        Assert.Equal((15_600m, 2_496m, 18_096m), (sale.Subtotal, sale.TaxAmount, sale.Total));
        Assert.Equal(1_904m, sale.ChangeGiven);
        Assert.Equal("Paid", sale.PaymentStatus);
    }

    [Fact]
    public async Task Seeded_catalog_supports_a_credit_sale_settled_with_a_later_card_payment()
    {
        await SalesSampleDataSeed.ApplyAsync(_harness.Db, TestHarness.NowUtc, TestHarness.Ct);
        var (warehouseId, materials) = await SeededAsync();

        var sale = await _sales.CreateAsync(Sale(warehouseId,
            new SalesPaymentRequest
            {
                Method = SalesPaymentMethod.Credit, DownPayment = 500m, DownPaymentInstrument = PaymentInstrument.Cash, AmountTendered = 500m,
            },
            Line(materials["SEED-BLOCK-15"], 100m)), TestHarness.Ct);

        Assert.Equal(1_798m, sale.Total);
        Assert.Equal(1_298m, sale.BalanceDue);
        Assert.Equal("Partial", sale.PaymentStatus);

        var settled = await _sales.RegisterPaymentAsync(sale.Id,
            new RegisterSalesPaymentRequest { Instrument = PaymentInstrument.Card, Amount = 1_298m, Reference = "883421" }, TestHarness.Ct);

        Assert.Equal(0m, settled.BalanceDue);
        Assert.Equal("Paid", settled.PaymentStatus);
    }

    private async Task<(int, int, int, int, int, int)> CountsAsync() => (
        await _harness.Db.Warehouses.CountAsync(TestHarness.Ct),
        await _harness.Db.Materials.CountAsync(TestHarness.Ct),
        await _harness.Db.WarehouseStocks.CountAsync(TestHarness.Ct),
        await _harness.Db.Customers.CountAsync(TestHarness.Ct),
        await _harness.Db.Suppliers.CountAsync(TestHarness.Ct),
        await _harness.Db.PriceListItems.CountAsync(TestHarness.Ct));

    private async Task<(int WarehouseId, Dictionary<string, int> Materials)> SeededAsync()
    {
        var warehouseId = await _harness.Db.Warehouses
            .Where(item => item.Code == SalesSampleDataSeed.MainWarehouseCode).Select(item => item.Id).SingleAsync(TestHarness.Ct);
        var materials = await _harness.Db.Materials.ToDictionaryAsync(item => item.SourceKey, item => item.Id, TestHarness.Ct);
        return (warehouseId, materials);
    }

    private static CreateSalesOrderRequest Sale(int warehouseId, SalesPaymentRequest payment, params SalesOrderLineRequest[] lines) => new()
    {
        Customer = "Constructora del Sureste SA de CV",
        CustomerPhone = "999 123 4567",
        Weight = 3_000m,
        DeliveryAddress = "Calle 60 #500, Centro, Mérida",
        Sector = "Centro",
        WarehouseId = warehouseId,
        Lines = [.. lines],
        Payment = payment,
    };

    private static SalesOrderLineRequest Line(int materialId, decimal quantity) =>
        new() { MaterialId = materialId, Quantity = quantity, FulfillmentAction = SalesOrderService.Reserve };
}

/// <summary>Errores inesperados que se convierten solos en tickets de IT.</summary>
public sealed class SystemIncidentTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.IT, "it-1");
    private readonly SystemIncidentService _incidents;

    public SystemIncidentTests()
    {
        _incidents = new SystemIncidentService(_harness.Db, _harness.Clock, NullLogger<SystemIncidentService>.Instance);
        _harness.Db.AuthUsers.Add(new AuthUser { Id = "seller-1", Username = "vendedor", Role = AppRoles.Sales, IsActive = true, PasswordHash = "x" });
        _harness.Db.SaveChanges();
    }

    public void Dispose() => _harness.Dispose();

    private static IncidentReport Report(string correlationId, string path = "/api/sales/orders/15", string? userId = "seller-1") => new(
        correlationId, $"00-{correlationId}-0123456789abcdef-00", "POST", path, "server.unexpected", 500,
        "System.InvalidOperationException", "Sequence contains no elements",
        "System.InvalidOperationException: Sequence contains no elements\n   at LOGAPI_CON.Services.SalesOrderService.CreateAsync(CreateSalesOrderRequest request) in C:\\src\\SalesOrderService.cs:line 120\n   at Microsoft.AspNetCore.Mvc.Infrastructure.ActionMethodExecutor.Execute()",
        userId, AppRoles.Sales);

    [Fact]
    public async Task Unexpected_error_opens_a_system_ticket_with_correlation_trace_and_route()
    {
        var code = await _incidents.RecordAsync(Report("162ca6dd9c4d621a7ba5dc7e88464f4c"), TestHarness.Ct);

        var ticket = await _harness.Db.Tickets.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal(code, ticket.TicketCode);
        Assert.StartsWith("TK-", code);
        Assert.Equal(TicketSource.System, ticket.Source);
        Assert.Equal(TicketStatus.New, ticket.Status);
        Assert.Equal(TicketPriority.High, ticket.Priority);
        Assert.Equal(TicketCategories.Software, ticket.Category);
        Assert.Equal("162ca6dd9c4d621a7ba5dc7e88464f4c", ticket.CorrelationId);
        Assert.Equal("POST /api/sales/orders/15", ticket.ErrorPath);
        Assert.Equal("seller-1", ticket.ReportedByUserId); // el usuario afectado lo ve en "Mis tickets"
        Assert.Contains("162ca6dd9c4d621a7ba5dc7e88464f4c", ticket.Description);
        Assert.Contains("SalesOrderService.CreateAsync", ticket.Description); // traza
    }

    [Fact]
    public async Task Repeated_errors_are_grouped_and_escalate_until_the_ticket_is_resolved()
    {
        var first = await _incidents.RecordAsync(Report("aaaa0000000000000000000000000001"), TestHarness.Ct);
        for (var i = 2; i <= SystemIncidentService.CriticalAfterOccurrences; i++)
        {
            // Otro id en la ruta y otro folio: misma falla, mismo ticket.
            Assert.Equal(first, await _incidents.RecordAsync(Report($"aaaa{i:D28}", $"/api/sales/orders/{i}"), TestHarness.Ct));
        }

        var grouped = await _harness.Db.Tickets.SingleAsync(TestHarness.Ct);
        Assert.Equal(SystemIncidentService.CriticalAfterOccurrences, grouped.OccurrenceCount);
        Assert.Equal(TicketPriority.Critical, grouped.Priority);
        Assert.Equal($"aaaa{SystemIncidentService.CriticalAfterOccurrences:D28}", grouped.CorrelationId);

        grouped.Status = TicketStatus.Resolved;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        // Si vuelve a ocurrir tras resolverse, se abre un ticket nuevo.
        Assert.NotEqual(first, await _incidents.RecordAsync(Report("bbbb0000000000000000000000000001"), TestHarness.Ct));
        // Una falla en otra ruta tampoco se mezcla.
        Assert.NotEqual(first, await _incidents.RecordAsync(Report("cccc0000000000000000000000000001", "/api/loads"), TestHarness.Ct));
    }

    [Fact]
    public async Task Anonymous_or_unknown_users_leave_the_reporter_empty()
    {
        await _incidents.RecordAsync(Report("dddd0000000000000000000000000001", userId: null), TestHarness.Ct);
        await _incidents.RecordAsync(Report("eeee0000000000000000000000000001", "/api/public/orders/lookup", userId: "borrado"), TestHarness.Ct);

        Assert.All(await _harness.Db.Tickets.AsNoTracking().ToListAsync(TestHarness.Ct), ticket => Assert.Null(ticket.ReportedByUserId));
    }

    [Fact]
    public async Task Support_finds_the_incident_by_the_folio_the_user_saw()
    {
        await _incidents.RecordAsync(Report("162ca6dd9c4d621a7ba5dc7e88464f4c"), TestHarness.Ct);
        var tickets = new TicketService(_harness.Db, _harness.User, _harness.Clock, NullLogger<TicketService>.Instance);

        var found = await tickets.ListAsync(null, null, null, null, "162ca6dd9c4d621a7ba5dc7e88464f4c", TestHarness.Ct);

        var item = Assert.Single(found.Items);
        Assert.Equal(TicketSource.System, item.Source);
        Assert.Equal("POST /api/sales/orders/15", item.ErrorPath);
        Assert.Equal("vendedor", item.ReportedByUsername);
    }

    [Fact]
    public async Task Global_handler_reports_500s_and_returns_the_ticket_folio()
    {
        using var activity = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();
        var reporter = new FakeReporter();
        var (handler, context) = Handler(reporter);

        Assert.True(await handler.TryHandleAsync(context, new InvalidOperationException("boom"), CancellationToken.None));

        var report = Assert.Single(reporter.Reports);
        Assert.Equal(RequestTrace.ShortId(activity.Id!), report.CorrelationId);
        Assert.Equal("/api/sales/orders", report.Path);
        Assert.Equal("System.InvalidOperationException", report.ExceptionType);
        Assert.Contains("boom", report.StackTrace);

        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("TK-000077", json.RootElement.GetProperty(GlobalExceptionHandler.IncidentTicketExtension).GetString());
    }

    [Fact]
    public async Task Global_handler_does_not_open_tickets_for_business_errors()
    {
        var reporter = new FakeReporter();
        var (handler, context) = Handler(reporter);

        await handler.TryHandleAsync(context, new BadRequestException("Falta el celular."), CancellationToken.None);

        Assert.Empty(reporter.Reports);
        Assert.Equal(400, context.Response.StatusCode);
    }

    private static (GlobalExceptionHandler, DefaultHttpContext) Handler(IIncidentReporter reporter)
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Method = "POST";
        context.Request.Path = "/api/sales/orders";
        context.Response.Body = new MemoryStream();
        var handler = new GlobalExceptionHandler(
            services.GetRequiredService<IProblemDetailsService>(),
            services.GetRequiredService<ILogger<GlobalExceptionHandler>>(),
            reporter);
        return (handler, context);
    }

    private sealed class FakeReporter : IIncidentReporter
    {
        public List<IncidentReport> Reports { get; } = [];

        public Task<string?> ReportAsync(IncidentReport report, CancellationToken cancellationToken)
        {
            Reports.Add(report);
            return Task.FromResult<string?>("TK-000077");
        }
    }
}
