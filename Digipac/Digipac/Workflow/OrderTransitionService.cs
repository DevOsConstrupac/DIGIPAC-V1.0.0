using Digipac.Data;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Services;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Workflow;

/// <summary>Único punto donde cambia el estatus de un pedido.</summary>
public sealed class OrderTransitionService(
    AppDbContext db,
    LoadLifecycleService loads,
    INotificationService notifications,
    SalesReservationService reservations,
    TaskAssignmentService assignment,
    Digipac.Services.Accounting.SalesAccountingService? accounting = null)
{
    public async Task ApplyAsync(
        DeliveryOrder order,
        IReadOnlyList<OrderStatus> path,
        string userId,
        string reason,
        string? ticketReference,
        CancellationToken cancellationToken)
    {
        if (path.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var normalizedReason = Truncate(reason.Trim(), 500);
        var ticket = string.IsNullOrWhiteSpace(ticketReference) ? null : Truncate(ticketReference.Trim(), 100);

        foreach (var status in path)
        {
            if (status == order.Status)
            {
                continue;
            }

            db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                PreviousStatus = order.Status,
                NewStatus = status,
                ChangedByUserId = userId,
                ChangedAt = now,
                TicketReference = ticket,
                Reason = normalizedReason
            });

            order.Status = status;
        }

        order.StageEnteredAtUtc = now;
        order.AssignedToUserId = null;
        order.AssignedAtUtc = null;

        // Liberar la reserva al cancelar y despacharla al entregar son operaciones idempotentes.
        if (path.Contains(OrderStatus.Cancelled))
        {
            await reservations.ReleaseForOrderAsync(order.Id, userId, $"Pedido cancelado: {normalizedReason}", cancellationToken);
            if (accounting is not null)
            {
                await accounting.OnOrderCancelledAsync(order.Id, userId, normalizedReason, cancellationToken);
            }
        }
        else if (path.Contains(OrderStatus.Delivered) || path.Contains(OrderStatus.Finished))
        {
            await reservations.DispatchForOrderAsync(order.Id, 1m, userId, $"Salida por entrega del pedido #{order.Id}", cancellationToken);
        }

        await loads.OnOrderStatusChangedAsync(order, userId, cancellationToken);
        await notifications.CompleteOpenForEntityAsync(NotificationService.OrderEntity, order.Id, cancellationToken);
        await QueueNotificationsForCurrentStageAsync(order, userId, cancellationToken);
    }

    public Task ApplyAsync(
        DeliveryOrder order,
        OrderStatus target,
        string userId,
        string reason,
        CancellationToken cancellationToken,
        string? ticketReference = null) =>
        ApplyAsync(order, [target], userId, reason, ticketReference, cancellationToken);

    public async Task RegisterCreatedAsync(DeliveryOrder order, string userId, string origin, CancellationToken cancellationToken)
    {
        order.StageEnteredAtUtc ??= order.CreatedAt == default ? DateTime.UtcNow : order.CreatedAt;

        db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            PreviousStatus = order.Status,
            NewStatus = order.Status,
            ChangedByUserId = userId,
            ChangedAt = DateTime.UtcNow,
            Reason = Truncate($"Pedido creado desde {origin}.", 500)
        });

        await QueueNotificationsForCurrentStageAsync(order, userId, cancellationToken);
    }

    private async Task QueueNotificationsForCurrentStageAsync(DeliveryOrder order, string actorUserId, CancellationToken cancellationToken)
    {
        var stage = WorkflowDefinitions.GetStage(order.Status);

        if (stage is null)
        {
            return;
        }

        string? onlyUser = null;

        if (stage.Department != Security.AppRoles.Driver)
        {
            onlyUser = await assignment.AssignAsync(order, stage, DateTime.UtcNow, cancellationToken);
        }
        else
        {
            onlyUser = await db.LoadOrders
                .Where(item => item.OrderId == order.Id && LoadLifecycleService.ActiveStatuses.Contains(item.Load.Status))
                .OrderByDescending(item => item.LoadId)
                .Select(item => item.Load.DriverUserId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        await notifications.QueueStageNotificationsAsync(order, stage, onlyUser, actorUserId, cancellationToken);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
