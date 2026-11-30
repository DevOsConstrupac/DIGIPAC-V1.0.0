using Digipac.DTOs;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

public sealed class InventoryFulfillmentTests : IDisposable
{
    private readonly TestHarness _h = new();

    private Task<List<InventoryMovement>> MovementsAsync(int orderId) =>
        _h.Db.InventoryMovements.AsNoTracking()
            .Where(item => item.ReferenceType == SalesReservationService.ReferenceType && item.ReferenceId == orderId.ToString())
            .OrderBy(item => item.Id)
            .ToListAsync(TestHarness.Ct);

    [Fact]
    public async Task Cancelling_an_order_releases_its_reservation()
    {
        _h.ActAs(AppRoles.Sales);
        var order = await _h.AddOrderAsync(OrderStatus.Created);
        var stock = await _h.AddStockAsync(onHand: 10m, reservedForOrder: 5m, orderId: order.Id);

        await _h.Workflow.ExecuteAsync(order.Id, "cancel", new WorkflowActionRequest { Reason = "El cliente canceló la compra" }, TestHarness.Ct);

        var updated = await _h.ReloadAsync<WarehouseStock>(stock.Id);
        Assert.Equal(OrderStatus.Cancelled, (await _h.ReloadAsync<DeliveryOrder>(order.Id)).Status);
        Assert.Equal(0m, updated.QuantityReserved);
        Assert.Equal(10m, updated.QuantityOnHand);

        var release = Assert.Single(await MovementsAsync(order.Id), item => item.MovementType == InventoryMovementType.ReservationRelease);
        Assert.Equal(5m, release.Quantity);
    }

    [Fact]
    public async Task Full_delivery_dispatches_the_reserved_material()
    {
        _h.ActAs(AppRoles.IT);
        var order = await _h.AddOrderAsync(OrderStatus.InTransit, stageEnteredAtUtc: TestHarness.NowUtc.AddHours(-2));
        var stock = await _h.AddStockAsync(onHand: 10m, reservedForOrder: 4m, orderId: order.Id);

        _h.Db.DeliveryEvidences.Add(new DeliveryEvidence
        {
            OrderId = order.Id,
            OriginalFileName = "entrega.jpg",
            StoredFileName = "entrega.jpg",
            ContentType = "image/jpeg",
            FileSize = 1024,
            UploadedByUserId = "user-1",
            UploadedAtUtc = TestHarness.NowUtc.AddHours(-1)
        });
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var detail = await _h.Workflow.ExecuteAsync(order.Id, "deliver", new WorkflowActionRequest(), TestHarness.Ct);

        Assert.Equal(OrderStatus.Delivered, detail.Order.Status);

        var updated = await _h.ReloadAsync<WarehouseStock>(stock.Id);
        Assert.Equal(6m, updated.QuantityOnHand);
        Assert.Equal(0m, updated.QuantityReserved);

        var dispatch = Assert.Single(await MovementsAsync(order.Id), item => item.MovementType == InventoryMovementType.SaleDispatch);
        Assert.Equal(-4m, dispatch.Quantity);
        Assert.Equal(10m, dispatch.PreviousBalance);
        Assert.Equal(6m, dispatch.NewBalance);
    }

    [Fact]
    public async Task Partial_delivery_dispatches_the_delivered_proportion_and_keeps_the_rest_reserved()
    {
        _h.ActAs(AppRoles.IT);
        var order = await _h.AddOrderAsync(OrderStatus.InTransit, weight: 1000m);
        var stock = await _h.AddStockAsync(onHand: 10m, reservedForOrder: 10m, orderId: order.Id);

        // Etapa 3: la entrega parcial también exige una foto de tipo «Entrega» de la etapa en curso.
        _h.Db.DeliveryEvidences.Add(new DeliveryEvidence
        {
            OrderId = order.Id,
            OriginalFileName = "parcial.jpg",
            StoredFileName = "parcial.jpg",
            ContentType = "image/jpeg",
            FileSize = 1024,
            UploadedByUserId = "user-1",
            UploadedAtUtc = TestHarness.NowUtc.AddHours(-1)
        });
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var detail = await _h.Workflow.ExecuteAsync(order.Id, "partial", new WorkflowActionRequest
        {
            Reason = "No cupo todo el material en la obra",
            DeliveredWeight = 400m,
            RescheduledDate = _h.Clock.Today.AddDays(1)
        }, TestHarness.Ct);

        Assert.Equal(OrderStatus.PartiallyDelivered, detail.Order.Status);
        Assert.Equal(600m, detail.PendingWeight);

        var updated = await _h.ReloadAsync<WarehouseStock>(stock.Id);
        Assert.Equal(6m, updated.QuantityOnHand); // 40 % de 10
        Assert.Equal(6m, updated.QuantityReserved);
    }

    [Fact]
    public async Task Dispatch_is_idempotent_when_nothing_remains_reserved()
    {
        var order = await _h.AddOrderAsync(OrderStatus.Delivered);
        await _h.AddStockAsync(onHand: 10m, reservedForOrder: 3m, orderId: order.Id);

        await _h.Reservations.DispatchForOrderAsync(order.Id, 1m, "user-1", "primera salida", TestHarness.Ct);
        await _h.Reservations.DispatchForOrderAsync(order.Id, 1m, "user-1", "repetida", TestHarness.Ct);
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.Single(await MovementsAsync(order.Id), item => item.MovementType == InventoryMovementType.SaleDispatch);
        Assert.Empty(await _h.Reservations.GetPendingAsync(order.Id, TestHarness.Ct));
    }

    public void Dispose() => _h.Dispose();
}
