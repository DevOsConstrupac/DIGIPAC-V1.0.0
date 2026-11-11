using LOGAPI_CON.Data;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Services;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Workflow;

/// <summary>
/// Único punto donde cambia el estatus de un pedido. Garantiza en cada transición:
/// historial de auditoría, reinicio de responsable/antigüedad de la tarea, efectos sobre la
/// carga y la unidad, efectos sobre el inventario reservado (salida al entregar, liberación al
/// cancelar), cierre de avisos previos y aviso al departamento que recibe la tarea.
/// No llama a SaveChanges: el llamador confirma todo en una sola transacción y después
/// ejecuta <see cref="INotificationService.PublishPendingAsync"/>.
/// </summary>
public sealed class OrderTransitionService(
    AppDbContext db,
    LoadLifecycleService loads,
    INotificationService notifications,
    SalesReservationService reservations,
    TaskAssignmentService assignment)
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

        // Inventario: la reserva se libera al cancelar y sale físicamente al entregar.
        // Ambas operaciones son idempotentes (solo actúan sobre lo que siga reservado).
        if (path.Contains(OrderStatus.Cancelled))
        {
            await reservations.ReleaseForOrderAsync(order.Id, userId, $"Pedido cancelado: {normalizedReason}", cancellationToken);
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

    /// <summary>
    /// Registra el alta del pedido (requiere que ya tenga Id) y avisa a Ventas que debe validarlo.
    /// </summary>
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
            // Pool inteligente: se asigna al usuario del departamento con menos tareas activas en la sucursal del pedido.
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
