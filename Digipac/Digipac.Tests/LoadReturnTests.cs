using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

/// <summary>Logística avanzada · Etapa 4: cierre previo y validación GPS del retorno de unidades.</summary>
public sealed class LoadReturnTests : IDisposable
{
    private const decimal WarehouseLat = 21.043100m, WarehouseLng = -89.632400m;
    private const string Supervisor = "sup-1";
    private readonly TestHarness _h = new();

    public void Dispose() => _h.Dispose();

    private LoadReturnService Returns() => new(_h.Db, _h.Loads, _h.Transitions, _h.User, _h.Clock, _h.Notifications);

    /// <summary>≈ 100 m al norte de la sucursal, lectura de hace 2 min con ±15 m.</summary>
    private static ReturnVehicleRequest Near(decimal northDegrees = 0.0009m, decimal? accuracy = 15m, int minutesAgo = 2) => new()
    {
        ReturnLatitude = WarehouseLat + northDegrees,
        ReturnLongitude = WarehouseLng,
        AccuracyMeters = accuracy,
        CapturedAt = TestHarness.NowUtc.AddMinutes(-minutesAgo),
    };

    private async Task LocateWarehouseAsync()
    {
        var warehouse = await _h.Db.Warehouses.SingleAsync(item => item.Id == 1, TestHarness.Ct);
        (warehouse.Latitude, warehouse.Longitude) = (WarehouseLat, WarehouseLng);
        await _h.Db.SaveChangesAsync(TestHarness.Ct);
        _h.Db.ChangeTracker.Clear();
    }

    private async Task<(Load Load, List<DeliveryOrder> Orders)> InRouteAsync(int orders = 2, bool warehouseHasLocation = true)
    {
        var (load, _, list) = await _h.AddLoadAsync(LoadStatus.InTransit, OrderStatus.InTransit, orders);
        if (warehouseHasLocation) await LocateWarehouseAsync();
        _h.Db.ChangeTracker.Clear();
        return (load, list);
    }

    // ------------------------------------------------------------------ Lista de verificación

    [Fact]
    public async Task Checklist_lists_orders_still_on_board_and_what_is_missing()
    {
        var (load, orders) = await InRouteAsync();

        var empty = await Returns().EvaluateAsync(load.Id, new ReturnVehicleRequest(), TestHarness.Ct);

        Assert.Equal(orders.Select(order => order.Id), empty.OnBoardOrders.Select(order => order.OrderId));
        Assert.Equal(["stops", "undelivered", "gps", "range"], empty.Items.Select(item => item.Code));
        Assert.All(empty.Items, item => Assert.False(item.Passed));
        Assert.Equal((ReturnGpsStatuses.Missing, true, false, false, true),
            (empty.GpsStatus, empty.RequiresOverride, empty.CanOverride, empty.Ready, empty.UndeliveredNotesRequired));

        var complete = Near();
        complete.DeclaredReturnOrderIds = orders.Select(order => order.Id).ToList();
        complete.UndeliveredNotes = "Regresan 40 sacos de cemento sin entregar";
        var ready = await Returns().EvaluateAsync(load.Id, complete, TestHarness.Ct);

        Assert.True(ready.Ready);
        Assert.All(ready.Items, item => Assert.True(item.Passed, item.Code));
        Assert.Equal(ReturnGpsStatuses.Valid, ready.GpsStatus);
        Assert.InRange(ready.DistanceMeters!.Value, 90m, 110m);
        Assert.Equal((LoadReturnService.MaxDistanceMeters, LoadReturnService.MaxAccuracyMeters), (ready.MaxDistanceMeters, ready.MaxAccuracyMeters));
    }

    [Fact]
    public async Task A_finished_route_with_every_stop_delivered_only_needs_the_gps_check()
    {
        var (load, _, _) = await _h.AddLoadAsync(LoadStatus.Finished, OrderStatus.Delivered, 2);
        await LocateWarehouseAsync();

        var checklist = await Returns().EvaluateAsync(load.Id, Near(), TestHarness.Ct);

        Assert.Empty(checklist.OnBoardOrders);
        Assert.False(checklist.UndeliveredNotesRequired);
        Assert.True(checklist.Ready);
    }

    [Theory]
    [InlineData("missing", ReturnGpsStatuses.Missing)]
    [InlineData("stale", ReturnGpsStatuses.Stale)]
    [InlineData("no-time", ReturnGpsStatuses.Stale)]
    [InlineData("inaccurate", ReturnGpsStatuses.Inaccurate)]
    [InlineData("no-accuracy", ReturnGpsStatuses.Inaccurate)]
    [InlineData("far", ReturnGpsStatuses.OutOfRange)]
    [InlineData("no-warehouse", ReturnGpsStatuses.NoWarehouseLocation)]
    public async Task Gps_reading_is_classified(string scenario, string expected)
    {
        var (load, _) = await InRouteAsync(warehouseHasLocation: scenario != "no-warehouse");
        var request = scenario switch
        {
            "missing" => new ReturnVehicleRequest(),
            "stale" => Near(minutesAgo: LoadReturnService.MaxFixAgeMinutes + 5),
            "no-time" => new ReturnVehicleRequest { ReturnLatitude = WarehouseLat, ReturnLongitude = WarehouseLng + 0.0005m, AccuracyMeters = 10m },
            "inaccurate" => Near(accuracy: 150m),
            "no-accuracy" => Near(accuracy: null),
            "far" => Near(northDegrees: 0.0045m), // ≈ 500 m
            _ => Near(),
        };

        var checklist = await Returns().EvaluateAsync(load.Id, request, TestHarness.Ct);

        Assert.Equal(expected, checklist.GpsStatus);
        Assert.True(checklist.RequiresOverride);
        if (scenario == "far") Assert.InRange(checklist.DistanceMeters!.Value, 450m, 550m);
    }

    // ------------------------------------------------------------------ Registro

    [Fact]
    public async Task Valid_return_stores_the_reading_and_sends_on_board_orders_back_to_logistics()
    {
        var (load, orders) = await InRouteAsync();
        var request = Near();
        request.DeclaredReturnOrderIds = orders.Select(order => order.Id).ToList();
        request.UndeliveredNotes = "  Regresan 40 sacos de cemento sin entregar  ";

        await Returns().RegisterAsync(load.Id, request, TestHarness.Ct);

        var saved = await _h.ReloadAsync<Load>(load.Id);
        Assert.Equal((LoadStatus.Returned, ReturnValidations.Validated, ReturnGpsStatuses.Valid), (saved.Status, saved.ReturnValidation, saved.ReturnGpsStatus));
        Assert.Equal((request.ReturnLatitude, request.ReturnLongitude, 15m), (saved.ReturnLatitude, saved.ReturnLongitude, saved.ReturnAccuracyMeters));
        Assert.InRange(saved.ReturnDistanceMeters!.Value, 90m, 110m);
        Assert.Equal(TestHarness.NowUtc.AddMinutes(-2), saved.ReturnGpsCapturedAtUtc);
        Assert.Equal("Regresan 40 sacos de cemento sin entregar", saved.ReturnUndeliveredNotes);
        Assert.Null(saved.ReturnOverrideByUserId);

        foreach (var order in orders)
        {
            Assert.Equal(OrderStatus.Returned, (await _h.ReloadAsync<DeliveryOrder>(order.Id)).Status);
        }

        Assert.Empty(await _h.Db.LogisticsIncidents.AsNoTracking().ToListAsync(TestHarness.Ct));
    }

    [Fact]
    public async Task Return_requires_confirming_every_order_on_board_and_declaring_the_material()
    {
        var (load, orders) = await InRouteAsync();

        var partial = Near();
        partial.DeclaredReturnOrderIds = [orders[0].Id];
        Assert.Equal("load.return_stops_unconfirmed", (await Assert.ThrowsAsync<BadRequestException>(() =>
            Returns().RegisterAsync(load.Id, partial, TestHarness.Ct))).ErrorCode);

        var noNotes = Near();
        noNotes.DeclaredReturnOrderIds = orders.Select(order => order.Id).ToList();
        noNotes.UndeliveredNotes = "cemento";
        Assert.Equal("load.return_undelivered_required", (await Assert.ThrowsAsync<BadRequestException>(() =>
            Returns().RegisterAsync(load.Id, noNotes, TestHarness.Ct))).ErrorCode);

        Assert.Equal(LoadStatus.InTransit, (await _h.ReloadAsync<Load>(load.Id)).Status);
    }

    [Fact]
    public async Task Out_of_range_return_needs_a_supervisor_override_that_raises_an_incident()
    {
        var (load, orders) = await InRouteAsync(orders: 1);
        ReturnVehicleRequest Far(string? reason = null)
        {
            var request = Near(northDegrees: 0.0045m);
            request.DeclaredReturnOrderIds = [orders[0].Id];
            request.UndeliveredNotes = "Regresa el pedido completo: obra cerrada";
            request.OverrideReason = reason;
            return request;
        }

        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(() => Returns().RegisterAsync(load.Id, Far(), TestHarness.Ct));
        Assert.Equal("load.return_out_of_range", blocked.ErrorCode);
        Assert.Contains("máximo 300 m", blocked.Message);

        Assert.Equal("load.return_override_role", (await Assert.ThrowsAsync<ForbiddenException>(() =>
            Returns().RegisterAsync(load.Id, Far("La unidad quedó en el patio vecino"), TestHarness.Ct))).ErrorCode);

        _h.ActAs(AppRoles.Supervisor, Supervisor);
        Assert.True((await Returns().EvaluateAsync(load.Id, Far(), TestHarness.Ct)).CanOverride);
        Assert.Equal("load.return_override_reason_required", (await Assert.ThrowsAsync<BadRequestException>(() =>
            Returns().RegisterAsync(load.Id, Far("patio"), TestHarness.Ct))).ErrorCode);

        await Returns().RegisterAsync(load.Id, Far("La unidad quedó en el patio vecino por obras"), TestHarness.Ct);

        var saved = await _h.ReloadAsync<Load>(load.Id);
        Assert.Equal((LoadStatus.Returned, ReturnValidations.Override, ReturnGpsStatuses.OutOfRange, Supervisor),
            (saved.Status, saved.ReturnValidation, saved.ReturnGpsStatus, saved.ReturnOverrideByUserId));
        Assert.Equal("La unidad quedó en el patio vecino por obras", saved.ReturnOverrideReason);

        var incident = await _h.Db.LogisticsIncidents.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal((LogisticsIncidentTypes.ReturnOutOfRange, load.Id, 1, Supervisor, LogisticsIncidentStatus.Open),
            (incident.Type, incident.LoadId!.Value, incident.WarehouseId!.Value, incident.RaisedByUserId, incident.Status));
        Assert.StartsWith("La unidad quedó en el patio vecino por obras · La unidad está a ", incident.Description);
        Assert.Contains(_h.Notifications.WarehouseNotifications, item => item.Title.Contains(incident.Folio));
    }

    [Fact]
    public async Task Missing_gps_is_a_without_gps_incident()
    {
        var (load, orders) = await InRouteAsync(orders: 1);
        _h.ActAs(AppRoles.Supervisor, Supervisor);
        var request = new ReturnVehicleRequest
        {
            DeclaredReturnOrderIds = [orders[0].Id],
            UndeliveredNotes = "Regresa el pedido completo: cliente ausente",
        };

        Assert.Equal("load.return_gps_required", (await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Returns().RegisterAsync(load.Id, request, TestHarness.Ct))).ErrorCode);

        request.OverrideReason = "El celular del chofer se quedó sin batería";
        await Returns().RegisterAsync(load.Id, request, TestHarness.Ct);

        var saved = await _h.ReloadAsync<Load>(load.Id);
        Assert.Equal((ReturnGpsStatuses.Missing, (decimal?)null, (decimal?)null), (saved.ReturnGpsStatus, saved.ReturnLatitude, saved.ReturnDistanceMeters));
        Assert.Equal(LogisticsIncidentTypes.ReturnWithoutGps, (await _h.Db.LogisticsIncidents.AsNoTracking().SingleAsync(TestHarness.Ct)).Type);
    }

    [Fact]
    public async Task The_supervisor_who_authorized_the_return_cannot_resolve_its_incident()
    {
        var (load, orders) = await InRouteAsync(orders: 1);
        _h.ActAs(AppRoles.Supervisor, Supervisor);
        await Returns().RegisterAsync(load.Id, new ReturnVehicleRequest
        {
            DeclaredReturnOrderIds = [orders[0].Id],
            UndeliveredNotes = "Regresa el pedido completo: cliente ausente",
            OverrideReason = "El celular del chofer se quedó sin batería",
        }, TestHarness.Ct);

        var incidents = new LogisticsIncidentService(_h.Db, _h.User, _h.Clock, _h.Scope);
        var open = Assert.Single(await incidents.ListAsync(LogisticsIncidentStatus.Open, null, TestHarness.Ct));
        Assert.Equal(("Retorno sin GPS válido autorizado", false), (open.TypeLabel, open.CanResolve));

        _h.ActAs(AppRoles.Logistics, "log-1");
        Assert.True(Assert.Single(await incidents.ListAsync(LogisticsIncidentStatus.Open, null, TestHarness.Ct)).CanResolve);
    }
}
