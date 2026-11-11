using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Tests.TestSupport;
using LOGAPI_CON.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Tests;

/// <summary>Catálogo único del flujo por departamento (fuente de verdad de todas las transiciones).</summary>
public sealed class WorkflowDefinitionsTests
{
    [Fact]
    public void Terminal_statuses_have_no_pending_stage()
    {
        foreach (var status in WorkflowDefinitions.TerminalStatuses)
        {
            Assert.Null(WorkflowDefinitions.GetStage(status));
        }
    }

    [Fact]
    public void Every_action_leads_to_a_stage_or_a_terminal_status_and_never_to_Special()
    {
        foreach (var stage in WorkflowDefinitions.All)
        {
            Assert.True(WorkflowDefinitions.DepartmentLabels.ContainsKey(stage.Department),
                $"La etapa {stage.Status} pertenece a un departamento desconocido: {stage.Department}");

            foreach (var action in stage.Actions.Where(action => action.Kind != WorkflowActionKind.Navigate))
            {
                Assert.NotEmpty(action.Path);
                Assert.DoesNotContain(OrderStatus.Special, action.Path);

                var last = action.Path[^1];
                Assert.True(
                    WorkflowDefinitions.GetStage(last) is not null || WorkflowDefinitions.TerminalStatuses.Contains(last),
                    $"La acción '{action.Code}' de {stage.Status} termina en {last}, que no tiene etapa ni es terminal.");
            }
        }
    }

    [Theory]
    [InlineData(AppRoles.Sales, OrderStatus.Created, true)]
    [InlineData(AppRoles.Driver, OrderStatus.Created, false)]
    [InlineData(AppRoles.Inventory, OrderStatus.PendingInventoryValidation, true)]
    [InlineData(AppRoles.Logistics, OrderStatus.Loaded, false)]
    [InlineData(AppRoles.Supervisor, OrderStatus.Loaded, true)]
    [InlineData(AppRoles.IT, OrderStatus.InTransit, true)] // rol de supervisión: actúa en cualquier etapa
    public void CanAct_respects_the_department_that_owns_the_stage(string role, OrderStatus status, bool expected)
    {
        var stage = WorkflowDefinitions.GetStage(status)!;
        Assert.Equal(expected, WorkflowDefinitions.CanAct(role, stage));
    }
}

/// <summary>
/// Máquina de estados unificada: el PATCH heredado (OrderStatusService → ExecuteTransitionAsync) y la
/// interfaz de trabajo (ExecuteAsync) pasan por las mismas reglas.
/// </summary>
public sealed class WorkflowStateMachineTests : IDisposable
{
    private readonly TestHarness _h = new();

    private static WorkflowActionRequest Reason(string reason = "Revisión completa") => new() { Reason = reason };

    [Fact]
    public async Task Sales_advances_a_created_order_to_inventory_with_full_history()
    {
        _h.ActAs(AppRoles.Sales);
        var order = await _h.AddOrderAsync(OrderStatus.Created);

        var detail = await _h.Workflow.ExecuteTransitionAsync(
            order.Id, OrderStatus.PendingInventoryValidation, isRollback: false, Reason(), ticketReference: "TCK-1", TestHarness.Ct);

        Assert.Equal(OrderStatus.PendingInventoryValidation, detail.Order.Status);

        var history = await _h.Db.OrderStatusHistories.AsNoTracking().Where(item => item.OrderId == order.Id)
            .OrderBy(item => item.Id).ToListAsync(TestHarness.Ct);
        Assert.Equal(new[] { OrderStatus.Validated, OrderStatus.PendingInventoryValidation }, history.Select(item => item.NewStatus));
        Assert.All(history, item => Assert.Equal("TCK-1", item.TicketReference));
    }

    [Fact]
    public async Task Target_inside_an_action_path_stops_at_that_status()
    {
        _h.ActAs(AppRoles.Sales);
        var order = await _h.AddOrderAsync(OrderStatus.Created);

        var detail = await _h.Workflow.ExecuteTransitionAsync(order.Id, OrderStatus.Validated, false, Reason(), null, TestHarness.Ct);

        Assert.Equal(OrderStatus.Validated, detail.Order.Status);
    }

    [Fact]
    public async Task Skipping_supervisor_validation_is_rejected()
    {
        _h.ActAs(AppRoles.Supervisor);
        var order = await _h.AddOrderAsync(OrderStatus.Loaded);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            _h.Workflow.ExecuteTransitionAsync(order.Id, OrderStatus.InTransit, false, Reason(), null, TestHarness.Ct));

        Assert.Equal("workflow.transition_not_allowed", error.ErrorCode);
        Assert.Equal(OrderStatus.Loaded, (await _h.ReloadAsync<DeliveryOrder>(order.Id)).Status);
    }

    [Fact]
    public async Task A_department_cannot_act_on_another_departments_stage()
    {
        _h.ActAs(AppRoles.Driver);
        var order = await _h.AddOrderAsync(OrderStatus.Loaded);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() =>
            _h.Workflow.ExecuteTransitionAsync(order.Id, OrderStatus.SupervisorValidated, false, Reason(), null, TestHarness.Ct));

        Assert.Equal("workflow.not_your_department", error.ErrorCode);
    }

    [Fact]
    public async Task A_cancelled_order_cannot_be_reactivated_even_by_IT()
    {
        _h.ActAs(AppRoles.IT);
        var order = await _h.AddOrderAsync(OrderStatus.Cancelled);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            _h.Workflow.ExecuteTransitionAsync(order.Id, OrderStatus.PendingRouting, false, Reason(), "TCK-9", TestHarness.Ct));

        Assert.Equal("workflow.no_pending_task", error.ErrorCode);
    }

    [Fact]
    public async Task Delivery_requires_photographic_evidence_of_the_current_stage()
    {
        _h.ActAs(AppRoles.Driver);
        var order = await _h.AddOrderAsync(OrderStatus.InTransit);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _h.Workflow.ExecuteAsync(order.Id, "deliver", Reason(), TestHarness.Ct));

        Assert.Equal("workflow.evidence_required", error.ErrorCode);
    }

    [Fact]
    public async Task Rollback_only_follows_return_actions()
    {
        _h.ActAs(AppRoles.Inventory);
        var order = await _h.AddOrderAsync(OrderStatus.PendingInventoryValidation);

        // Avanzar marcado como devolución: no es una acción de tipo Return.
        await Assert.ThrowsAsync<ConflictException>(() =>
            _h.Workflow.ExecuteTransitionAsync(order.Id, OrderStatus.InventoryValidated, isRollback: true, Reason(), null, TestHarness.Ct));

        // Devolver a Ventas sí es una acción Return de la etapa.
        var detail = await _h.Workflow.ExecuteTransitionAsync(
            order.Id, OrderStatus.Created, isRollback: true, Reason("Faltan datos del cliente"), null, TestHarness.Ct);

        Assert.Equal(OrderStatus.Created, detail.Order.Status);
    }

    [Fact]
    public async Task Return_action_requires_a_reason()
    {
        _h.ActAs(AppRoles.Inventory);
        var order = await _h.AddOrderAsync(OrderStatus.PendingInventoryValidation);

        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            _h.Workflow.ExecuteAsync(order.Id, "return", new WorkflowActionRequest(), TestHarness.Ct));

        Assert.Equal("workflow.reason_required", error.ErrorCode);
    }

    public void Dispose() => _h.Dispose();
}

/// <summary>Barra de acciones en masa del panel de órdenes: solo Administración, Dirección e IT, todo o nada.</summary>
public sealed class WorkflowBulkActionsTests : IDisposable
{
    private readonly TestHarness _h = new();

    [Fact]
    public async Task Full_access_role_moves_every_selected_order_in_one_operation()
    {
        _h.ActAs(AppRoles.IT);
        var first = await _h.AddOrderAsync(OrderStatus.Created);
        var second = await _h.AddOrderAsync(OrderStatus.Created);

        var result = await _h.Workflow.BulkTransitionAsync(new BulkTransitionRequest
        {
            OrderIds = [first.Id, second.Id],
            TargetStatus = OrderStatus.PendingInventoryValidation
        }, TestHarness.Ct);

        Assert.Equal(2, result.Updated);
        Assert.Equal(OrderStatus.PendingInventoryValidation, (await _h.ReloadAsync<DeliveryOrder>(first.Id)).Status);
        Assert.Equal(OrderStatus.PendingInventoryValidation, (await _h.ReloadAsync<DeliveryOrder>(second.Id)).Status);
    }

    [Fact]
    public async Task One_invalid_order_rejects_the_whole_batch()
    {
        _h.ActAs(AppRoles.Owner);
        var valid = await _h.AddOrderAsync(OrderStatus.Created);
        var invalid = await _h.AddOrderAsync(OrderStatus.Loaded);

        var error = await Assert.ThrowsAsync<ConflictException>(() => _h.Workflow.BulkTransitionAsync(new BulkTransitionRequest
        {
            OrderIds = [valid.Id, invalid.Id],
            TargetStatus = OrderStatus.PendingInventoryValidation
        }, TestHarness.Ct));

        Assert.Equal("workflow.bulk_rejected", error.ErrorCode);
        Assert.Equal(OrderStatus.Created, (await _h.ReloadAsync<DeliveryOrder>(valid.Id)).Status);
        Assert.Equal(OrderStatus.Loaded, (await _h.ReloadAsync<DeliveryOrder>(invalid.Id)).Status);
    }

    [Fact]
    public async Task Cancelling_in_bulk_requires_a_reason()
    {
        _h.ActAs(AppRoles.Administrator);
        var order = await _h.AddOrderAsync(OrderStatus.Created);

        var error = await Assert.ThrowsAsync<ConflictException>(() => _h.Workflow.BulkTransitionAsync(new BulkTransitionRequest
        {
            OrderIds = [order.Id],
            TargetStatus = OrderStatus.Cancelled
        }, TestHarness.Ct));

        Assert.Equal("workflow.bulk_rejected", error.ErrorCode);
        Assert.Equal(OrderStatus.Created, (await _h.ReloadAsync<DeliveryOrder>(order.Id)).Status);
    }

    [Theory]
    [InlineData(AppRoles.Sales)]
    [InlineData(AppRoles.Supervisor)]
    [InlineData(AppRoles.Logistics)]
    public async Task Operational_roles_cannot_use_bulk_actions(string role)
    {
        _h.ActAs(role);
        var order = await _h.AddOrderAsync(OrderStatus.Created);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => _h.Workflow.BulkTransitionAsync(new BulkTransitionRequest
        {
            OrderIds = [order.Id],
            TargetStatus = OrderStatus.PendingInventoryValidation
        }, TestHarness.Ct));

        Assert.Equal("workflow.bulk_forbidden", error.ErrorCode);
    }

    [Fact]
    public async Task Options_are_the_targets_shared_by_every_selected_order()
    {
        _h.ActAs(AppRoles.IT);
        var created = await _h.AddOrderAsync(OrderStatus.Created);
        var validated = await _h.AddOrderAsync(OrderStatus.Validated);

        var response = await _h.Workflow.GetBulkOptionsAsync([created.Id, validated.Id], TestHarness.Ct);
        var statuses = response.Options.Select(option => option.Status).ToList();

        Assert.Contains(OrderStatus.PendingInventoryValidation, statuses);
        Assert.Contains(OrderStatus.Cancelled, statuses);
        Assert.DoesNotContain(OrderStatus.Validated, statuses);
        Assert.True(response.Options.Single(option => option.Status == OrderStatus.Cancelled).RequiresReason);
    }

    [Fact]
    public void Bulk_policy_is_limited_to_full_access_roles()
    {
        Assert.Equal(AppRoles.FullAccess.OrderBy(role => role), AppPolicies.Roles[AppPolicies.WorkflowBulkActions].OrderBy(role => role));
    }

    public void Dispose() => _h.Dispose();
}
