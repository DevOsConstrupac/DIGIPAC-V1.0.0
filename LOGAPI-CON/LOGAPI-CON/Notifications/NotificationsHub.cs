using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LOGAPI_CON.Notifications;

/// <summary>
/// Canal en tiempo real de notificaciones. Cada conexión queda en el grupo de su rol
/// (departamento); los avisos personales se envían con <c>Clients.User(id)</c>.
/// </summary>
[Authorize]
public sealed class NotificationsHub(HubConnectionTracker tracker, LOGAPI_CON.Services.IErrorLogWriter? errorLog = null) : Hub
{
    public const string Path = "/hubs/notifications";
    public const string NotificationEvent = "notification";
    public const string UnreadCountEvent = "unreadCount";

    /// <summary>Posición GPS de una unidad (ver TelemetryService).</summary>
    public const string VehiclePositionEvent = "vehiclePosition";

    public static string RoleGroup(string role) => $"role:{role.ToLowerInvariant()}";

    public override async Task OnConnectedAsync()
    {
        var role = Context.User?.FindFirstValue(ClaimTypes.Role);

        if (!string.IsNullOrWhiteSpace(role))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, RoleGroup(role));
        }

        tracker.Connected(Context.ConnectionId, Context.UserIdentifier, role);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        tracker.Disconnected(Context.ConnectionId, abnormal: exception is not null);

        // Desconexión anormal (no un cierre normal de pestaña): queda en la bitácora técnica.
        if (exception is not null && errorLog is not null)
        {
            await errorLog.WriteAsync(new LOGAPI_CON.Services.ErrorLogInput(
                LOGAPI_CON.Services.ErrorSources.Realtime, $"SignalR {Path}", exception.Message, exception.GetType().FullName,
                exception.ToString(), Context.ConnectionId, LOGAPI_CON.Services.ErrorLogService.ApiVersion,
                Context.UserIdentifier, Context.User?.Identity?.Name, null, null, null));
        }

        await base.OnDisconnectedAsync(exception);
    }
}
