using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Workflow;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Notifications;

public sealed record NotificationDto(
    long Id,
    string Title,
    string Message,
    string? Link,
    string Module,
    string EntityType,
    int EntityId,
    string? Department,
    string DepartmentLabel,
    bool IsRead,
    bool IsCompleted,
    DateTime CreatedAtUtc);

public sealed record NotificationListResponse(IReadOnlyList<NotificationDto> Items, int UnreadCount);

public interface INotificationService
{
    /// <summary>
    /// Encola un aviso para cada usuario activo del departamento dueño de la etapa
    /// (o solo para <paramref name="onlyUserId"/>). Se persiste con el siguiente SaveChanges.
    /// </summary>
    Task QueueStageNotificationsAsync(
        DeliveryOrder order,
        WorkflowStage stage,
        string? onlyUserId,
        string? actorUserId,
        CancellationToken cancellationToken);

    /// <summary>Avisa a Logística que una unidad terminó sus entregas y debe registrarse su retorno.</summary>
    Task QueueLoadReturnNotificationAsync(Load load, string? actorUserId, CancellationToken cancellationToken);

    /// <summary>Marca como completados los avisos abiertos de una entidad (la tarea ya avanzó).</summary>
    Task CompleteOpenForEntityAsync(string entityType, int entityId, CancellationToken cancellationToken);

    /// <summary>Envía por SignalR los avisos ya persistidos. Llamar después del commit.</summary>
    Task PublishPendingAsync(CancellationToken cancellationToken);

    Task<NotificationListResponse> GetForUserAsync(string userId, bool unreadOnly, int take, CancellationToken cancellationToken);
    Task MarkReadAsync(string userId, long notificationId, CancellationToken cancellationToken);
    Task<int> MarkAllReadAsync(string userId, CancellationToken cancellationToken);

    /// <summary>El usuario abrió la entidad (p. ej. el pedido): sus avisos de esa entidad salen de la bandeja.</summary>
    Task<int> DismissForEntityAsync(string userId, string entityType, int entityId, CancellationToken cancellationToken);
}

public sealed class NotificationService(
    AppDbContext db,
    IHubContext<NotificationsHub> hub,
    ILogger<NotificationService> logger) : INotificationService
{
    public const string OrderEntity = "DeliveryOrder";
    public const string LoadEntity = "Load";

    private readonly List<WorkflowNotification> _pending = [];

    public async Task QueueStageNotificationsAsync(
        DeliveryOrder order,
        WorkflowStage stage,
        string? onlyUserId,
        string? actorUserId,
        CancellationToken cancellationToken)
    {
        List<string> recipients = onlyUserId is not null
            ? [onlyUserId]
            : await db.AuthUsers.AsNoTracking()
                .Where(user => user.IsActive && user.Role == stage.Department &&
                               (order.SalesWarehouseId == null || user.WarehouseId == order.SalesWarehouseId))
                .Select(user => user.Id)
                .ToListAsync(cancellationToken);

        var folio = string.IsNullOrWhiteSpace(order.ExternalFolio) ? $"#{order.Id}" : $"#{order.Id} · {order.ExternalFolio}";

        foreach (var recipient in recipients.Where(id => id != actorUserId).Distinct())
        {
            var notification = new WorkflowNotification
            {
                RecipientUserId = recipient,
                Module = "Orders",
                EntityType = OrderEntity,
                EntityId = order.Id,
                Department = stage.Department,
                Title = $"Te toca: {stage.TaskTitle}",
                Message = $"Pedido {folio} de {Truncate(order.Customer, 120)} está esperando a {WorkflowDefinitions.DepartmentLabel(stage.Department)}.",
                Link = $"/orders/{order.Id}",
                CreatedAtUtc = DateTime.UtcNow
            };

            db.Notifications.Add(notification);
            _pending.Add(notification);
        }
    }

    public async Task QueueLoadReturnNotificationAsync(Load load, string? actorUserId, CancellationToken cancellationToken)
    {
        var recipients = await db.AuthUsers.AsNoTracking()
            .Where(user => user.IsActive && user.Role == Security.AppRoles.Logistics)
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);

        var destination = load.ReturnWarehouseId is null
            ? null
            : await db.Warehouses.AsNoTracking()
                .Where(item => item.Id == load.ReturnWarehouseId)
                .Select(item => item.Name)
                .FirstOrDefaultAsync(cancellationToken);

        foreach (var recipient in recipients.Where(id => id != actorUserId))
        {
            var notification = new WorkflowNotification
            {
                RecipientUserId = recipient,
                Module = "Loads",
                EntityType = LoadEntity,
                EntityId = load.Id,
                Department = Security.AppRoles.Logistics,
                Title = "Te toca: registrar retorno de unidad",
                Message = $"La carga #{load.Id} terminó sus entregas. Registra la llegada de la unidad a {destination ?? "su sucursal o almacén"}.",
                Link = $"/orders?load={load.Id}",
                CreatedAtUtc = DateTime.UtcNow
            };

            db.Notifications.Add(notification);
            _pending.Add(notification);
        }
    }

    public async Task CompleteOpenForEntityAsync(string entityType, int entityId, CancellationToken cancellationToken)
    {
        var open = await db.Notifications
            .Where(item => item.EntityType == entityType && item.EntityId == entityId && !item.IsCompleted)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var item in open)
        {
            item.IsCompleted = true;
            item.CompletedAtUtc = now;
        }
    }

    public async Task PublishPendingAsync(CancellationToken cancellationToken)
    {
        if (_pending.Count == 0)
        {
            return;
        }

        var batch = _pending.Where(item => item.Id > 0).ToList();
        _pending.Clear();

        foreach (var notification in batch)
        {
            try
            {
                await hub.Clients.User(notification.RecipientUserId)
                    .SendAsync(NotificationsHub.NotificationEvent, ToDto(notification), cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // El aviso ya está persistido: el usuario lo verá al recargar la campanita.
                logger.LogWarning(exception, "No se pudo enviar en tiempo real la notificación {NotificationId}", notification.Id);
            }
        }
    }

    public async Task<NotificationListResponse> GetForUserAsync(
        string userId,
        bool unreadOnly,
        int take,
        CancellationToken cancellationToken)
    {
        take = Math.Clamp(take, 1, 100);

        // Bandeja activa: una notificación abierta, leída o atendida por el usuario sale de la lista.
        // La fila se conserva (IsRead + ReadAtUtc) como bitácora de auditoría; nunca vuelve a mostrarse.
        // `unreadOnly` se mantiene por compatibilidad del contrato: la bandeja ya es solo de pendientes.
        _ = unreadOnly;
        var query = db.Notifications.AsNoTracking().Where(item => item.RecipientUserId == userId && !item.IsRead);

        var items = await query
            .OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

        var unread = await db.Notifications
            .CountAsync(item => item.RecipientUserId == userId && !item.IsRead, cancellationToken);

        return new NotificationListResponse(items.Select(ToDto).ToList(), unread);
    }

    public async Task MarkReadAsync(string userId, long notificationId, CancellationToken cancellationToken)
    {
        var notification = await db.Notifications
            .FirstOrDefaultAsync(item => item.Id == notificationId && item.RecipientUserId == userId, cancellationToken)
            ?? throw new NotFoundException("La notificación no existe.", "notification.not_found");

        if (notification.IsRead)
        {
            return;
        }

        notification.IsRead = true;
        notification.ReadAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<int> MarkAllReadAsync(string userId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        return db.Notifications
            .Where(item => item.RecipientUserId == userId && !item.IsRead)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.IsRead, true)
                .SetProperty(item => item.ReadAtUtc, now), cancellationToken);
    }

    public async Task<int> DismissForEntityAsync(string userId, string entityType, int entityId, CancellationToken cancellationToken)
    {
        // Pocas filas por entidad y usuario: se actualizan con seguimiento (misma semántica que MarkReadAsync).
        var open = await db.Notifications
            .Where(item => item.RecipientUserId == userId && item.EntityType == entityType && item.EntityId == entityId && !item.IsRead)
            .ToListAsync(cancellationToken);

        if (open.Count == 0)
        {
            return 0;
        }

        var now = DateTime.UtcNow;
        foreach (var item in open)
        {
            item.IsRead = true;
            item.ReadAtUtc = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        return open.Count;
    }

    private static NotificationDto ToDto(WorkflowNotification item) => new(
        item.Id,
        item.Title,
        item.Message,
        item.Link,
        item.Module,
        item.EntityType,
        item.EntityId,
        item.Department,
        WorkflowDefinitions.DepartmentLabel(item.Department),
        item.IsRead,
        item.IsCompleted,
        item.CreatedAtUtc);

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max] + "…";
}
