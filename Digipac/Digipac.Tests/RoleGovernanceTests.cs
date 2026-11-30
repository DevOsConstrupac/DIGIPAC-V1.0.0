using System.Reflection;
using System.Security.Claims;
using Digipac.Controllers;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Tests.TestSupport;
using Digipac.Workflow;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Tests;

public sealed class ReadOnlyRoleFilterTests
{
    private static ClaimsPrincipal As(string role) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

    [Theory]
    [InlineData(AppRoles.Administrator, "POST")]
    [InlineData(AppRoles.Administrator, "PUT")]
    [InlineData(AppRoles.Administrator, "PATCH")]
    [InlineData(AppRoles.Administrator, "DELETE")]
    [InlineData(AppRoles.Direction, "POST")]
    [InlineData(AppRoles.Direction, "PUT")]
    [InlineData(AppRoles.Direction, "PATCH")]
    [InlineData(AppRoles.Direction, "DELETE")]
    public void Executive_roles_cannot_mutate(string role, string method) =>
        Assert.True(ReadOnlyRoleFilter.IsBlocked(method, As(role), []));

    [Theory]
    [InlineData(AppRoles.Administrator, "GET")]
    [InlineData(AppRoles.Direction, "GET")]
    [InlineData(AppRoles.Direction, "HEAD")]
    [InlineData(AppRoles.IT, "POST")]
    [InlineData(AppRoles.IT, "DELETE")]
    [InlineData(AppRoles.Sales, "POST")]
    [InlineData(AppRoles.Warehouse, "PUT")]
    public void Reads_and_non_executive_roles_pass(string role, string method) =>
        Assert.False(ReadOnlyRoleFilter.IsBlocked(method, As(role), []));

    [Fact]
    public void Allowlisted_endpoints_and_anonymous_calls_pass()
    {
        Assert.False(ReadOnlyRoleFilter.IsBlocked("POST", As(AppRoles.Direction), [new AllowReadOnlyRolesAttribute("prueba")]));
        Assert.False(ReadOnlyRoleFilter.IsBlocked("POST", new ClaimsPrincipal(new ClaimsIdentity()), []));
    }

    [Fact]
    public void Only_the_documented_endpoints_are_open_to_read_only_roles()
    {
        var expected = new[]
        {
            "AuthController.Logout",
            "AuthController.Refresh",
            "BranchesController.Create",
            "BranchesController.Update",
            "CashShiftsController.Approve",
            "CreditLinesController.Approve",
            "CreditLinesController.Reject",
            "DemoDataController.Seed",
            "ExpenseApprovalsController.Approve",
            "ExpenseApprovalsController.Reject",
            "NotificationsController.DismissForEntity",
            "NotificationsController.MarkAllRead",
            "NotificationsController.MarkRead",
            "PayablesController.Authorize",
            "PayablesController.Reject",
            "SalesController.Availability",
            "SupplierReturnsController.Approve",
            "TicketsController.Create",
            "TimeClockController.Heartbeat",
            "ZonesController.Quote",
        };

        var open = typeof(ReadOnlyRoleFilter).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
            .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(IsMutation)
                .Where(method => method.GetCustomAttribute<AllowReadOnlyRolesAttribute>() is not null
                                 || type.GetCustomAttribute<AllowReadOnlyRolesAttribute>() is not null)
                .Select(method => $"{type.Name}.{method.Name}"))
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(expected, open);
    }

    private static bool IsMutation(MethodInfo method) =>
        method.GetCustomAttributes<HttpMethodAttribute>()
            .SelectMany(attribute => attribute.HttpMethods)
            .Any(verb => verb is "POST" or "PUT" or "PATCH" or "DELETE");
}

public sealed class RoleDataVisibilityTests
{
    private static PurchaseOrderResponse Purchase(string status) => new(
        1, "OC-1", 5, "Proveedor", 1, "Matriz", status, null, 1_500m, "user", DateTime.UtcNow, null, null,
        [new PurchaseOrderLineResponse(1, 1, 10, "CEM-50", "Cemento", 10m, 0m, 10m, 150m, 1_500m)],
        AvailableActions: [PurchaseActions.Receive, PurchaseActions.Cancel]);

    [Fact]
    public void Warehouse_receives_purchases_without_supplier_costs_or_other_actions()
    {
        var visible = RoleDataVisibility.ForRole(Purchase(nameof(PurchaseOrderStatus.Approved)), AppRoles.Warehouse);

        Assert.True(visible.CostsHidden);
        Assert.Equal(0m, visible.TotalAmount);
        Assert.All(visible.Lines, line => Assert.Equal((0m, 0m), (line.UnitCost, line.TotalCost)));
        Assert.Equal([PurchaseActions.Receive], visible.AvailableActions);
    }

    [Theory]
    [InlineData(nameof(PurchaseOrderStatus.Approved), true)]
    [InlineData(nameof(PurchaseOrderStatus.PartiallyReceived), true)]
    [InlineData(nameof(PurchaseOrderStatus.Received), true)]
    [InlineData(nameof(PurchaseOrderStatus.Draft), false)]
    [InlineData(nameof(PurchaseOrderStatus.PendingApproval), false)]
    public void Warehouse_only_sees_what_arrives_physically(string status, bool visible) =>
        Assert.Equal(visible, RoleDataVisibility.CanSeePurchase(AppRoles.Warehouse, status));

    [Theory]
    [InlineData(AppRoles.Administrator)]
    [InlineData(AppRoles.Direction)]
    public void Executive_roles_see_costs_but_no_actions(string role)
    {
        var visible = RoleDataVisibility.ForRole(Purchase(nameof(PurchaseOrderStatus.Approved)), role);

        Assert.False(visible.CostsHidden);
        Assert.Equal(1_500m, visible.TotalAmount);
        Assert.Empty(visible.AvailableActions!);
    }

    [Fact]
    public void Purchasing_keeps_costs_and_actions()
    {
        var visible = RoleDataVisibility.ForRole(Purchase(nameof(PurchaseOrderStatus.Approved)), AppRoles.Purchasing);
        Assert.Equal(1_500m, visible.TotalAmount);
        Assert.Equal(2, visible.AvailableActions!.Count);
    }

    [Theory]
    [InlineData(AppRoles.Warehouse, true)]
    [InlineData(AppRoles.Driver, true)]
    [InlineData(AppRoles.Sales, false)]
    [InlineData(AppRoles.Direction, false)]
    public void Order_amounts_are_hidden_from_warehouse_and_driver(string role, bool hidden)
    {
        var order = new DeliveryOrder { Subtotal = 100m, TaxAmount = 16m, Total = 116m, AmountPaid = 50m, DeliverySurcharge = 20m };
        RoleDataVisibility.ForRole(order, role);
        Assert.Equal(hidden, order.Total == 0m && order.Subtotal == 0m && order.AmountPaid == 0m && order.DeliverySurcharge == 0m);
    }

    [Fact]
    public void Sales_reads_inventory_without_costs()
    {
        Assert.True(RoleDataVisibility.HidesInventoryCosts(AppRoles.Sales));
        Assert.False(RoleDataVisibility.HidesInventoryCosts(AppRoles.Inventory));
    }
}

public sealed class WorkflowRoleGovernanceTests : IDisposable
{
    private readonly TestHarness _h = new();

    public void Dispose() => _h.Dispose();

    [Theory]
    [InlineData(AppRoles.Administrator)]
    [InlineData(AppRoles.Direction)]
    public void Executive_roles_see_every_stage_but_cannot_act(string role)
    {
        Assert.True(WorkflowDefinitions.IsSupervisory(role));
        Assert.All(WorkflowDefinitions.All, stage => Assert.False(WorkflowDefinitions.CanAct(role, stage)));
    }

    [Fact]
    public async Task Direction_cannot_execute_a_workflow_action_even_through_the_service()
    {
        var order = await _h.AddOrderAsync(OrderStatus.Created);
        _h.ActAs(AppRoles.Direction);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() =>
            _h.Workflow.ExecuteAsync(order.Id, "approve", new WorkflowActionRequest(), TestHarness.Ct));

        Assert.Equal("workflow.not_your_department", error.ErrorCode);
        Assert.Equal(OrderStatus.Created, (await _h.ReloadAsync<DeliveryOrder>(order.Id)).Status);
    }

    [Fact]
    public async Task Warehouse_sees_picking_and_loading_tasks_without_amounts()
    {
        var (_, _, orders) = await _h.AddLoadAsync(LoadStatus.Planned, OrderStatus.Routed);
        await _h.AddOrderAsync(OrderStatus.Created);
        await SetTotalsAsync(orders[0].Id);
        _h.ActAs(AppRoles.Warehouse, "almacen-1");

        var inbox = await _h.Workflow.GetInboxAsync(null, null, false, 1, TestHarness.Ct);
        var item = Assert.Single(inbox.Items);
        Assert.Equal(orders[0].Id, item.OrderId);
        Assert.True(item.CanAct);

        var detail = await _h.Workflow.GetDetailAsync(orders[0].Id, TestHarness.Ct);
        Assert.Equal(0m, detail.Order.Total);
        Assert.Equal(0m, detail.Order.Subtotal);
        Assert.Equal(["approve"], detail.Stage!.Actions.Select(action => action.Code));
    }

    [Fact]
    public async Task Warehouse_advances_picking_but_cannot_take_an_order_off_the_route()
    {
        var (_, _, orders) = await _h.AddLoadAsync(LoadStatus.Planned, OrderStatus.Routed, orderCount: 2);
        _h.ActAs(AppRoles.Warehouse, "almacen-1");

        await _h.Workflow.ExecuteAsync(orders[0].Id, "approve", new WorkflowActionRequest(), TestHarness.Ct);
        Assert.Equal(OrderStatus.ReadyToLoad, (await _h.ReloadAsync<DeliveryOrder>(orders[0].Id)).Status);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => _h.Workflow.ExecuteAsync(
            orders[1].Id, "unroute", new WorkflowActionRequest { Reason = "Sin material" }, TestHarness.Ct));
        Assert.Equal("workflow.action_not_allowed_for_role", error.ErrorCode);
        Assert.Equal(OrderStatus.Routed, (await _h.ReloadAsync<DeliveryOrder>(orders[1].Id)).Status);
    }

    [Fact]
    public async Task Driver_only_sees_the_orders_of_their_own_active_load()
    {
        var (mine, _, myOrders) = await _h.AddLoadAsync(LoadStatus.InTransit, OrderStatus.InTransit);
        var (unassigned, _, otherOrders) = await _h.AddLoadAsync(LoadStatus.InTransit, OrderStatus.InTransit);
        mine.DriverUserId = "chofer-1";
        unassigned.DriverUserId = null;
        await _h.Db.SaveChangesAsync(TestHarness.Ct);
        await SetTotalsAsync(myOrders[0].Id);
        _h.Db.ChangeTracker.Clear();
        _h.ActAs(AppRoles.Driver, "chofer-1");

        var inbox = await _h.Workflow.GetInboxAsync(null, null, false, 1, TestHarness.Ct);
        Assert.Equal([myOrders[0].Id], inbox.Items.Select(item => item.OrderId));

        var detail = await _h.Workflow.GetDetailAsync(myOrders[0].Id, TestHarness.Ct);
        Assert.Equal(0m, detail.Order.Total);

        await Assert.ThrowsAsync<NotFoundException>(() => _h.Workflow.GetDetailAsync(otherOrders[0].Id, TestHarness.Ct));
    }

    private async Task SetTotalsAsync(int orderId)
    {
        var order = await _h.Db.DeliveryOrders.SingleAsync(item => item.Id == orderId, TestHarness.Ct);
        order.Subtotal = 1_000m;
        order.TaxAmount = 160m;
        order.Total = 1_160m;
        await _h.Db.SaveChangesAsync(TestHarness.Ct);
        _h.Db.ChangeTracker.Clear();
    }
}
