namespace Digipac.DTOs;

public static class HealthLevels
{
    public const string Healthy = "Healthy";
    public const string Degraded = "Degraded";
    public const string Unhealthy = "Unhealthy";
}

public static class GpsHealthStatuses
{
    public const string Online = "Online";

    public const string Stale = "Stale";

    public const string Offline = "Offline";

    public const string NoData = "NoData";

    public const string NoDevice = "NoDevice";
}

public sealed record SystemHealthResponse(
    string Status,
    DateTime CheckedAtUtc,
    string Environment,
    DatabaseHealth Database,
    SignalRHealth SignalR,
    GoogleMapsHealth GoogleMaps,
    GpsFleetHealth Gps);

public sealed record DatabaseHealth(string Status, bool CanConnect, long LatencyMs, int? PendingMigrations, string Message);

public sealed record SignalRHealth(
    string Status,
    string HubPath,
    int ActiveConnections,
    int ConnectedUsers,
    IReadOnlyDictionary<string, int> ByRole,
    long TotalConnected,
    long TotalDisconnected,
    long AbnormalDisconnects,
    DateTime TrackingSinceUtc);

public sealed record GoogleMapsHealth(
    string Status,
    bool ServerKeyConfigured,
    bool Reachable,
    long? LatencyMs,
    DateTime ProbedAtUtc,
    string Message);

public sealed record GpsFleetHealth(
    string Status,
    int StaleAfterMinutes,
    int TotalUnits,
    int Online,
    int Stale,
    int Offline,
    int NoData,
    int NoDevice,
    int ReadingsLastHour,
    IReadOnlyList<GpsUnitHealth> Units);

public sealed record GpsUnitHealth(
    int VehicleId,
    string Name,
    string LicensePlate,
    string? GpsDeviceId,
    int? CurrentLoadId,
    string Status,
    DateTime? LastRecordedAtUtc,
    DateTime? LastReceivedAtUtc,
    double? MinutesSinceLastReading,
    double? IngestDelaySeconds,
    string? LastSource,
    decimal? LastSpeedKmh,
    decimal? Latitude,
    decimal? Longitude,
    int ReadingsLast24h);
