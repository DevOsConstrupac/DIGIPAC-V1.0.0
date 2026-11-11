using System.Diagnostics;
using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LOGAPI_CON.Services;

/// <summary>
/// Diagnóstico para el panel de IT: base de datos, conexiones SignalR, conectividad con Google y
/// salud de cada unidad GPS (antigüedad de su última lectura en VEHICLEPOSITIONS). Solo lectura.
/// </summary>
public sealed class SystemHealthService(
    AppDbContext db,
    HubConnectionTracker hubTracker,
    IMapsService maps,
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    IConfiguration configuration,
    IBusinessClock clock,
    IHostEnvironment environment,
    ILogger<SystemHealthService> logger)
{
    public const string ProbeClientName = "health-probe";
    private const string GoogleProbeCacheKey = "health:google-probe";
    private static readonly TimeSpan GoogleProbeCacheFor = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan OfflineAfter = TimeSpan.FromHours(24);

    private int StaleAfterMinutes => Math.Clamp(configuration.GetValue("Telemetry:StaleAfterMinutes", 10), 1, 1440);

    public async Task<SystemHealthResponse> CheckAsync(CancellationToken cancellationToken)
    {
        var database = await CheckDatabaseAsync(cancellationToken);
        var signalR = CheckSignalR();
        var googleMaps = await CheckGoogleMapsAsync(cancellationToken);
        var gps = database.CanConnect
            ? await CheckGpsAsync(cancellationToken)
            : new GpsFleetHealth(HealthLevels.Unhealthy, StaleAfterMinutes, 0, 0, 0, 0, 0, 0, 0, []);

        var overall = Worst(database.Status, signalR.Status, googleMaps.Status, gps.Status);
        return new SystemHealthResponse(overall, clock.UtcNow, environment.EnvironmentName, database, signalR, googleMaps, gps);
    }

    /// <summary>Clasifica una unidad por la antigüedad de su última lectura.</summary>
    public static string ClassifyGps(DateTime? lastRecordedAtUtc, bool hasDevice, DateTime nowUtc, TimeSpan staleAfter)
    {
        if (lastRecordedAtUtc is not { } last)
        {
            return hasDevice ? GpsHealthStatuses.NoData : GpsHealthStatuses.NoDevice;
        }

        var age = nowUtc - last;
        if (age <= staleAfter) return GpsHealthStatuses.Online;
        return age <= OfflineAfter ? GpsHealthStatuses.Stale : GpsHealthStatuses.Offline;
    }

    /// <summary>
    /// Nivel de la flota: sin unidades con equipo no hay nada que vigilar (Healthy); cualquier unidad
    /// con equipo sin señal la degrada. Nunca es Unhealthy por sí sola: la operación sigue sin GPS.
    /// </summary>
    public static string FleetLevel(IReadOnlyCollection<GpsUnitHealth> units) =>
        units.Any(unit => unit.Status is GpsHealthStatuses.Stale or GpsHealthStatuses.Offline or GpsHealthStatuses.NoData)
            ? HealthLevels.Degraded
            : HealthLevels.Healthy;

    public static string Worst(params string[] levels) =>
        levels.Contains(HealthLevels.Unhealthy) ? HealthLevels.Unhealthy
        : levels.Contains(HealthLevels.Degraded) ? HealthLevels.Degraded
        : HealthLevels.Healthy;

    private async Task<DatabaseHealth> CheckDatabaseAsync(CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            var canConnect = await db.Database.CanConnectAsync(cancellationToken);
            watch.Stop();

            if (!canConnect)
            {
                return new DatabaseHealth(HealthLevels.Unhealthy, false, watch.ElapsedMilliseconds, null,
                    "No fue posible conectar con SQL Server.");
            }

            int? pending = null;
            if (db.Database.IsRelational())
            {
                pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).Count();
            }

            return pending > 0
                ? new DatabaseHealth(HealthLevels.Degraded, true, watch.ElapsedMilliseconds, pending,
                    $"Hay {pending} migración(es) pendiente(s) de aplicar.")
                : new DatabaseHealth(HealthLevels.Healthy, true, watch.ElapsedMilliseconds, pending, "Conexión correcta.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Diagnóstico: la base de datos no respondió");
            return new DatabaseHealth(HealthLevels.Unhealthy, false, watch.ElapsedMilliseconds, null,
                "La base de datos no respondió. Revisa la bitácora del servidor.");
        }
    }

    private SignalRHealth CheckSignalR()
    {
        var snapshot = hubTracker.Snapshot();
        return new SignalRHealth(
            HealthLevels.Healthy,
            NotificationsHub.Path,
            snapshot.ActiveConnections,
            snapshot.ConnectedUsers,
            snapshot.ByRole,
            snapshot.TotalConnected,
            snapshot.TotalDisconnected,
            snapshot.AbnormalDisconnects,
            snapshot.TrackingSinceUtc);
    }

    /// <summary>
    /// Alcance de red hacia Google Routes API. Se mide con una petición sin llave (no consume cuota):
    /// cualquier respuesta HTTP demuestra conectividad. El resultado se reutiliza 60 s.
    /// </summary>
    private async Task<GoogleMapsHealth> CheckGoogleMapsAsync(CancellationToken cancellationToken)
    {
        var probe = await cache.GetOrCreateAsync(GoogleProbeCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = GoogleProbeCacheFor;
            return await ProbeGoogleAsync(cancellationToken);
        });

        var (reachable, latency, probedAt, failure) = probe;
        var configured = maps.IsConfigured;

        if (!reachable)
        {
            return new GoogleMapsHealth(HealthLevels.Degraded, configured, false, latency, probedAt,
                $"El servidor no alcanza la API de Google ({failure}). La planeación usa rutas en línea recta.");
        }

        return configured
            ? new GoogleMapsHealth(HealthLevels.Healthy, true, true, latency, probedAt, "Google Routes API accesible y llave configurada.")
            : new GoogleMapsHealth(HealthLevels.Degraded, false, true, latency, probedAt,
                "Google es accesible, pero falta GoogleMaps:ApiKey en el servidor; las rutas se calculan en el navegador.");
    }

    private async Task<(bool Reachable, long? LatencyMs, DateTime ProbedAtUtc, string? Failure)> ProbeGoogleAsync(CancellationToken cancellationToken)
    {
        var url = configuration["Diagnostics:GoogleProbeUrl"] is { Length: > 0 } custom ? custom : "https://routes.googleapis.com/";
        var watch = Stopwatch.StartNew();
        try
        {
            using var client = httpClientFactory.CreateClient(ProbeClientName);
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            return (true, watch.ElapsedMilliseconds, clock.UtcNow, null);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Diagnóstico: sin conectividad con {Url}", url);
            return (false, null, clock.UtcNow, exception is TaskCanceledException ? "tiempo de espera agotado" : "error de red");
        }
    }

    private async Task<GpsFleetHealth> CheckGpsAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var staleAfter = TimeSpan.FromMinutes(StaleAfterMinutes);
        var since24h = now.AddHours(-24);
        var sinceHour = now.AddHours(-1);

        var vehicles = await db.Vehicles.AsNoTracking()
            .Where(vehicle => vehicle.IsActive)
            .OrderBy(vehicle => vehicle.Name)
            .Select(vehicle => new
            {
                vehicle.Id,
                vehicle.Name,
                vehicle.LicensePlate,
                vehicle.GpsDeviceId,
                vehicle.CurrentLoadId,
                Last = db.VehiclePositions
                    .Where(position => position.VehicleId == vehicle.Id)
                    .OrderByDescending(position => position.RecordedAtUtc)
                    .Select(position => new
                    {
                        position.RecordedAtUtc,
                        position.ReceivedAtUtc,
                        position.Source,
                        position.SpeedKmh,
                        position.Latitude,
                        position.Longitude,
                    })
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        var counts = await db.VehiclePositions.AsNoTracking()
            .Where(position => position.RecordedAtUtc >= since24h)
            .GroupBy(position => position.VehicleId)
            .Select(group => new { VehicleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.VehicleId, item => item.Count, cancellationToken);

        var readingsLastHour = await db.VehiclePositions.AsNoTracking()
            .CountAsync(position => position.RecordedAtUtc >= sinceHour, cancellationToken);

        var units = vehicles.Select(vehicle =>
        {
            var hasDevice = !string.IsNullOrWhiteSpace(vehicle.GpsDeviceId);
            var last = vehicle.Last;
            return new GpsUnitHealth(
                vehicle.Id,
                vehicle.Name,
                vehicle.LicensePlate,
                vehicle.GpsDeviceId,
                vehicle.CurrentLoadId,
                ClassifyGps(last?.RecordedAtUtc, hasDevice, now, staleAfter),
                last?.RecordedAtUtc,
                last?.ReceivedAtUtc,
                last is null ? null : Math.Round(Math.Max(0, (now - last.RecordedAtUtc).TotalMinutes), 1),
                last is null ? null : Math.Round(Math.Max(0, (last.ReceivedAtUtc - last.RecordedAtUtc).TotalSeconds), 1),
                last?.Source,
                last?.SpeedKmh,
                last?.Latitude,
                last?.Longitude,
                counts.GetValueOrDefault(vehicle.Id));
        }).ToList();

        int Count(string status) => units.Count(unit => unit.Status == status);

        return new GpsFleetHealth(
            FleetLevel(units),
            StaleAfterMinutes,
            units.Count,
            Count(GpsHealthStatuses.Online),
            Count(GpsHealthStatuses.Stale),
            Count(GpsHealthStatuses.Offline),
            Count(GpsHealthStatuses.NoData),
            Count(GpsHealthStatuses.NoDevice),
            readingsLastHour,
            units);
    }
}
