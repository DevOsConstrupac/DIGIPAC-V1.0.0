using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

/// <summary>Logística avanzada · Etapa 2: rutas extraordinarias y urgentes con aprobación de cuatro ojos.</summary>
public sealed class ExtraordinaryRouteTests : IDisposable
{
    private const int MatrizId = 10;
    private const int SucursalId = 11;
    private const string Requester = "log-1";
    private const string Approver = "sup-1";
    private const string Driver = "drv-1";

    private readonly TestHarness _harness = new(AppRoles.Logistics, Requester);

    public void Dispose() => _harness.Dispose();

    private ExtraordinaryRouteService Service() =>
        new(_harness.Db, Assignment(), _harness.Transitions, _harness.Notifications, _harness.User, _harness.Clock, _harness.Scope);

    private LoadAssignmentService Assignment() => new(_harness.Db, _harness.Loads, _harness.Transitions, _harness.Clock);

    // ------------------------------------------------------------------ Alta

    [Fact]
    public async Task Request_creates_a_locked_load_with_folio_estimated_km_and_notices()
    {
        var (vehicle, orders) = await SetupAsync();

        var route = await Service().CreateAsync(Request(vehicle.Id, orders), TestHarness.Ct);

        Assert.Equal($"MTZ-REX-{route.Id:000000}", route.Folio);
        Assert.Equal((RouteKinds.Extraordinary, "Extraordinaria", ExtraordinaryRouteStages.Requested, "Solicitada"),
            (route.Kind, route.KindLabel, route.Stage, route.StageLabel));
        Assert.Equal((ExtraordinaryApproval.Pending, "Urgencia del cliente", 1, "chofer.uno", "logistica.uno"),
            (route.ApprovalStatus, route.ReasonLabel, route.Priority, route.DriverName, route.RequestedByName));
        Assert.Equal(orders.Select(order => order.Id), route.Orders.Select(order => order.OrderId));
        Assert.True(route.EstimatedKm > 5m, $"km estimados: {route.EstimatedKm}");
        Assert.Empty(route.AvailableActions); // quien la solicitó no la decide

        var load = await _harness.Db.Loads.AsNoTracking().SingleAsync(item => item.Id == route.LoadId, TestHarness.Ct);
        Assert.Equal((RouteKinds.Extraordinary, LoadStatus.Planned, Driver), (load.RouteKind, load.Status, load.DriverUserId));
        Assert.Equal(load.Id, (await _harness.ReloadAsync<Vehicle>(vehicle.Id)).CurrentLoadId);
        Assert.All(orders, order => Assert.Equal(OrderStatus.Routed, _harness.Db.DeliveryOrders.AsNoTracking().Single(item => item.Id == order.Id).Status));

        Assert.Contains(_harness.Notifications.UserNotifications, item => item.RecipientUserId == Driver && item.Title.Contains(route.Folio));
        Assert.Contains(_harness.Notifications.WarehouseNotifications, item => item.WarehouseId == MatrizId && item.Title.Contains("por aprobar"));
    }

    [Fact]
    public async Task Request_validates_justification_driver_availability_and_unit_capacity()
    {
        var (vehicle, orders) = await SetupAsync();

        var shortJustification = Request(vehicle.Id, orders);
        shortJustification.Justification = "  urgente   ";
        Assert.Equal("extraordinary.justification_required",
            (await Assert.ThrowsAsync<BadRequestException>(() => Service().CreateAsync(shortJustification, TestHarness.Ct))).ErrorCode);

        var heavy = await PendingAsync(weight: 9_000m);
        Assert.Equal("load.over_capacity",
            (await Assert.ThrowsAsync<BusinessRuleException>(() => Service().CreateAsync(Request(vehicle.Id, [heavy]), TestHarness.Ct))).ErrorCode);
        _harness.Db.ChangeTracker.Clear();

        await Service().CreateAsync(Request(vehicle.Id, orders), TestHarness.Ct);
        var other = await VehicleAsync("U2");
        var extra = await PendingAsync();
        Assert.Equal("extraordinary.driver_busy",
            (await Assert.ThrowsAsync<ConflictException>(() => Service().CreateAsync(Request(other.Id, [extra]), TestHarness.Ct))).ErrorCode);
        // La unidad ocupada también se rechaza (validación de la asignación).
        Assert.Equal("vehicle.not_available",
            (await Assert.ThrowsAsync<ConflictException>(() => Service().CreateAsync(Request(vehicle.Id, [extra], driver: "drv-2"), TestHarness.Ct))).ErrorCode);
    }

    [Fact]
    public async Task Branch_users_can_only_request_routes_leaving_their_own_branch()
    {
        var (vehicle, orders) = await SetupAsync();
        _harness.ActAs(AppRoles.Warehouse, "alm-1");
        _harness.Scope.Set(new WarehouseScope(false, SucursalId));

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => Service().CreateAsync(Request(vehicle.Id, orders), TestHarness.Ct));
        Assert.Equal("scope.foreign_warehouse", error.ErrorCode);
    }

    // ------------------------------------------------------------------ Aprobación y salida

    [Fact]
    public async Task Extraordinary_route_cannot_depart_until_a_different_approver_signs_it()
    {
        var (vehicle, orders) = await SetupAsync();
        var route = await Service().CreateAsync(Request(vehicle.Id, orders), TestHarness.Ct);

        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(() => DepartAsync(orders[0].Id));
        Assert.Equal("extraordinary.approval_required", blocked.ErrorCode);
        Assert.Contains(route.Folio, blocked.Message);
        _harness.Db.ChangeTracker.Clear();

        // Cuatro ojos: quien la pidió no la aprueba; Almacén no tiene facultad.
        Assert.Equal("extraordinary.four_eyes",
            (await Assert.ThrowsAsync<ForbiddenException>(() => Service().ApproveAsync(route.Id, new(), TestHarness.Ct))).ErrorCode);
        _harness.ActAs(AppRoles.Warehouse, "alm-1");
        Assert.Equal("extraordinary.approver_role",
            (await Assert.ThrowsAsync<ForbiddenException>(() => Service().ApproveAsync(route.Id, new(), TestHarness.Ct))).ErrorCode);
        _harness.Db.ChangeTracker.Clear();

        _harness.ActAs(AppRoles.Supervisor, Approver);
        Assert.Equal(["approve", "reject"], (await Service().GetAsync(route.Id, TestHarness.Ct)).AvailableActions);
        var approved = await Service().ApproveAsync(route.Id, new ApproveExtraordinaryRouteRequest { Notes = "Cliente con obra detenida" }, TestHarness.Ct);
        Assert.Equal((ExtraordinaryRouteStages.Approved, "supervisor.uno", false), (approved.Stage, approved.DecidedByName, approved.DecidedAfterDispatch));
        Assert.Contains(_harness.Notifications.UserNotifications, item => item.RecipientUserId == Driver && item.Title.Contains("aprobada"));
        Assert.Equal("extraordinary.already_decided",
            (await Assert.ThrowsAsync<ConflictException>(() => Service().ApproveAsync(route.Id, new(), TestHarness.Ct))).ErrorCode);
        _harness.Db.ChangeTracker.Clear();

        await DepartAsync(orders[0].Id);
        var inRoute = await Service().GetAsync(route.Id, TestHarness.Ct);
        Assert.Equal((ExtraordinaryRouteStages.InRoute, nameof(LoadStatus.InTransit)), (inRoute.Stage, inRoute.LoadStatus));
        Assert.Equal(["Requested", "Approved", "InRoute"], inRoute.Timeline.Select(item => item.Stage));
    }

    [Fact]
    public async Task Urgent_route_departs_without_waiting_and_keeps_a_post_approval_pending()
    {
        var (vehicle, orders) = await SetupAsync();
        var route = await Service().CreateAsync(Request(vehicle.Id, orders, RouteKinds.Urgent), TestHarness.Ct);
        Assert.False(route.RequiresPostApproval); // todavía no sale

        await DepartAsync(orders[0].Id);
        var departed = await Service().GetAsync(route.Id, TestHarness.Ct);
        Assert.Equal((ExtraordinaryRouteStages.InRoute, true, false), (departed.Stage, departed.RequiresPostApproval, departed.ApprovalOverdue));

        // Al día siguiente sin aprobar: vencida.
        _harness.Time.Advance(TimeSpan.FromDays(1));
        Assert.True((await Service().GetAsync(route.Id, TestHarness.Ct)).ApprovalOverdue);

        _harness.ActAs(AppRoles.Logistics, Approver);
        var approved = await Service().ApproveAsync(route.Id, new(), TestHarness.Ct);
        Assert.Equal((true, false, false), (approved.DecidedAfterDispatch, approved.RequiresPostApproval, approved.ApprovalOverdue));
        Assert.Contains(approved.Timeline, item => item.Label == "Aprobada (posterior a la salida)");
    }

    [Fact]
    public async Task Rejecting_before_departure_cancels_the_load_frees_the_unit_and_returns_orders_to_routing()
    {
        var (vehicle, orders) = await SetupAsync();
        var route = await Service().CreateAsync(Request(vehicle.Id, orders), TestHarness.Ct);
        _harness.ActAs(AppRoles.Supervisor, Approver);

        await Assert.ThrowsAsync<BadRequestException>(() => Service().RejectAsync(route.Id, new RejectExtraordinaryRouteRequest { Reason = "no" }, TestHarness.Ct));
        var rejected = await Service().RejectAsync(route.Id, new RejectExtraordinaryRouteRequest { Reason = "Se entrega en la ruta regular de mañana" }, TestHarness.Ct);

        Assert.Equal((ExtraordinaryRouteStages.Rejected, "Rechazada", nameof(LoadStatus.Cancelled)), (rejected.Stage, rejected.StageLabel, rejected.LoadStatus));
        Assert.Equal("Se entrega en la ruta regular de mañana", rejected.DecisionNotes);
        Assert.Empty(rejected.AvailableActions);
        var unit = await _harness.ReloadAsync<Vehicle>(vehicle.Id);
        Assert.True(unit.IsAvailable && unit.CurrentLoadId is null);
        Assert.All(orders, order => Assert.Equal(OrderStatus.PendingRouting, _harness.Db.DeliveryOrders.AsNoTracking().Single(item => item.Id == order.Id).Status));
        Assert.Contains(_harness.Notifications.UserNotifications, item => item.RecipientUserId == Requester && item.Title.Contains("rechazada"));

        // Ya libres, los pedidos pueden ir en otra ruta.
        _harness.ActAs(AppRoles.Logistics, Requester);
        await Service().CreateAsync(Request(vehicle.Id, orders), TestHarness.Ct);
    }

    [Fact]
    public async Task Regular_manual_loads_keep_departing_without_approval()
    {
        var (vehicle, orders) = await SetupAsync();
        var load = await Assignment().AssignAsync(new AssignLoadRequest
        {
            RouteDate = TestHarness.NowUtc, VehicleId = vehicle.Id, ReturnWarehouseId = MatrizId, OriginWarehouseId = MatrizId, DriverUserId = Driver,
            Orders = orders.Select((order, index) => new ManualLoadOrderRequest { OrderId = order.Id, Sequence = index + 1 }).ToList(),
        }, Requester, RouteKinds.Regular, "Asignación manual", TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.Equal(RouteKinds.Regular, load.RouteKind);
        await DepartAsync(orders[0].Id);
        Assert.Equal(LoadStatus.InTransit, (await _harness.ReloadAsync<Load>(load.Id)).Status);
    }

    // ------------------------------------------------------------------ Reporte

    [Fact]
    public async Task Report_groups_routes_by_reason_with_estimated_and_tracked_km()
    {
        var (vehicle, orders) = await SetupAsync();
        var first = await Service().CreateAsync(Request(vehicle.Id, orders, RouteKinds.Urgent), TestHarness.Ct);
        await DepartAsync(orders[0].Id);
        _harness.Db.VehiclePositions.AddRange(
            Position(vehicle.Id, first.LoadId, 21.0431m, -89.6324m, 0),
            Position(vehicle.Id, first.LoadId, 21.0254m, -89.6073m, 10),
            Position(vehicle.Id, first.LoadId, 21.0217m, -89.5843m, 20));
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var second = await VehicleAsync("U2");
        var extra = await PendingAsync();
        var otherRequest = Request(second.Id, [extra], driver: "drv-2");
        otherRequest.Reason = ExtraordinaryRouteReasons.Rescue;
        var other = await Service().CreateAsync(otherRequest, TestHarness.Ct);
        _harness.ActAs(AppRoles.Supervisor, Approver);
        await Service().RejectAsync(other.Id, new RejectExtraordinaryRouteRequest { Reason = "Unidad de rescate ya en camino" }, TestHarness.Ct);

        var report = await Service().ReportAsync(TestHarness.NowUtc.AddDays(-1), TestHarness.NowUtc.AddDays(1), TestHarness.Ct);

        Assert.Equal((2, 1, 1, 1, 1), (report.Routes, report.Extraordinary, report.Urgent, report.PendingApproval, report.Rejected));
        var urgency = report.ByReason.Single(row => row.Reason == ExtraordinaryRouteReasons.CustomerUrgency);
        Assert.Equal((1, 1, 0), (urgency.Routes, urgency.Urgent, urgency.Rejected));
        Assert.InRange(urgency.TrackedKm, 4m, 6m); // Matriz → Montebello → Altabrisa ≈ 5.5 km en línea recta
        Assert.Equal(1, report.ByReason.Single(row => row.Reason == ExtraordinaryRouteReasons.Rescue).Rejected);
        Assert.True(report.EstimatedKm > urgency.TrackedKm);

        var pending = await Service().ListAsync(null, null, pendingOnly: true, TestHarness.Ct);
        Assert.Equal(first.Id, Assert.Single(pending).Id);
    }

    // ------------------------------------------------------------------ Apoyo

    private async Task<(Vehicle Vehicle, List<DeliveryOrder> Orders)> SetupAsync()
    {
        _harness.Db.Warehouses.AddRange(
            new Warehouse { Id = MatrizId, Code = "MTZ-T", Name = "Matriz Mérida", Address = "Periférico Norte km 10", IsActive = true, Latitude = 21.0431m, Longitude = -89.6324m, FolioPrefix = "MTZ" },
            new Warehouse { Id = SucursalId, Code = "SUC-T", Name = "Sucursal Oriente", Address = "Calle 50", IsActive = true, FolioPrefix = "SUC" });
        _harness.Db.AuthUsers.AddRange(
            new AuthUser { Id = Driver, Username = "chofer.uno", Role = AppRoles.Driver, IsActive = true },
            new AuthUser { Id = "drv-2", Username = "chofer.dos", Role = AppRoles.Driver, IsActive = true },
            new AuthUser { Id = Requester, Username = "logistica.uno", Role = AppRoles.Logistics, IsActive = true },
            new AuthUser { Id = Approver, Username = "supervisor.uno", Role = AppRoles.Supervisor, IsActive = true });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var vehicle = await VehicleAsync("U1");
        var orders = new List<DeliveryOrder>
        {
            await PendingAsync(21.0254m, -89.6073m),
            await PendingAsync(21.0217m, -89.5843m),
        };
        return (vehicle, orders);
    }

    private async Task<Vehicle> VehicleAsync(string name)
    {
        var vehicle = new Vehicle { Name = name, LicensePlate = $"YUC-{name}", Capacity = 5_000m, IsActive = true, IsAvailable = true, RowVersion = TestHarness.NewVersion() };
        _harness.Db.Vehicles.Add(vehicle);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return vehicle;
    }

    private async Task<DeliveryOrder> PendingAsync(decimal lat = 21.0254m, decimal lng = -89.6073m, decimal weight = 500m)
    {
        var order = await _harness.AddOrderAsync(OrderStatus.PendingRouting, weight);
        order.ExternalFolio = $"MTZ-VENTA-{order.Id:000000}";
        order.DeliveryLatitude = lat;
        order.DeliveryLongitude = lng;
        order.SalesWarehouseId = MatrizId;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return order;
    }

    private static CreateExtraordinaryRouteRequest Request(int vehicleId, IEnumerable<DeliveryOrder> orders, string kind = RouteKinds.Extraordinary, string driver = Driver) => new()
    {
        Kind = kind,
        Reason = ExtraordinaryRouteReasons.CustomerUrgency,
        Justification = "Obra detenida por falta de cemento; el cliente no puede esperar a la ruta regular.",
        Priority = 1,
        RouteDate = TestHarness.NowUtc,
        VehicleId = vehicleId,
        DriverUserId = driver,
        OriginWarehouseId = MatrizId,
        ReturnWarehouseId = MatrizId,
        OrderIds = orders.Select(order => order.Id).ToList(),
    };

    /// <summary>El chofer arranca: el pedido pasa a En tránsito y la carga sale a ruta (aquí actúa el candado).</summary>
    private async Task DepartAsync(int orderId)
    {
        _harness.Db.ChangeTracker.Clear();
        var order = await _harness.Db.DeliveryOrders.SingleAsync(item => item.Id == orderId, TestHarness.Ct);
        await _harness.Transitions.ApplyAsync(order, OrderStatus.InTransit, Driver, "Salida a ruta", TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();
    }

    private static VehiclePosition Position(int vehicleId, int loadId, decimal lat, decimal lng, int minutes) => new()
    {
        VehicleId = vehicleId, LoadId = loadId, Latitude = lat, Longitude = lng, AccuracyMeters = 10m,
        RecordedAtUtc = TestHarness.NowUtc.AddMinutes(minutes), ReceivedAtUtc = TestHarness.NowUtc.AddMinutes(minutes),
    };
}
