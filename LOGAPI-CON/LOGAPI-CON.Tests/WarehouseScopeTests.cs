using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Tests.TestSupport;

namespace LOGAPI_CON.Tests;

/// <summary>Pool inteligente: asignación por menor saturación dentro de la sucursal y aislamiento de datos por sucursal.</summary>
public sealed class WarehouseScopeTests : IDisposable
{
    private readonly TestHarness _harness = new(AppRoles.Sales, "ventas-1");

    public void Dispose() => _harness.Dispose();

    private async Task AddUserAsync(string id, string role, int? warehouseId, bool active = true)
    {
        if (warehouseId is not null) await _harness.EnsureWarehouseAsync(warehouseId.Value);
        _harness.Db.AuthUsers.Add(new AuthUser { Id = id, Username = id, PasswordHash = "x", Role = role, WarehouseId = warehouseId, IsActive = active });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
    }

    private async Task<DeliveryOrder> OrderInAsync(int? warehouseId, OrderStatus status = OrderStatus.LogisticsValidated, string? assignedTo = null)
    {
        var order = await _harness.AddOrderAsync(status);
        order.SalesWarehouseId = warehouseId;
        order.AssignedToUserId = assignedTo;
        order.AssignedAtUtc = assignedTo is null ? null : TestHarness.NowUtc.AddHours(-5);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return order;
    }

    private async Task<DeliveryOrder> EnterRoutingAsync(DeliveryOrder order)
    {
        await _harness.Transitions.ApplyAsync(order, [OrderStatus.PendingRouting], "ventas-1", "Prueba de asignación", null, TestHarness.Ct);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return order;
    }

    [Fact]
    public async Task New_tasks_go_to_the_least_loaded_user_of_the_same_branch()
    {
        await AddUserAsync("log-a", AppRoles.Logistics, 1);
        await AddUserAsync("log-b", AppRoles.Logistics, 1);
        await AddUserAsync("log-c", AppRoles.Logistics, 2);         // otra sucursal: nunca recibe pedidos de la 1
        await AddUserAsync("log-off", AppRoles.Logistics, 1, active: false);
        await OrderInAsync(1, OrderStatus.PendingRouting, "log-a"); // log-a ya tiene 2 tareas activas
        await OrderInAsync(1, OrderStatus.PendingRouting, "log-a");

        var first = await EnterRoutingAsync(await OrderInAsync(1));
        var second = await EnterRoutingAsync(await OrderInAsync(1));
        var third = await EnterRoutingAsync(await OrderInAsync(1));

        Assert.Equal("log-b", first.AssignedToUserId);
        Assert.Equal("log-b", second.AssignedToUserId);
        // Empate 2–2: gana quien lleva más tiempo sin recibir una tarea.
        Assert.Equal("log-a", third.AssignedToUserId);
        Assert.NotNull(third.AssignedAtUtc);
    }

    [Fact]
    public async Task Without_candidates_in_the_branch_the_order_stays_in_the_department_pool()
    {
        await AddUserAsync("log-c", AppRoles.Logistics, 2);

        var order = await EnterRoutingAsync(await OrderInAsync(1));

        Assert.Null(order.AssignedToUserId);
    }

    [Fact]
    public async Task Operational_users_only_see_orders_of_their_branch()
    {
        var mine = await OrderInAsync(1, OrderStatus.PendingRouting);
        var shared = await OrderInAsync(null, OrderStatus.PendingRouting);   // importado sin sucursal: visible
        var foreign = await OrderInAsync(2, OrderStatus.PendingRouting);
        _harness.ActAs(AppRoles.Logistics, "log-a");
        _harness.Scope.Set(new WarehouseScope(false, 1));

        var inbox = await _harness.Workflow.GetInboxAsync(null, null, false, 1, TestHarness.Ct);

        Assert.Equal(new[] { mine.Id, shared.Id }.Order(), inbox.Items.Select(item => item.OrderId).Order());
        await Assert.ThrowsAsync<NotFoundException>(() => _harness.Workflow.GetDetailAsync(foreign.Id, TestHarness.Ct));
    }

    [Fact]
    public async Task Users_without_a_branch_are_blocked_until_one_is_assigned()
    {
        await OrderInAsync(1, OrderStatus.PendingRouting);
        _harness.ActAs(AppRoles.Logistics, "log-new");
        _harness.Scope.Set(new WarehouseScope(false, null));

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => _harness.Workflow.GetInboxAsync(null, null, false, 1, TestHarness.Ct));
        Assert.Equal(UserScope.UnassignedCode, error.ErrorCode);
    }

    [Fact]
    public async Task Real_scope_reads_the_branch_and_gives_global_view_to_full_access_roles()
    {
        await AddUserAsync("alm-1", AppRoles.Warehouse, 3);
        await AddUserAsync("nuevo", AppRoles.Sales, null);

        _harness.ActAs(AppRoles.Warehouse, "alm-1");
        var scoped = await new UserScope(_harness.Db, _harness.User).RequireAsync(TestHarness.Ct);
        Assert.Equal(3, scoped.WarehouseId);
        Assert.True(scoped.Allows(3));
        Assert.True(scoped.Allows(null));
        Assert.False(scoped.Allows(4));
        await Assert.ThrowsAsync<ForbiddenException>(() => new UserScope(_harness.Db, _harness.User).ResolveWarehouseAsync(4, TestHarness.Ct));
        Assert.Equal(3, await new UserScope(_harness.Db, _harness.User).ResolveWarehouseAsync(null, TestHarness.Ct));

        _harness.ActAs(AppRoles.Sales, "nuevo");
        Assert.True((await new UserScope(_harness.Db, _harness.User).GetAsync(TestHarness.Ct)).IsUnassigned);

        foreach (var role in AppRoles.FullAccess)
        {
            _harness.ActAs(role, "global");
            Assert.True((await new UserScope(_harness.Db, _harness.User).RequireAsync(TestHarness.Ct)).IsGlobal);
        }
    }
}
