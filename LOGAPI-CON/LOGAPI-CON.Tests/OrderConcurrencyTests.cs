using LOGAPI_CON.Controllers;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using LOGAPI_CON.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Tests;

/// <summary>Concurrencia optimista al editar pedidos (Fase 3).</summary>
public sealed class OrderConcurrencyTests : IDisposable
{
    private readonly TestHarness _h = new(AppRoles.Logistics);

    private OrdersController Controller() => new(
        new SqlOrderRepository(_h.Db),
        new OrderStatusService(_h.Workflow),
        _h.Transitions,
        _h.Notifications,
        _h.User,
        _h.Db);

    private static UpdateDeliveryOrderRequest Edit(byte[] version) => new()
    {
        Customer = "Cliente corregido",
        Weight = 150m,
        DeliveryAddress = "Calle 21 #100, Itzimná",
        Sector = "Norte",
        RowVersion = Convert.ToBase64String(version)
    };

    [Fact]
    public async Task Editing_with_a_stale_version_is_rejected_and_nothing_changes()
    {
        var order = await _h.AddOrderAsync(OrderStatus.PendingRouting);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            Controller().Update(order.Id, Edit(TestHarness.NewVersion()), _h.Clock, TestHarness.Ct));

        Assert.Equal("order.concurrency_conflict", error.ErrorCode);
        Assert.Equal("Constructora del Sureste", (await _h.ReloadAsync<DeliveryOrder>(order.Id)).Customer);
    }

    [Fact]
    public async Task Editing_with_the_current_version_updates_capture_fields_and_keeps_the_status()
    {
        var order = await _h.AddOrderAsync(OrderStatus.PendingRouting);

        var result = await Controller().Update(order.Id, Edit(order.RowVersion), _h.Clock, TestHarness.Ct);

        Assert.IsType<OkObjectResult>(result.Result);
        var stored = await _h.ReloadAsync<DeliveryOrder>(order.Id);
        Assert.Equal("Cliente corregido", stored.Customer);
        Assert.Equal(150m, stored.Weight);
        Assert.Equal(OrderStatus.PendingRouting, stored.Status);
    }

    [Fact]
    public async Task Orders_already_in_a_load_cannot_be_edited()
    {
        var order = await _h.AddOrderAsync(OrderStatus.Routed);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            Controller().Update(order.Id, Edit(order.RowVersion), _h.Clock, TestHarness.Ct));

        Assert.Equal("order.not_editable", error.ErrorCode);
    }

    [Fact]
    public async Task Weight_cannot_drop_below_what_was_already_delivered()
    {
        var order = await _h.AddOrderAsync(OrderStatus.Rescheduled, weight: 1000m);
        _h.Db.PartialDeliveries.Add(new PartialDelivery
        {
            OrderId = order.Id,
            OrderedWeight = 1000m,
            DeliveredWeight = 400m,
            PendingWeight = 600m,
            Reason = "Entrega parcial",
            RegisteredByUserId = "user-1"
        });
        await _h.Db.SaveChangesAsync(TestHarness.Ct);

        var request = Edit(order.RowVersion);
        request.Weight = 300m;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Controller().Update(order.Id, request, _h.Clock, TestHarness.Ct));
        Assert.Equal("order.weight_below_delivered", error.ErrorCode);
    }

    [Fact]
    public async Task Repository_update_never_writes_status_or_priority()
    {
        var order = await _h.AddOrderAsync(OrderStatus.Routed);
        _h.Db.ChangeTracker.Clear();

        var stale = await _h.ReloadAsync<DeliveryOrder>(order.Id);
        stale.Status = OrderStatus.PendingRouting; // valor viejo que antes revertía el estatus
        stale.IsPriority = true;
        stale.Customer = "Nuevo nombre";

        Assert.True(await new SqlOrderRepository(_h.Db).UpdateAsync(stale, TestHarness.Ct));

        var stored = await _h.ReloadAsync<DeliveryOrder>(order.Id);
        Assert.Equal(OrderStatus.Routed, stored.Status);
        Assert.False(stored.IsPriority);
        Assert.Equal("Nuevo nombre", stored.Customer);
    }

    [Fact]
    public async Task Repository_update_with_an_outdated_row_version_throws_a_concurrency_exception()
    {
        var order = await _h.AddOrderAsync(OrderStatus.PendingRouting);
        _h.Db.ChangeTracker.Clear();

        var edit = await _h.ReloadAsync<DeliveryOrder>(order.Id);
        edit.Customer = "Edición tardía";
        edit.RowVersion = TestHarness.NewVersion(); // la versión que tenía el cliente ya no es la vigente

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => new SqlOrderRepository(_h.Db).UpdateAsync(edit, TestHarness.Ct));
    }

    public void Dispose() => _h.Dispose();
}
