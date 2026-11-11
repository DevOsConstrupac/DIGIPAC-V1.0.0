using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Tests;

/// <summary>Coherencia entre la carga, la unidad y el estatus de sus pedidos (LoadLifecycleService).</summary>
public sealed class LoadLifecycleTests : IDisposable
{
    private readonly TestHarness _h = new();

    private async Task MoveAsync(DeliveryOrder order, OrderStatus status)
    {
        await _h.Transitions.ApplyAsync(order, status, "user-1", "prueba", TestHarness.Ct);
        await _h.Db.SaveChangesAsync(TestHarness.Ct);
    }

    [Fact]
    public async Task Load_follows_its_orders_from_planned_to_finished()
    {
        var (load, _, orders) = await _h.AddLoadAsync(LoadStatus.Planned, OrderStatus.Routed, orderCount: 2);

        await MoveAsync(orders[0], OrderStatus.Loaded);
        Assert.Equal(LoadStatus.Planned, (await _h.ReloadAsync<Load>(load.Id)).Status); // falta un pedido por cargar

        await MoveAsync(orders[1], OrderStatus.Loaded);
        Assert.Equal(LoadStatus.Loaded, (await _h.ReloadAsync<Load>(load.Id)).Status);

        await MoveAsync(orders[0], OrderStatus.InTransit);
        var dispatched = await _h.ReloadAsync<Load>(load.Id);
        Assert.Equal(LoadStatus.InTransit, dispatched.Status);
        Assert.NotNull(dispatched.DispatchedAtUtc);

        await MoveAsync(orders[0], OrderStatus.Delivered);
        Assert.Equal(LoadStatus.InTransit, (await _h.ReloadAsync<Load>(load.Id)).Status); // el segundo sigue arriba

        await MoveAsync(orders[1], OrderStatus.Returned);
        var finished = await _h.ReloadAsync<Load>(load.Id);
        Assert.Equal(LoadStatus.Finished, finished.Status);
        Assert.NotNull(finished.CompletedAtUtc);
    }

    [Fact]
    public async Task Unrouting_the_last_order_cancels_the_load_and_frees_the_vehicle()
    {
        var (load, vehicle, orders) = await _h.AddLoadAsync(LoadStatus.Planned, OrderStatus.Routed);

        await MoveAsync(orders[0], OrderStatus.PendingRouting);

        Assert.Equal(LoadStatus.Cancelled, (await _h.ReloadAsync<Load>(load.Id)).Status);
        Assert.Empty(await _h.Db.LoadOrders.AsNoTracking().Where(item => item.LoadId == load.Id).ToListAsync(TestHarness.Ct));

        var freed = await _h.ReloadAsync<Vehicle>(vehicle.Id);
        Assert.True(freed.IsAvailable);
        Assert.Null(freed.CurrentLoadId);
    }

    [Fact]
    public async Task Registering_the_return_frees_the_vehicle_and_returns_orders_still_on_board()
    {
        var (load, vehicle, orders) = await _h.AddLoadAsync(LoadStatus.InTransit, OrderStatus.InTransit);

        var (returned, onBoard) = await _h.Loads.RegisterReturnAsync(load.Id, new ReturnVehicleRequest(), "user-1", TestHarness.Ct);
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.Equal(LoadStatus.Returned, returned.Status);
        Assert.Equal(1, returned.ActualReturnWarehouseId);
        Assert.Equal(orders[0].Id, Assert.Single(onBoard).Id);

        var freed = await _h.ReloadAsync<Vehicle>(vehicle.Id);
        Assert.True(freed.IsAvailable);
        Assert.True(freed.IsActive);
        Assert.Null(freed.CurrentLoadId);
    }

    [Fact]
    public async Task Return_restores_the_legacy_lock_but_never_reactivates_an_administrative_deactivation()
    {
        // Candado heredado: el código anterior apagaba IsActive al bloquear la unidad para la carga.
        var (load, vehicle, _) = await _h.AddLoadAsync(LoadStatus.Finished, OrderStatus.Delivered, vehicleIsActive: false);

        await _h.Loads.RegisterReturnAsync(load.Id, new ReturnVehicleRequest(), "user-1", TestHarness.Ct);
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.True((await _h.ReloadAsync<Vehicle>(vehicle.Id)).IsActive);

        // Baja administrativa real (sin carga): bloquearla para una carga se rechaza.
        var deactivated = await _h.ReloadAsync<Vehicle>(vehicle.Id);
        var tracked = await _h.Db.Vehicles.SingleAsync(item => item.Id == deactivated.Id, TestHarness.Ct);
        tracked.IsActive = false;
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var error = Assert.Throws<ConflictException>(() => _h.Loads.LockVehicle(tracked, new Load { RouteDate = _h.Clock.Today }, "user-1"));
        Assert.Equal("vehicle.inactive", error.ErrorCode);
        Assert.False(tracked.IsActive);
        Assert.Null(tracked.CurrentLoadId);
    }

    [Fact]
    public async Task Return_cannot_be_registered_twice()
    {
        var (load, _, _) = await _h.AddLoadAsync(LoadStatus.Finished, OrderStatus.Delivered);

        await _h.Loads.RegisterReturnAsync(load.Id, new ReturnVehicleRequest(), "user-1", TestHarness.Ct);
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            _h.Loads.RegisterReturnAsync(load.Id, new ReturnVehicleRequest(), "user-1", TestHarness.Ct));
        Assert.Equal("load.already_returned", error.ErrorCode);
    }

    public void Dispose() => _h.Dispose();
}
