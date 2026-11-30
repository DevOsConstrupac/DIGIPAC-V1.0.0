using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

/// <summary>Logística avanzada · Etapa 1: consolidación tipo Mercado Libre (una parada para varios pedidos).</summary>
public sealed class ConsolidationTests : IDisposable
{
    private const int MatrizId = 10;
    private const int SucursalId = 11;

    // Montebello (zona Norte) y un punto a ~55 m; Montes de Amé queda a ~2 km.
    private const decimal Lat = 21.025400m, Lng = -89.607300m;
    private const decimal NearLat = 21.025900m;
    private const decimal FarLat = 21.028500m, FarLng = -89.626300m;

    private readonly TestHarness _harness = new(AppRoles.Logistics);

    public void Dispose() => _harness.Dispose();

    private ConsolidationService Service(int radiusMeters = ConsolidationService.DefaultRadiusMeters) =>
        new(_harness.Db, _harness.User, _harness.Clock,
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Logistics:Consolidation:RadiusMeters"] = radiusMeters.ToString(),
            }).Build(),
            _harness.Scope);

    // ------------------------------------------------------------------ Reglas puras

    [Theory]
    [InlineData("Calle 60 #500, Centro", "C 60 No. 500 centro")]
    [InlineData("Avenida Colón 21, Colonia García Ginerés", "av colon 21 col garcia gineres")]
    [InlineData("Calle 37 por 20 y 22, Montebello, Mérida, Yucatán", "c 37 x 20 x 22 montebello merida yuc")]
    public void Address_normalization_ignores_accents_signs_and_common_abbreviations(string written, string other) =>
        Assert.Equal(ConsolidationService.NormalizeAddress(written), ConsolidationService.NormalizeAddress(other));

    [Fact]
    public void Link_reason_prefers_same_address_then_same_customer_then_nearby_and_never_mixes_warehouses()
    {
        var a = Order(1, "Calle 37 #301, Montebello", Lat, Lng, customerId: 7);
        Assert.Equal(ConsolidationReasons.SameAddress,
            ConsolidationService.LinkReason(a, Order(2, "C. 37 No. 301 montebello", FarLat, FarLng), 150));
        Assert.Equal(ConsolidationReasons.SameCustomer,
            ConsolidationService.LinkReason(a, Order(3, "Calle 39 #10", NearLat, Lng, customerId: 7), 150));
        Assert.Equal(ConsolidationReasons.Nearby,
            ConsolidationService.LinkReason(a, Order(4, "Calle 39 #10", NearLat, Lng, customerId: 8), 150));

        Assert.Null(ConsolidationService.LinkReason(a, Order(5, "Calle 21 #105", FarLat, FarLng, customerId: 7), 150));
        Assert.Null(ConsolidationService.LinkReason(a, Order(6, "Calle 39 #10", NearLat, Lng), radiusMeters: 20));
        Assert.Null(ConsolidationService.LinkReason(a, Order(7, "Calle 37 #301, Montebello", Lat, Lng, warehouseId: SucursalId), 150));
        // Sin coordenadas solo une la dirección idéntica.
        Assert.Null(ConsolidationService.LinkReason(Order(8, "Calle 1", null, null), Order(9, "Calle 2", null, null), 150));
    }

    [Fact]
    public void Grouping_joins_chains_of_nearby_orders_and_keeps_far_ones_alone()
    {
        var orders = new List<DeliveryOrder>
        {
            Order(1, "Calle 37 #301", Lat, Lng),
            Order(2, "Calle 39 #10", NearLat, Lng),
            Order(3, "Calle 41 #5", NearLat + 0.0005m, Lng), // a ~55 m del 2 y ~110 m del 1
            Order(4, "Calle 21 #105", FarLat, FarLng),
        };

        var groups = ConsolidationService.Group(orders, 80);

        Assert.Equal(2, groups.Count);
        Assert.Equal([1, 2, 3], groups.Single(group => group.Count == 3).Select(order => order.Id).Order());
        Assert.Equal(4, groups.Single(group => group.Count == 1)[0].Id);
        Assert.Equal(ConsolidationReasons.Nearby, ConsolidationService.ReasonOf(groups.Single(group => group.Count == 3)));
        Assert.InRange(ConsolidationService.MaxDistance(groups.Single(group => group.Count == 3)), 100, 120);
    }

    [Fact]
    public void Keep_together_moves_members_next_to_the_first_one_and_counts_one_stop()
    {
        var membership = new Dictionary<int, int> { [2] = 50, [5] = 50 };
        int[] sequence = [1, 2, 3, 4, 5];

        Assert.Equal([1, 2, 5, 3, 4], ConsolidationService.KeepTogether(sequence, id => id, membership));
        Assert.Equal(4, ConsolidationService.StopCount(sequence, membership));
    }

    // ------------------------------------------------------------------ Alta y administración

    [Fact]
    public async Task Creating_a_consolidation_keeps_each_order_folio_and_gives_the_group_a_warehouse_folio()
    {
        await WarehouseAsync();
        var first = await PendingAsync("Calle 37 #301, Montebello", Lat, Lng, weight: 300m);
        var second = await PendingAsync("C. 37 No. 301 Montebello", Lat, Lng, weight: 200m);

        var created = await Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [first.Id, second.Id], Notes = "  Misma obra  " }, TestHarness.Ct);

        Assert.Equal($"MTZ-CON-{created.Id:000000}", created.Folio);
        Assert.Equal((ConsolidationStages.Open, "Abierto", ConsolidationReasons.SameAddress, "N"), (created.Stage, created.StageLabel, created.Reason, created.Zone));
        Assert.Equal((500m, MatrizId, "Misma obra"), (created.TotalWeight, created.WarehouseId, created.Notes));
        Assert.Equal([first.ExternalFolio, second.ExternalFolio], created.Orders.Select(item => item.Folio).Order());
        Assert.All(created.Orders, item => Assert.Equal(OrderStatus.PendingRouting.ToString(), item.Status));
        Assert.Equal(["remove-order", "cancel"], created.AvailableActions);

        // El pedido sigue en PendingRouting y el historial por pedido lo muestra.
        Assert.Equal(OrderStatus.PendingRouting, (await _harness.ReloadAsync<DeliveryOrder>(first.Id)).Status);
        Assert.Equal(created.Id, Assert.Single(await Service().ForOrderAsync(first.Id, TestHarness.Ct)).Id);
    }

    [Fact]
    public async Task Creation_rejects_single_orders_far_apart_orders_non_pending_orders_and_double_membership()
    {
        await WarehouseAsync();
        var a = await PendingAsync("Calle 37 #301", Lat, Lng);
        var b = await PendingAsync("Calle 39 #10", NearLat, Lng);
        var far = await PendingAsync("Calle 21 #105", FarLat, FarLng);
        var created = await _harness.AddOrderAsync(OrderStatus.Created);

        var single = await Assert.ThrowsAsync<BadRequestException>(() => Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, a.Id] }, TestHarness.Ct));
        Assert.Equal("consolidation.too_few_orders", single.ErrorCode);

        var notSameStop = await Assert.ThrowsAsync<BusinessRuleException>(() => Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, far.Id] }, TestHarness.Ct));
        Assert.Equal("consolidation.not_same_stop", notSameStop.ErrorCode);

        var notPending = await Assert.ThrowsAsync<ConflictException>(() => Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, created.Id] }, TestHarness.Ct));
        Assert.Equal("consolidation.order_not_pending", notPending.ErrorCode);

        await Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, b.Id] }, TestHarness.Ct);
        var c = await PendingAsync("Calle 37 #301", Lat, Lng);
        var twice = await Assert.ThrowsAsync<ConflictException>(() => Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, c.Id] }, TestHarness.Ct));
        Assert.Equal("consolidation.order_already_consolidated", twice.ErrorCode);
    }

    [Fact]
    public async Task Removing_an_order_keeps_history_and_the_group_cancels_itself_below_two_orders()
    {
        await WarehouseAsync();
        var a = await PendingAsync("Calle 37 #301", Lat, Lng, weight: 100m);
        var b = await PendingAsync("Calle 37 #301", Lat, Lng, weight: 200m);
        var c = await PendingAsync("Calle 37 #301", Lat, Lng, weight: 300m);
        var id = (await Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, b.Id, c.Id] }, TestHarness.Ct)).Id;

        var afterOne = await Service().RemoveOrderAsync(id, c.Id, new ConsolidationDecisionRequest { Reason = "Cliente pidió otra fecha" }, TestHarness.Ct);
        Assert.Equal((ConsolidationStages.Open, 300m), (afterOne.Stage, afterOne.TotalWeight));
        var removed = afterOne.Orders.Single(item => item.OrderId == c.Id);
        Assert.Equal("Cliente pidió otra fecha", removed.RemovalReason);
        Assert.NotNull(removed.RemovedAtUtc);

        // El pedido retirado queda libre para otro consolidado (índice único solo sobre vigentes).
        var other = await PendingAsync("Calle 37 #301", Lat, Lng);
        await Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [c.Id, other.Id] }, TestHarness.Ct);

        var cancelled = await Service().RemoveOrderAsync(id, b.Id, new ConsolidationDecisionRequest { Reason = "Material agotado" }, TestHarness.Ct);
        Assert.Equal((ConsolidationStages.Cancelled, ConsolidationStatus.Cancelled), (cancelled.Stage, cancelled.Status));
        Assert.Contains("menos de 2 pedidos", cancelled.CancellationReason);
        Assert.All(cancelled.Orders, item => Assert.NotNull(item.RemovedAtUtc));
        Assert.Empty(cancelled.AvailableActions);

        var reopen = await Assert.ThrowsAsync<ConflictException>(() =>
            Service().CancelAsync(id, new ConsolidationDecisionRequest { Reason = "Otra vez" }, TestHarness.Ct));
        Assert.Equal("consolidation.not_open", reopen.ErrorCode);
    }

    [Fact]
    public async Task Branch_users_cannot_consolidate_orders_from_another_branch()
    {
        await WarehouseAsync();
        await WarehouseAsync(SucursalId, "SUC");
        var a = await PendingAsync("Calle 37 #301", Lat, Lng);
        var b = await PendingAsync("Calle 37 #301", Lat, Lng);
        _harness.Scope.Set(new WarehouseScope(false, SucursalId));

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, b.Id] }, TestHarness.Ct));
        Assert.Equal("scope.foreign_warehouse", error.ErrorCode);
    }

    // ------------------------------------------------------------------ Sugerencia y cargas propuestas

    [Fact]
    public async Task Suggestion_groups_stops_proposes_loads_by_capacity_and_apply_creates_the_groups()
    {
        await WarehouseAsync();
        await VehicleAsync("U-grande", 1_000m);
        await VehicleAsync("U-chica", 400m);
        var a = await PendingAsync("Calle 37 #301, Montebello", Lat, Lng, weight: 300m);
        var b = await PendingAsync("Calle 37 No 301 Montebello", Lat, Lng, weight: 300m);
        var c = await PendingAsync("Calle 39 #10", NearLat, Lng, weight: 200m);
        var far = await PendingAsync("Calle 21 #105, Montes de Amé", FarLat, FarLng, weight: 350m);

        var suggestion = await Service().SuggestAsync(TestHarness.NowUtc, null, null, TestHarness.Ct);

        Assert.Equal((4, 4, 2), (suggestion.OrdersConsidered, suggestion.StopsBefore, suggestion.StopsAfter));
        var group = Assert.Single(suggestion.Groups);
        Assert.Null(group.ConsolidationId);
        Assert.Equal([a.Id, b.Id, c.Id], group.Orders.Select(item => item.OrderId).Order());
        Assert.Equal(800m, group.Weight);

        // El grupo de 800 kg va completo a la unidad grande; el pedido suelto de 350 kg a la chica.
        Assert.Equal(2, suggestion.Loads.Count);
        var big = suggestion.Loads.Single(load => load.VehicleName == "U-grande");
        Assert.Equal((800m, 80m, 1, 3), (big.Weight, big.UtilizationPercent, big.Stops, big.Orders));
        Assert.Equal([far.Id], suggestion.Loads.Single(load => load.VehicleName == "U-chica").OrderIds);
        Assert.Empty(suggestion.UnassignedOrderIds);

        var applied = await Service().ApplySuggestionAsync(new ApplyConsolidationSuggestionRequest { Date = TestHarness.NowUtc }, TestHarness.Ct);
        var consolidation = Assert.Single(applied);
        Assert.Equal(3, consolidation.Orders.Count);

        // Al volver a sugerir, el grupo aparece como consolidado existente y aplicar ya no duplica nada.
        var again = await Service().SuggestAsync(TestHarness.NowUtc, null, null, TestHarness.Ct);
        Assert.Equal(consolidation.Id, Assert.Single(again.Groups).ConsolidationId);
        Assert.Empty(await Service().ApplySuggestionAsync(new ApplyConsolidationSuggestionRequest { Date = TestHarness.NowUtc }, TestHarness.Ct));
    }

    [Fact]
    public async Task Suggestion_reports_orders_that_do_not_fit_any_unit()
    {
        await WarehouseAsync();
        await VehicleAsync("U-chica", 400m);
        await PendingAsync("Calle 37 #301", Lat, Lng, weight: 300m);
        await PendingAsync("Calle 37 #301", Lat, Lng, weight: 300m);

        var suggestion = await Service().SuggestAsync(TestHarness.NowUtc, null, null, TestHarness.Ct);

        Assert.Empty(suggestion.Loads);
        Assert.Equal(2, suggestion.UnassignedOrderIds.Count);
        Assert.Contains(suggestion.Notes, note => note.Contains("no caben"));
    }

    // ------------------------------------------------------------------ Sincronización con cargas

    [Fact]
    public async Task A_load_must_carry_the_whole_consolidation_and_links_it_until_all_orders_leave()
    {
        await WarehouseAsync();
        var vehicle = await VehicleAsync("U1", 5_000m);
        var a = await PendingAsync("Calle 37 #301", Lat, Lng);
        var b = await PendingAsync("Calle 37 #301", Lat, Lng);
        var id = (await Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, b.Id] }, TestHarness.Ct)).Id;
        _harness.Db.ChangeTracker.Clear();

        _harness.Db.Loads.Add(NewLoad(vehicle.Id, a.Id));
        var incomplete = await Assert.ThrowsAsync<BusinessRuleException>(() => _harness.Db.SaveChangesAsync(TestHarness.Ct));
        Assert.Equal("consolidation.incomplete_load", incomplete.ErrorCode);
        Assert.Contains($"#{b.Id}", incomplete.Message);
        _harness.Db.ChangeTracker.Clear();

        var load = NewLoad(vehicle.Id, a.Id, b.Id);
        _harness.Db.Loads.Add(load);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var loaded = await Service().GetAsync(id, TestHarness.Ct);
        Assert.Equal((load.Id, ConsolidationStages.Loaded, "En carga"), (loaded.LoadId!.Value, loaded.Stage, loaded.StageLabel));
        Assert.Empty(loaded.AvailableActions);
        await Assert.ThrowsAsync<ConflictException>(() =>
            Service().RemoveOrderAsync(id, a.Id, new ConsolidationDecisionRequest { Reason = "Ya está en carga" }, TestHarness.Ct));

        // Replaneación: salen todos los pedidos de la carga → el consolidado vuelve a quedar abierto.
        _harness.Db.LoadOrders.RemoveRange(await _harness.Db.LoadOrders.Where(item => item.LoadId == load.Id).ToListAsync(TestHarness.Ct));
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var reopened = await Service().GetAsync(id, TestHarness.Ct);
        Assert.Equal((null, ConsolidationStages.Open), (reopened.LoadId, reopened.Stage));
    }

    [Fact]
    public void Stage_follows_the_load_that_carries_the_consolidation()
    {
        Assert.Equal(ConsolidationStages.Open, ConsolidationStages.Of(ConsolidationStatus.Open, null));
        Assert.Equal(ConsolidationStages.Open, ConsolidationStages.Of(ConsolidationStatus.Open, LoadStatus.Cancelled));
        Assert.Equal(ConsolidationStages.Loaded, ConsolidationStages.Of(ConsolidationStatus.Open, LoadStatus.ReadyToLoad));
        Assert.Equal(ConsolidationStages.InRoute, ConsolidationStages.Of(ConsolidationStatus.Open, LoadStatus.InTransit));
        Assert.Equal(ConsolidationStages.Closed, ConsolidationStages.Of(ConsolidationStatus.Open, LoadStatus.Finished));
        Assert.Equal(ConsolidationStages.Cancelled, ConsolidationStages.Of(ConsolidationStatus.Cancelled, LoadStatus.InTransit));
    }

    [Fact]
    public async Task Route_planner_puts_a_consolidation_in_one_load_as_consecutive_stops()
    {
        await WarehouseAsync();
        await VehicleAsync("U1", 8_000m);
        var a = await PendingAsync("Calle 37 #301, Montebello", Lat, Lng);
        var loose = await PendingAsync("Calle 21 #105, Montes de Amé", FarLat, FarLng);
        var b = await PendingAsync("Calle 39 #10, Montebello", NearLat, Lng);
        var consolidation = await Service().CreateAsync(new CreateConsolidationRequest { OrderIds = [a.Id, b.Id] }, TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        var planner = new RoutePlanningService(_harness.Db, new NullMaps(), _harness.Loads, _harness.Transitions, _harness.Notifications,
            _harness.User, _harness.Clock, NullLogger<RoutePlanningService>.Instance, new MeridaZoning(), _harness.Scope);

        // La lista de pendientes muestra el folio del consolidado en cada pedido miembro.
        var pending = await planner.ListPendingAsync(TestHarness.NowUtc, TestHarness.Ct);
        Assert.All(pending.Where(item => item.Id != loose.Id), item => Assert.Equal(consolidation.Folio, item.ConsolidationFolio));
        Assert.Null(pending.Single(item => item.Id == loose.Id).ConsolidationFolio);

        var result = await planner.CreatePlanAsync(new PlanRouteRequest { Date = TestHarness.NowUtc, ReturnWarehouseId = MatrizId }, TestHarness.Ct);

        var plan = Assert.Single(result.RoutePlans, item => item.Stops.Any(stop => stop.OrderId == a.Id));
        var ids = plan.Stops.Select(stop => stop.OrderId).ToList();
        Assert.Contains(b.Id, ids);
        Assert.Equal(1, Math.Abs(ids.IndexOf(a.Id) - ids.IndexOf(b.Id)));

        _harness.Db.ChangeTracker.Clear();
        Assert.Equal<int?>(plan.LoadId, (await Service().GetAsync(consolidation.Id, TestHarness.Ct)).LoadId);
        Assert.Equal(ConsolidationStages.Loaded, (await Service().GetAsync(consolidation.Id, TestHarness.Ct)).Stage);
    }

    // ------------------------------------------------------------------ Apoyo

    private static DeliveryOrder Order(int id, string address, decimal? lat, decimal? lng, int? customerId = null, int warehouseId = MatrizId) => new()
    {
        Id = id, Customer = $"Cliente {customerId ?? id}", CustomerId = customerId, DeliveryAddress = address,
        DeliveryLatitude = lat, DeliveryLongitude = lng, SalesWarehouseId = warehouseId, Weight = 100m, CreatedAt = TestHarness.NowUtc,
    };

    private async Task WarehouseAsync(int id = MatrizId, string prefix = "MTZ")
    {
        _harness.Db.Warehouses.Add(new Warehouse
        {
            Id = id, Code = $"{prefix}-T", Name = $"Almacén {prefix}", Address = "Periférico Norte km 10, Mérida", IsActive = true,
            Latitude = 21.0431m, Longitude = -89.6324m, FolioPrefix = prefix,
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
    }

    private async Task<Vehicle> VehicleAsync(string name, decimal capacity)
    {
        var vehicle = new Vehicle { Name = name, LicensePlate = $"YUC-{name}", Capacity = capacity, IsActive = true, IsAvailable = true, RowVersion = TestHarness.NewVersion() };
        _harness.Db.Vehicles.Add(vehicle);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return vehicle;
    }

    private async Task<DeliveryOrder> PendingAsync(string address, decimal lat, decimal lng, decimal weight = 100m, int warehouseId = MatrizId)
    {
        var order = await _harness.AddOrderAsync(OrderStatus.PendingRouting, weight);
        order.ExternalFolio = $"MTZ-VENTA-{order.Id:000000}";
        order.DeliveryAddress = address;
        order.DeliveryLatitude = lat;
        order.DeliveryLongitude = lng;
        order.Sector = "Norte";
        order.SalesWarehouseId = warehouseId;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return order;
    }

    private Load NewLoad(int vehicleId, params int[] orderIds) => new()
    {
        VehicleId = vehicleId, RouteDate = _harness.Clock.Today, Status = LoadStatus.Planned, CreatedByUserId = "user-1",
        OriginWarehouseId = MatrizId, ReturnWarehouseId = MatrizId, TotalWeight = orderIds.Length * 100m,
        Orders = orderIds.Select((orderId, index) => new LoadOrder { OrderId = orderId, Sequence = index + 1, AssignedWeight = 100m }).ToList(),
    };
}
