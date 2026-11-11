namespace LOGAPI_CON.DTOs;

/// <summary>Estado de salud agregado: Healthy, Degraded o Unhealthy.</summary>
public static class HealthLevels
{
    public const string Healthy = "Healthy";
    public const string Degraded = "Degraded";
    public const string Unhealthy = "Unhealthy";
}

/// <summary>Salud de una unidad GPS según la antigüedad de su última lectura.</summary>
public static class GpsHealthStatuses
{
    /// <summary>Reportó dentro del umbral (Telemetry:StaleAfterMinutes).</summary>
    public const string Online = "Online";

    /// <summary>Sin reportar más allá del umbral, pero hace menos de 24 h.</summary>
    public const string Stale = "Stale";

    /// <summary>Más de 24 h sin reportar.</summary>
    public const string Offline = "Offline";

    /// <summary>Tiene equipo GPS asignado pero nunca ha reportado.</summary>
    public const string NoData = "NoData";

    /// <summary>Sin equipo GPS asignado ni lecturas del teléfono del chofer.</summary>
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
