using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using LOGAPI_CON.Tests.TestSupport;

namespace LOGAPI_CON.Tests;

/// <summary>Tablero logístico: agrupación por estado accionable, retrasos y unidad asignada.</summary>
public sealed class LogisticsBoardTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Logistics, "log-1");
    private LogisticsBoardService Board => new(_harness.Db, _harness.Clock);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task Groups_orders_into_the_four_actionable_states()
    {
        var pending = await _harness.AddOrderAsync(OrderStatus.PendingRouting);
        var rescheduled = await _harness.AddOrderAsync(OrderStatus.Rescheduled);
        var (load, vehicle, inTransit) = await _harness.AddLoadAsync(LoadStatus.InTransit, OrderStatus.InTransit);
        var delivered = await _harness.AddOrderAsync(OrderStatus.Delivered);
        var returned = await _harness.AddOrderAsync(OrderStatus.Returned);
        var partial = await _harness.AddOrderAsync(OrderStatus.PartiallyDelivered);
        await _harness.AddOrderAsync(OrderStatus.Created);          // aún en Ventas: no es de Logística
        await _harness.AddOrderAsync(OrderStatus.Cancelled);        // cancelado: fuera del tablero

        var board = await Board.GetAsync(7, null, TestHarness.Ct);

        var groups = board.Items.ToDictionary(item => item.OrderId, item => item.Group);
        Assert.Equal(LogisticsGroups.PendingRouting, groups[pending.Id]);
        Assert.Equal(LogisticsGroups.PendingRouting, groups[rescheduled.Id]);
        Assert.Equal(LogisticsGroups.InTransit, groups[inTransit[0].Id]);
        Assert.Equal(LogisticsGroups.Delivered, groups[delivered.Id]);
        Assert.Equal(LogisticsGroups.Incident, groups[returned.Id]);
        Assert.Equal(LogisticsGroups.Incident, groups[partial.Id]);
        Assert.Equal(6, board.Items.Count);
        Assert.Equal((2, 1, 1, 2, 0), (board.Counts.PendingRouting, board.Counts.InTransit, board.Counts.Delivered, board.Counts.Incident, board.Counts.Delayed));

        var trip = board.Items.Single(item => item.OrderId == inTransit[0].Id);
        Assert.Equal(load.Id, trip.LoadId);
        Assert.Equal(vehicle.Name, trip.VehicleName);
    }

    [Fact]
    public async Task Overdue_open_orders_count_as_incidents_but_keep_their_group()
    {
        var late = await _harness.AddOrderAsync(OrderStatus.PendingRouting);
        late.ScheduledDate = new DateTime(2026, 11, 7); // hoy en Mérida es 08/11/2026
        var onTime = await _harness.AddOrderAsync(OrderStatus.PendingRouting);
        onTime.ScheduledDate = new DateTime(2026, 11, 8);
        var deliveredLate = await _harness.AddOrderAsync(OrderStatus.Delivered);
        deliveredLate.ScheduledDate = new DateTime(2026, 11, 1); // ya entregado: no es retraso
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var board = await Board.GetAsync(7, null, TestHarness.Ct);

        var item = board.Items.Single(order => order.OrderId == late.Id);
        Assert.True(item.IsDelayed);
        Assert.Equal(LogisticsGroups.PendingRouting, item.Group);
        Assert.False(board.Items.Single(order => order.OrderId == onTime.Id).IsDelayed);
        Assert.False(board.Items.Single(order => order.OrderId == deliveredLate.Id).IsDelayed);
        Assert.Equal(1, board.Counts.Delayed);
        Assert.Equal(1, board.Counts.Incident);
    }

    [Fact]
    public async Task Only_recent_deliveries_are_listed_and_the_period_is_validated()
    {
        var recent = await _harness.AddOrderAsync(OrderStatus.Finished, stageEnteredAtUtc: TestHarness.NowUtc.AddDays(-2));
        var old = await _harness.AddOrderAsync(OrderStatus.Finished, stageEnteredAtUtc: TestHarness.NowUtc.AddDays(-20));

        var ids = (await Board.GetAsync(7, null, TestHarness.Ct)).Items.Select(item => item.OrderId).ToList();
        Assert.Contains(recent.Id, ids);
        Assert.DoesNotContain(old.Id, ids);
        Assert.Contains(old.Id, (await Board.GetAsync(30, null, TestHarness.Ct)).Items.Select(item => item.OrderId));

        await Assert.ThrowsAsync<BadRequestException>(() => Board.GetAsync(0, null, TestHarness.Ct));
        await Assert.ThrowsAsync<BadRequestException>(() => Board.GetAsync(LogisticsBoardService.MaxDeliveredDays + 1, null, TestHarness.Ct));
    }
}
