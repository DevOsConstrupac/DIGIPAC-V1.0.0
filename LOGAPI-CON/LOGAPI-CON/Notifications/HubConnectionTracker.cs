using System.Collections.Concurrent;

namespace LOGAPI_CON.Notifications;

/// <summary>
/// Conexiones SignalR abiertas en esta instancia de la API (para el panel de diagnóstico de IT).
/// Vive en memoria: con varias instancias detrás de un balanceador cada una reporta las suyas.
/// </summary>
public sealed class HubConnectionTracker(TimeProvider time)
{
    private readonly ConcurrentDictionary<string, HubConnectionInfo> _connections = new(StringComparer.Ordinal);
    private long _totalConnected;
    private long _totalDisconnected;
    private long _abnormalDisconnects;

    public DateTime StartedAtUtc { get; } = time.GetUtcNow().UtcDateTime;

    public void Connected(string connectionId, string? userId, string? role)
    {
        _connections[connectionId] = new HubConnectionInfo(connectionId, userId, role, time.GetUtcNow().UtcDateTime);
        Interlocked.Increment(ref _totalConnected);
    }

    /// <param name="abnormal">La conexión terminó por error (no por cierre del cliente).</param>
    public void Disconnected(string connectionId, bool abnormal)
    {
        _connections.TryRemove(connectionId, out _);
        Interlocked.Increment(ref _totalDisconnected);
        if (abnormal)
        {
            Interlocked.Increment(ref _abnormalDisconnects);
        }
    }

    public HubConnectionSnapshot Snapshot()
    {
        var current = _connections.Values.ToList();
        return new HubConnectionSnapshot(
            current.Count,
            current.Select(item => item.UserId).Where(id => id is not null).Distinct().Count(),
            current
                .GroupBy(item => string.IsNullOrWhiteSpace(item.Role) ? "Sin rol" : item.Role!)
                .ToDictionary(group => group.Key, group => group.Count()),
            Interlocked.Read(ref _totalConnected),
            Interlocked.Read(ref _totalDisconnected),
            Interlocked.Read(ref _abnormalDisconnects),
            StartedAtUtc);
    }
}

public sealed record HubConnectionInfo(string ConnectionId, string? UserId, string? Role, DateTime ConnectedAtUtc);

public sealed record HubConnectionSnapshot(
    int ActiveConnections,
    int ConnectedUsers,
    IReadOnlyDictionary<string, int> ByRole,
    long TotalConnected,
    long TotalDisconnected,
    long AbnormalDisconnects,
    DateTime TrackingSinceUtc);
