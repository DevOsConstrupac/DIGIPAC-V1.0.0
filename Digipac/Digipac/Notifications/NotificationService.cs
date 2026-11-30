using Digipac.Data;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Workflow;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Notifications;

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
    Task QueueStageNotificationsAsync(
        DeliveryOrder order,
        WorkflowStage stage,
        string? onlyUserId,
        string? actorUserId,
        CancellationToken cancellationToken);

    Task QueueLoadReturnNotificationAsync(Load load, string? actorUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Avisa a los usuarios activos de un almacén (o de la sucursal cuyo almacén principal es ese) con alguno de los roles
    /// indicados. Se guarda con el SaveChanges del llamador; llamar <see cref="PublishPendingAsync"/> después del commit.
    /// </summary>
    Task QueueWarehouseNotificationAsync(
        int warehouseId, IReadOnlyCollection<string> roles, string module, string entityType, int entityId,
        string title, string message, string? link, string? actorUserId, CancellationToken cancellationToken);

    /// <summary>Aviso directo a un usuario (p. ej. el encargado de un departamento). Se guarda con el SaveChanges del llamador.</summary>
    Task QueueUserNotificationAsync(
        string recipientUserId, string module, string entityType, int entityId, string title, string message, string? link,
        string? department, CancellationToken cancellationToken);

    Task CompleteOpenForEntityAsync(string entityType, int entityId, CancellationToken cancellationToken);

    /// <summary>Llamar después del commit.</summary>
    Task PublishPendingAsync(CancellationToken cancellationToken);

    Task<NotificationListResponse> GetForUserAsync(string userId, bool unreadOnly, int take, CancellationToken cancellationToken);
    Task MarkReadAsync(string userId, long notificationId, CancellationToken cancellationToken);
    Task<int> MarkAllReadAsync(string userId, CancellationToken cancellationToken);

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

    public async Task QueueWarehouseNotificationAsync(
        int warehouseId, IReadOnlyCollection<string> roles, string module, string entityType, int entityId,
        string title, string message, string? link, string? actorUserId, CancellationToken cancellationToken)
    {
        var branches = await db.Warehouses.AsNoTracking()
            .Where(item => item.Id == warehouseId || item.MainWarehouseId == warehouseId)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        var recipients = await db.AuthUsers.AsNoTracking()
            .Where(user => user.IsActive && user.WarehouseId != null && branches.Contains(user.WarehouseId.Value) && roles.Contains(user.Role))
            .Select(user => new { user.Id, user.Role })
            .ToListAsync(cancellationToken);

        foreach (var recipient in recipients.Where(item => item.Id != actorUserId))
        {
            var notification = new WorkflowNotification
            {
                RecipientUserId = recipient.Id,
                Module = module,
                EntityType = entityType,
                EntityId = entityId,
                Department = recipient.Role,
                Title = Truncate(title, 200),
                Message = Truncate(message, 500),
                Link = link,
                CreatedAtUtc = DateTime.UtcNow
            };

            db.Notifications.Add(notification);
            _pending.Add(notification);
        }
    }

    public Task QueueUserNotificationAsync(
        string recipientUserId, string module, string entityType, int entityId, string title, string message, string? link,
        string? department, CancellationToken cancellationToken)
    {
        var notification = new WorkflowNotification
        {
            RecipientUserId = recipientUserId,
            Module = module,
            EntityType = entityType,
            EntityId = entityId,
            Department = department,
            Title = Truncate(title, 200),
            Message = Truncate(message, 1000),
            Link = link,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Notifications.Add(notification);
        _pending.Add(notification);
        return Task.CompletedTask;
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
