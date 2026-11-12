using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Digipac.Notifications;

[Authorize]
public sealed class NotificationsHub(HubConnectionTracker tracker, Digipac.Services.IErrorLogWriter? errorLog = null) : Hub
{
    public const string Path = "/hubs/notifications";
    public const string NotificationEvent = "notification";
    public const string UnreadCountEvent = "unreadCount";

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

        if (exception is not null && errorLog is not null)
        {
            await errorLog.WriteAsync(new Digipac.Services.ErrorLogInput(
                Digipac.Services.ErrorSources.Realtime, $"SignalR {Path}", exception.Message, exception.GetType().FullName,
                exception.ToString(), Context.ConnectionId, Digipac.Services.ErrorLogService.ApiVersion,
                Context.UserIdentifier, Context.User?.Identity?.Name, null, null, null));
        }

        await base.OnDisconnectedAsync(exception);
    }
}
