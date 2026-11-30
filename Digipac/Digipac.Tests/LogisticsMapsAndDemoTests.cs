using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Accounting;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

/// <summary>Ruteo por zona con coordenadas saneadas, sucursales con ubicación del mapa, SMTP real y escenarios demo.</summary>
public sealed class LogisticsMapsAndDemoTests : IDisposable
{
    private const int MatrizId = 10;
    private static readonly GeoPoint Matriz = new(21.0431, -89.6324);
    private readonly TestHarness _harness = new(AppRoles.IT, "it-1");

    public LogisticsMapsAndDemoTests()
    {
        _harness.Db.AuthUsers.Add(new AuthUser { Id = "it-1", Username = "it.demo", Role = AppRoles.IT, IsActive = true, Email = "it@digipac.test" });
        _harness.Db.SaveChanges();
    }

    public void Dispose() => _harness.Dispose();

    // ---- Zonas y coordenadas

    [Theory]
    [InlineData(21.0254, -89.6073, "N")]  // Montebello
    [InlineData(21.0285, -89.6263, "N")]  // Montes de Amé
    [InlineData(21.0217, -89.5843, "N")]  // Altabrisa (sector de cobro «Noreste»)
    [InlineData(21.0640, -89.5970, "N")]  // Temozón Norte (fuera del periférico)
    [InlineData(20.9055, -89.6250, "S")]  // Dzununcán
    [InlineData(20.9670, -89.6237, "CENTRO")]
    [InlineData(20.9750, -89.5400, "E")]
    [InlineData(20.9800, -89.7000, "O")]
    public void Routing_zone_groups_the_north_of_merida_inside_and_outside_the_ring(double lat, double lng, string expected) =>
        Assert.Equal(expected, MeridaZoning.RoutingZone(new GeoPoint(lat, lng)).Code);

    [Theory]
    [InlineData(null, null, "sin coordenadas")]
    [InlineData(0d, 0d, "coordenadas (0,0)")]
    [InlineData(19.4326, -99.1332, "fuera de la península")]          // CDMX
    [InlineData(20.96705, -89.62375, "punto por defecto")]             // Plaza Grande exacta
    [InlineData(20.9674, -89.5926, "punto por defecto")]               // centro de los mapas del front
    [InlineData(21.0254, -89.6073, null)]
    public void Invalid_or_placeholder_coordinates_are_rejected(double? lat, double? lng, string? problem)
    {
        var result = GeoSanity.Problem((decimal?)lat, (decimal?)lng);
        if (problem is null) Assert.Null(result);
        else Assert.Contains(problem, result);
    }

    [Fact]
    public void The_shorter_route_wins_when_it_saves_fuel_without_costing_much_more_time()
    {
        var fastest = new RouteResult { TotalDistance = 30, Duration = 40, Polyline = "a" };
        Assert.Same(fastest, GoogleMapsService.PickEfficient(fastest, new RouteResult { TotalDistance = 25, Duration = 52, Polyline = "b" }, false)); // +30 % tiempo
        var shorter = new RouteResult { TotalDistance = 22, Duration = 44, Polyline = "c" };
        Assert.Same(shorter, GoogleMapsService.PickEfficient(fastest, shorter, false));
        var interior = new RouteResult { TotalDistance = 29, Duration = 48, Polyline = "d" };
        Assert.Same(interior, GoogleMapsService.PickEfficient(fastest, interior, interiorPreferred: true));
        Assert.Same(fastest, GoogleMapsService.PickEfficient(fastest, new RouteResult(), true)); // alternativa vacía

        // Circuito Matriz → 2 paradas del norte → Matriz: 60 km por calle contra ~10 km en línea recta es un rodeo.
        static string P(GeoPoint point) => FormattableString.Invariant($"{point.Latitude},{point.Longitude}");
        var stops = new[] { P(new(21.0254, -89.6073)), P(new(21.0217, -89.5843)) };
        Assert.True(GoogleMapsService.DetourRatio(P(Matriz), stops, P(Matriz), new RouteResult { TotalDistance = 60 }) > GoogleMapsService.DetourThreshold);
        Assert.True(GoogleMapsService.DetourRatio(P(Matriz), stops, P(Matriz), new RouteResult { TotalDistance = 11 }) < GoogleMapsService.DetourThreshold);
        Assert.Equal(0, GoogleMapsService.DetourRatio("Calle 60", stops, P(Matriz), new RouteResult { TotalDistance = 11 }));
    }

    // ---- Planeación

    [Fact]
    public async Task North_orders_form_one_load_in_optimal_order_and_the_south_order_never_joins_it()
    {
        await WarehouseAsync();
        await VehicleAsync("U1", 8_000m);
        await VehicleAsync("U2", 3_500m);
        var orders = new List<DeliveryOrder>();
        foreach (var stop in DemoScenarioSeeder.RouteStops)
        {
            orders.Add(await OrderAsync(stop.Customer, stop.Address, stop.Lat, stop.Lng, stop.Sector));
        }

        var result = await Planner(new ScriptedMaps(configured: false)).CreatePlanAsync(Request(), TestHarness.Ct);

        Assert.Equal(2, result.RoutePlans.Count);
        var north = Assert.Single(result.RoutePlans, plan => plan.Zone == "N");
        var south = Assert.Single(result.RoutePlans, plan => plan.Zone == "S");
        Assert.Equal(("Norte", 4), (north.ZoneName, north.Stops.Count));
        Assert.Equal(orders.Take(4).Select(order => order.Id).Order(), north.Stops.Select(stop => stop.OrderId).Order());
        Assert.Equal(orders[4].Id, Assert.Single(south.Stops).OrderId);

        // Todas las paradas traen coordenadas (pin) y la secuencia es 1..n.
        Assert.All(north.Stops, stop => Assert.True(stop.Latitude is not null && stop.Longitude is not null && stop.Zone == "N"));
        Assert.Equal([1, 2, 3, 4], north.Stops.Select(stop => stop.Sequence));

        // El orden es el más corto posible: Matriz → 4 paradas → Matriz (comparado contra los 24 órdenes).
        var points = north.Stops.Select(stop => new GeoPoint((double)stop.Latitude!.Value, (double)stop.Longitude!.Value)).ToList();
        var best = Permutations(points).Min(TourKm);
        Assert.Equal(best, TourKm(points), 6);
        Assert.Equal("haversine", north.OptimizationMethod);

        var load = await _harness.Db.Loads.AsNoTracking().Include(item => item.Orders).SingleAsync(item => item.Id == north.LoadId, TestHarness.Ct);
        Assert.Equal((MatrizId, MatrizId), (load.OriginWarehouseId, load.ReturnWarehouseId));
        Assert.Equal(north.Stops.Select(stop => stop.OrderId), load.Orders.OrderBy(item => item.Sequence).Select(item => item.OrderId));
    }

    [Fact]
    public async Task Bad_coordinates_are_geocoded_again_persisted_and_google_waypoint_order_is_kept()
    {
        await WarehouseAsync();
        await VehicleAsync("U1", 8_000m);
        var stops = DemoScenarioSeeder.RouteStops.Take(4).ToList();
        var zero = await OrderAsync(stops[0].Customer, stops[0].Address, 0m, 0m, "Norte");
        var placeholder = await OrderAsync(stops[1].Customer, stops[1].Address, 20.96705m, -89.62375m, "Norte");
        var third = await OrderAsync(stops[2].Customer, stops[2].Address, stops[2].Lat, stops[2].Lng, "Norte");
        var notSelected = await OrderAsync(stops[3].Customer, stops[3].Address, stops[3].Lat, stops[3].Lng, "Norte");

        var maps = new ScriptedMaps(configured: true) { Optimized = [2, 0, 1] };
        maps.Geocodes[stops[0].Address] = new GeoPoint((double)stops[0].Lat, (double)stops[0].Lng);
        maps.Geocodes[stops[1].Address] = new GeoPoint((double)stops[1].Lat, (double)stops[1].Lng);

        var request = Request();
        request.OrderIds = [zero.Id, placeholder.Id, third.Id];
        var result = await Planner(maps).CreatePlanAsync(request, TestHarness.Ct);

        var plan = Assert.Single(result.RoutePlans);
        Assert.DoesNotContain(plan.Stops, stop => stop.OrderId == notSelected.Id);
        Assert.Equal("Google optimizeWaypointOrder", plan.OptimizationMethod);
        Assert.Contains("Se corrigió la ubicación de 2 pedido(s)", result.Message);
        Assert.True(plan.Stops.Single(stop => stop.OrderId == zero.Id).Regeocoded);
        Assert.All(plan.Stops, stop => Assert.True(GeoSanity.IsUsable(stop.Latitude, stop.Longitude)));
        // Google nunca recibió el (0,0) ni el centro por defecto.
        Assert.DoesNotContain(maps.RouteStops.SelectMany(item => item), stop => stop.StartsWith("0,") || stop.StartsWith("20.96705"));

        var saved = await _harness.Db.DeliveryOrders.AsNoTracking().SingleAsync(item => item.Id == zero.Id, TestHarness.Ct);
        Assert.Equal((stops[0].Lat, stops[0].Lng), (saved.DeliveryLatitude!.Value, saved.DeliveryLongitude!.Value));
        Assert.Equal(OrderStatus.PendingRouting, (await _harness.Db.DeliveryOrders.AsNoTracking().SingleAsync(item => item.Id == notSelected.Id, TestHarness.Ct)).Status);
    }

    [Fact]
    public async Task Pending_list_shows_each_order_zone_and_why_its_coordinates_are_not_usable()
    {
        await WarehouseAsync();
        var good = await OrderAsync("Altabrisa", "Calle 7 #401, Altabrisa", 21.0217m, -89.5843m, "Noreste");
        var zero = await OrderAsync("Sin ubicar", "Calle 50 #120, Dzununcán", 0m, 0m, "Sur");

        var pending = await Planner(new ScriptedMaps(false)).ListPendingAsync(TestHarness.NowUtc, TestHarness.Ct);

        var first = pending.Single(item => item.Id == good.Id);
        Assert.Equal(("N", "Norte", (string?)null), (first.Zone, first.ZoneName, first.CoordinateProblem));
        var second = pending.Single(item => item.Id == zero.Id);
        Assert.Equal(("S", "coordenadas (0,0)"), (second.Zone, second.CoordinateProblem));
    }

    // ---- Sucursales con ubicación del mapa

    [Fact]
    public async Task Branch_keeps_the_coordinates_picked_on_the_map_and_rejects_placeholders()
    {
        var branches = new BranchService(_harness.Db, new UserScope(_harness.Db, _harness.User), _harness.Clock, _harness.User, NullLogger<BranchService>.Instance);
        SaveBranchRequest Branch(decimal lat, decimal lng, string code) => new()
        {
            Code = code, Name = $"Sucursal {code}", Address = "Calle 37 #301, Montebello, Mérida", Latitude = lat, Longitude = lng, InvoiceSerie = code,
        };

        var zero = await Assert.ThrowsAsync<BadRequestException>(() => branches.CreateAsync(Branch(0m, 0m, "CERO"), TestHarness.Ct));
        Assert.Equal("branch.invalid_coordinates", zero.ErrorCode);
        var placeholder = await Assert.ThrowsAsync<BadRequestException>(() => branches.CreateAsync(Branch(20.9674m, -89.5926m, "DEF"), TestHarness.Ct));
        Assert.Contains("punto por defecto", placeholder.Message);

        // Coordenadas del pin arrastrado (8 decimales).
        var created = await branches.CreateAsync(Branch(21.025432191m, -89.607312345m, "MTB"), TestHarness.Ct);
        var stored = await _harness.Db.Warehouses.AsNoTracking().SingleAsync(item => item.Id == created.Id, TestHarness.Ct);
        Assert.Equal((21.02543219m, -89.60731234m), (stored.Latitude!.Value, stored.Longitude!.Value));
        Assert.Equal((stored.Latitude, stored.Longitude), (created.Latitude, created.Longitude));
    }

    // ---- SMTP

    [Fact]
    public void Smtp_settings_detect_empty_values_legacy_keys_and_gmail_pitfalls()
    {
        static SmtpSettings Load(Dictionary<string, string?> values) =>
            SmtpSettings.Load(new ConfigurationBuilder().AddInMemoryCollection(values).Build());

        var empty = Load(new() { ["Email:Smtp:Host"] = "", ["Email:Smtp:From"] = " ", ["Email:Smtp:Port"] = "587" });
        Assert.False(empty.HasHost);
        Assert.Empty(empty.Problems);

        var legacy = Load(new() { ["Smtp:Host"] = "smtp.gmail.com", ["Smtp:User"] = "ventas@gmail.com", ["Smtp:Password"] = "abcd efgh ijkl mnop" });
        Assert.True(legacy.CanSendReal);
        Assert.Equal(("smtp.gmail.com", 587, true, "abcdefghijklmnop", "ventas@gmail.com"), (legacy.Host, legacy.Port, legacy.EnableSsl, legacy.Password, legacy.EffectiveFrom));
        Assert.Contains(legacy.Hints, hint => hint.Contains("espacios"));

        var implicitTls = Load(new() { ["Email:Smtp:Host"] = "smtp.gmail.com", ["Email:Smtp:Port"] = "465", ["Email:Smtp:User"] = "a@gmail.com", ["Email:Smtp:Password"] = "abcdefghijklmnop" });
        Assert.False(implicitTls.CanSendReal);
        Assert.Contains(implicitTls.Problems, problem => problem.Contains("587"));

        var noPassword = Load(new() { ["Email:Smtp:Host"] = "smtp.office365.com", ["Email:Smtp:User"] = "a@empresa.mx" });
        Assert.Contains(noPassword.Problems, problem => problem.Contains("Password"));

        var noHost = Load(new() { ["Email:Smtp:User"] = "a@gmail.com", ["Email:Smtp:Password"] = "x" });
        Assert.Contains(noHost.Problems, problem => problem.Contains("Host"));
        Assert.Equal("a***@gmail.com", SmtpSettings.Mask("ana@gmail.com"));
    }

    [Fact]
    public void Dot_env_fills_only_the_empty_smtp_keys()
    {
        var current = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:Smtp:Host"] = "", ["Email:Smtp:Port"] = "2525",
        }).Build();
        var values = DotEnvSmtp.Values(
        [
            "# correo", "SMTP_HOST=smtp.gmail.com", "SMTP_PORT=587", "SMTP_USER=\"ventas@gmail.com\"", "SMTP_PASSWORD=", "export SMTP_FROM='ventas@gmail.com'",
            "MSSQL_SA_PASSWORD=nunca-se-lee",
        ], current);

        Assert.Equal("smtp.gmail.com", values["Email:Smtp:Host"]);
        Assert.Equal("ventas@gmail.com", values["Email:Smtp:User"]);
        Assert.Equal("ventas@gmail.com", values["Email:Smtp:From"]);
        Assert.False(values.ContainsKey("Email:Smtp:Port"));     // ya configurado: gana appsettings/variables
        Assert.False(values.ContainsKey("Email:Smtp:Password")); // vacío en el .env
        Assert.Equal(3, values.Count);                            // nada fuera de SMTP_*
    }

    [Fact]
    public async Task Test_email_reports_pickup_mode_and_explains_an_incomplete_smtp_configuration()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"digipac-mailtest-{Guid.NewGuid():N}");
        try
        {
            var pickup = Sender(new() { ["Email:Smtp:PickupDirectory"] = folder });
            var sent = await pickup.SendTestAsync("it@digipac.test", TestHarness.Ct);
            Assert.Equal((true, "pickup"), (sent.Sent, sent.Mode));
            Assert.Single(Directory.GetFiles(folder, "*.eml"));

            var broken = Sender(new() { ["Email:Smtp:Host"] = "smtp.gmail.com", ["Email:Smtp:Port"] = "465", ["Email:Smtp:User"] = "a@gmail.com", ["Email:Smtp:Password"] = "abcdefghijklmnop" });
            var failed = await broken.SendTestAsync("it@digipac.test", TestHarness.Ct);
            Assert.False(failed.Sent);
            Assert.Contains("587", failed.Detail);
            Assert.False(broken.CanDeliver(new AuthUser { Email = "x@digipac.test" })); // no se intenta: se canaliza a IT
            Assert.Contains("CONFIGURACIÓN INCOMPLETA", broken.DeliveryMode);

            var auth = SmtpPasswordResetSender.Explain(new System.Net.Mail.SmtpException("5.7.0 Authentication Required"), broken.Settings);
            Assert.Contains("contraseña de aplicación", auth);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    // ---- Escenarios demo

    [Fact]
    public async Task Demo_seed_creates_accounting_and_logistics_scenarios_once()
    {
        var stack = new SalesAccountingStack(_harness);
        var seeder = new DemoScenarioSeeder(_harness.Db, stack.Sales, stack.CustomerCredit, stack.Credit, stack.Histories, _harness.Transitions, _harness.User,
            NullLogger<DemoScenarioSeeder>.Instance);

        var first = await seeder.ApplyAsync(TestHarness.Ct);
        Assert.Empty(first.Warnings);
        var counts = await CountsAsync();
        var second = await seeder.ApplyAsync(TestHarness.Ct);
        Assert.Empty(second.Created);
        Assert.Equal(counts, await CountsAsync());
        Assert.Equal(first.Items.Select(item => item.OrderId), second.Items.Select(item => item.OrderId));

        var db = _harness.Db;
        var frequent = await db.Customers.AsNoTracking().SingleAsync(item => item.CustomerCode == DemoScenarioSeeder.FrequentCode, TestHarness.Ct);
        Assert.True(frequent is { IsCreditCandidate: true, CreditLimit: > 0, LastBureauScore: > 750 });
        // Historial entregado (ya no se consulta el buró): DEMO-FREC favorable con 834; DEMO-RED desfavorable.
        var frequentHistory = await db.CreditHistoryReviews.AsNoTracking().SingleAsync(item => item.CustomerId == frequent.Id, TestHarness.Ct);
        Assert.Equal((834, CreditHistoryVerdict.Favorable), (frequentHistory.Score, frequentHistory.Verdict));
        Assert.True(await db.CreditHistoryReviews.AnyAsync(item => item.Verdict == CreditHistoryVerdict.Unfavorable && item.Score == 506, TestHarness.Ct));
        Assert.True(await db.DeliveryOrders.CountAsync(item => item.CustomerId == frequent.Id, TestHarness.Ct) >= 3); // frecuente por regla

        var pendingCustomer = await db.Customers.AsNoTracking().SingleAsync(item => item.CustomerCode == DemoScenarioSeeder.PendingCode, TestHarness.Ct);
        var request = await db.CreditLineRequests.AsNoTracking().SingleAsync(item => item.CustomerId == pendingCustomer.Id, TestHarness.Ct);
        Assert.Equal((CreditLineRequestStatus.Pending, 250_000m, 60, "system-seed"), (request.Status, request.RequestedLimit, request.RequestedDays, request.RequestedByUserId));
        Assert.Equal(1, await db.Customers.CountAsync(item => item.CustomerCode == DemoScenarioSeeder.RedCode, TestHarness.Ct));

        // Contado con tarjeta: solo los últimos 4 dígitos y CFDI PUE timbrado.
        var card = await db.SalesPayments.AsNoTracking().SingleAsync(item => item.Notes!.Contains("[demo:pue-tarjeta]"), TestHarness.Ct);
        Assert.Equal("************1234", card.MaskedCardNumber);
        Assert.True(await db.CfdiInvoices.AnyAsync(item => item.DeliveryOrderId == card.DeliveryOrderId && item.Type == CfdiType.Income
                                                           && item.PaymentMethodCode == "PUE" && item.Status == CfdiStatus.Stamped, TestHarness.Ct));

        // Crédito PPD: anticipo, CxC con saldo y REP del abono.
        var ppd = first.Items.Single(item => item.Key == "ppd-credito").OrderId!.Value;
        Assert.True(await db.CfdiInvoices.AnyAsync(item => item.DeliveryOrderId == ppd && item.PaymentMethodCode == "PPD", TestHarness.Ct));
        var receivable = await db.AccountsReceivable.AsNoTracking().SingleAsync(item => item.DeliveryOrderId == ppd, TestHarness.Ct);
        Assert.True(receivable.Balance > 0 && receivable.Balance < receivable.OriginalAmount);
        Assert.True(await db.CfdiInvoices.AnyAsync(item => item.Type == CfdiType.Payment && item.AccountReceivableId == receivable.Id, TestHarness.Ct));

        // Corte abierto con efectivo, tarjeta y SPEI.
        var cut = await db.CashRegisterCuts.AsNoTracking().SingleAsync(item => item.ClosedAtUtc == null, TestHarness.Ct);
        var instruments = await db.SalesPayments.AsNoTracking().Where(item => item.CashRegisterCutId == cut.Id).Select(item => item.Instrument).Distinct().ToListAsync(TestHarness.Ct);
        Assert.Superset(new HashSet<PaymentInstrument> { PaymentInstrument.Cash, PaymentInstrument.CreditCard, PaymentInstrument.BankTransfer }, instruments.ToHashSet());

        // Logística: 5 pedidos pendientes de ruteo; los 4 del norte forman una sola carga.
        var pending = await Planner(new ScriptedMaps(false)).ListPendingAsync(TestHarness.NowUtc, TestHarness.Ct);
        Assert.Equal(5, pending.Count);
        var north = pending.Where(item => item.Zone == "N").Select(item => item.Id).ToList();
        Assert.Equal(4, north.Count);
        var matriz = await db.Warehouses.AsNoTracking().SingleAsync(item => item.Code == "MTZ", TestHarness.Ct);
        var plan = await Planner(new ScriptedMaps(false)).CreatePlanAsync(new PlanRouteRequest { Date = TestHarness.NowUtc, ReturnWarehouseId = matriz.Id, OrderIds = north }, TestHarness.Ct);
        var load = Assert.Single(plan.RoutePlans);
        Assert.Equal(north.Order(), load.Stops.Select(stop => stop.OrderId).Order());
        Assert.Equal("N", load.Zone);
    }

    private async Task<(int Orders, int Customers, int Invoices, int Payments, int Vehicles, int Requests)> CountsAsync() =>
        (await _harness.Db.DeliveryOrders.CountAsync(TestHarness.Ct), await _harness.Db.Customers.CountAsync(TestHarness.Ct),
            await _harness.Db.CfdiInvoices.CountAsync(TestHarness.Ct), await _harness.Db.SalesPayments.CountAsync(TestHarness.Ct),
            await _harness.Db.Vehicles.CountAsync(TestHarness.Ct), await _harness.Db.CreditLineRequests.CountAsync(TestHarness.Ct));

    // ---- Apoyo

    private RoutePlanningService Planner(IMapsService maps) =>
        new(_harness.Db, maps, _harness.Loads, _harness.Transitions, _harness.Notifications, _harness.User, _harness.Clock,
            NullLogger<RoutePlanningService>.Instance, new MeridaZoning(), _harness.Scope);

    private static PlanRouteRequest Request() => new() { Date = TestHarness.NowUtc, ReturnWarehouseId = MatrizId };

    private async Task WarehouseAsync()
    {
        _harness.Db.Warehouses.Add(new Warehouse
        {
            Id = MatrizId, Code = "MTZ-T", Name = "Matriz Mérida", Address = "Periférico Norte km 10, Mérida", IsActive = true,
            Latitude = (decimal)Matriz.Latitude, Longitude = (decimal)Matriz.Longitude,
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
    }

    private async Task VehicleAsync(string name, decimal capacity)
    {
        _harness.Db.Vehicles.Add(new Vehicle { Name = name, LicensePlate = $"YUC-{name}", Capacity = capacity, IsActive = true, IsAvailable = true, RowVersion = TestHarness.NewVersion() });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
    }

    private async Task<DeliveryOrder> OrderAsync(string customer, string address, decimal lat, decimal lng, string sector)
    {
        var order = await _harness.AddOrderAsync(OrderStatus.PendingRouting, weight: 667m);
        order.Customer = customer;
        order.DeliveryAddress = address;
        order.DeliveryLatitude = lat;
        order.DeliveryLongitude = lng;
        order.Sector = sector;
        order.SalesWarehouseId = MatrizId;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return order;
    }

    private static double TourKm(IReadOnlyList<GeoPoint> stops)
    {
        var path = new List<GeoPoint> { Matriz };
        path.AddRange(stops);
        path.Add(Matriz);
        return path.Zip(path.Skip(1), (a, b) => RouteOptimizer.HaversineKm((a.Latitude, a.Longitude), (b.Latitude, b.Longitude))).Sum();
    }

    private static IEnumerable<List<GeoPoint>> Permutations(List<GeoPoint> items)
    {
        if (items.Count <= 1)
        {
            yield return [.. items];
            yield break;
        }

        for (var i = 0; i < items.Count; i++)
        {
            var rest = items.Where((_, index) => index != i).ToList();
            foreach (var tail in Permutations(rest))
            {
                yield return [items[i], .. tail];
            }
        }
    }

    private static SmtpPasswordResetSender Sender(Dictionary<string, string?> values) =>
        new(new ConfigurationBuilder().AddInMemoryCollection(values).Build(), new BusinessClock(new ConfigurationBuilder().Build(),
            new FixedTimeProvider(TestHarness.NowUtc), NullLogger<BusinessClock>.Instance), new HostEnvironment(), NullLogger<SmtpPasswordResetSender>.Instance);

    private sealed class HostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "Digipac";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    /// <summary>Google simulado: geocodifica direcciones conocidas y devuelve el orden optimizado indicado.</summary>
    private sealed class ScriptedMaps(bool configured) : IMapsService
    {
        public bool IsConfigured => configured;
        public Dictionary<string, GeoPoint> Geocodes { get; } = [];
        public List<int>? Optimized { get; init; }
        public List<IReadOnlyList<string>> RouteStops { get; } = [];

        public Task<RouteResult> CalculateRouteAsync(string origin, IReadOnlyList<string> stops, string destination, bool optimizeOrder, CancellationToken cancellationToken = default)
        {
            if (!configured) throw new ExternalServiceException("Sin API key.", "maps.not_configured");
            RouteStops.Add(stops);
            return Task.FromResult(new RouteResult
            {
                TotalDistance = 18, Duration = 35, Polyline = "_p~iF~ps|U_ulLnnqC",
                OptimizedStopOrder = optimizeOrder && Optimized is { } order && order.Count == stops.Count ? order : [],
            });
        }

        public Task<GeoPoint?> GeocodeAsync(string address, CancellationToken cancellationToken = default) =>
            Task.FromResult(Geocodes.TryGetValue(address, out var point) ? point : (GeoPoint?)null);

        public Task<RouteMatrix> ComputeRouteMatrixAsync(IReadOnlyList<string> origins, IReadOnlyList<string> destinations, CancellationToken cancellationToken = default) =>
            throw new ExternalServiceException("Sin matriz en la prueba.", "maps.matrix_failed");
    }
}
