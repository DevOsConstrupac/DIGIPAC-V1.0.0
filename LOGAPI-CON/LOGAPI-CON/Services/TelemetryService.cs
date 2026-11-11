using System.Security.Cryptography;
using System.Text;
using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using LOGAPI_CON.Workflow;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Telemetría GPS de las unidades. Preparada para dos fuentes:
/// <list type="bullet">
/// <item>Equipo GPS instalado: se autentica con la llave <c>Telemetry:DeviceApiKey</c> (encabezado
/// <c>X-Telemetry-Key</c>) y se identifica por <see cref="Vehicle.GpsDeviceId"/>.</item>
/// <item>Teléfono del chofer (respaldo): usuario autenticado; solo puede reportar la unidad de su carga activa.</item>
/// </list>
/// Cada lote se guarda como bitácora y la última posición de cada unidad se difunde por SignalR
/// (evento <see cref="NotificationsHub.VehiclePositionEvent"/>) a planeación y al chofer de la carga.
/// </summary>
public sealed class TelemetryService(
    AppDbContext db,
    ICurrentUser currentUser,
    IHubContext<NotificationsHub> hub,
    IConfiguration configuration,
    IBusinessClock clock,
    ILogger<TelemetryService> logger)
{
    public const string DeviceKeyHeader = "X-Telemetry-Key";

    private static readonly string[] TrackingRoles =
        [AppRoles.Administrator, AppRoles.Owner, AppRoles.IT, AppRoles.Logistics, AppRoles.Supervisor];

    private static readonly TimeSpan MaxFutureSkew = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan MaxBacklog = TimeSpan.FromDays(7);

    private string? DeviceApiKey => configuration["Telemetry:DeviceApiKey"]?.Trim() is { Length: > 0 } key ? key : null;

    public int StaleAfterMinutes => Math.Clamp(configuration.GetValue("Telemetry:StaleAfterMinutes", 10), 1, 1440);

    public bool IsValidDeviceKey(string? presented)
    {
        if (DeviceApiKey is not { } expected || string.IsNullOrEmpty(presented))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(presented));
    }

    public async Task<TelemetryIngestResult> IngestAsync(VehiclePositionBatch batch, bool deviceMode, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var errors = new List<string>();
        var accepted = new List<VehiclePosition>();

        Dictionary<string, Vehicle> byDevice = [];
        Dictionary<int, Vehicle> byId = [];

        if (deviceMode)
        {
            var deviceIds = batch.Readings.Select(item => item.DeviceId?.Trim()).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
            byDevice = await db.Vehicles.AsNoTracking()
                .Where(vehicle => vehicle.GpsDeviceId != null && deviceIds.Contains(vehicle.GpsDeviceId))
                .ToDictionaryAsync(vehicle => vehicle.GpsDeviceId!, StringComparer.OrdinalIgnoreCase, cancellationToken);
        }
        else
        {
            EnsureUserCanReport();
            var vehicleIds = batch.Readings.Where(item => item.VehicleId is not null).Select(item => item.VehicleId!.Value).Distinct().ToList();
            byId = await db.Vehicles.AsNoTracking().Where(vehicle => vehicleIds.Contains(vehicle.Id))
                .ToDictionaryAsync(vehicle => vehicle.Id, cancellationToken);
        }

        var driverVehicles = deviceMode || !IsDriverOnly() ? null : await DriverVehicleIdsAsync(cancellationToken);

        for (var index = 0; index < batch.Readings.Count; index++)
        {
            var reading = batch.Readings[index];
            Vehicle? vehicle;

            if (deviceMode)
            {
                vehicle = reading.DeviceId is { } deviceId && byDevice.TryGetValue(deviceId.Trim(), out var found) ? found : null;
                if (vehicle is null) { errors.Add($"Lectura {index + 1}: el equipo '{reading.DeviceId}' no está asignado a ninguna unidad."); continue; }
            }
            else
            {
                vehicle = reading.VehicleId is { } vehicleId && byId.TryGetValue(vehicleId, out var found) ? found : null;
                if (vehicle is null) { errors.Add($"Lectura {index + 1}: indica una unidad existente (vehicleId)."); continue; }
                if (driverVehicles is not null && !driverVehicles.Contains(vehicle.Id))
                {
                    errors.Add($"Lectura {index + 1}: la unidad {vehicle.Name} no pertenece a tu carga activa.");
                    continue;
                }
            }

            var recordedAt = reading.RecordedAtUtc is { } at ? DateTime.SpecifyKind(at.ToUniversalTime(), DateTimeKind.Utc) : now;

            if (recordedAt > now + MaxFutureSkew || recordedAt < now - MaxBacklog)
            {
                errors.Add($"Lectura {index + 1}: la hora {recordedAt:O} está fuera del rango aceptado.");
                continue;
            }

            accepted.Add(new VehiclePosition
            {
                VehicleId = vehicle.Id,
                LoadId = vehicle.CurrentLoadId,
                Latitude = Math.Round(reading.Latitude, 6),
                Longitude = Math.Round(reading.Longitude, 6),
                SpeedKmh = reading.SpeedKmh,
                HeadingDegrees = reading.HeadingDegrees,
                AccuracyMeters = reading.AccuracyMeters,
                Source = deviceMode ? TelemetrySources.Device : TelemetrySources.DriverApp,
                DeviceId = deviceMode ? reading.DeviceId?.Trim() : null,
                RecordedAtUtc = recordedAt,
                ReceivedAtUtc = now
            });
        }

        if (accepted.Count > 0)
        {
            db.VehiclePositions.AddRange(accepted);
            await db.SaveChangesAsync(cancellationToken);
            await BroadcastLatestAsync(accepted, byDevice.Values.Concat(byId.Values), cancellationToken);
        }

        return new TelemetryIngestResult(accepted.Count, batch.Readings.Count - accepted.Count, errors.Take(50).ToList());
    }

    /// <summary>Última posición de cada unidad visible para el usuario (chofer: solo la de su carga).</summary>
    public async Task<IReadOnlyList<VehiclePositionResponse>> GetLatestAsync(int sinceHours, CancellationToken cancellationToken)
    {
        var since = clock.UtcNow.AddHours(-Math.Clamp(sinceHours, 1, 168));
        var query = db.VehiclePositions.AsNoTracking().Where(item => item.RecordedAtUtc >= since);

        if (IsDriverOnly())
        {
            var vehicleIds = await DriverVehicleIdsAsync(cancellationToken);
            query = query.Where(item => vehicleIds.Contains(item.VehicleId));
        }

        var latestIds = await query
            .GroupBy(item => item.VehicleId)
            .Select(group => group.Max(item => item.Id))
            .ToListAsync(cancellationToken);

        var positions = await db.VehiclePositions.AsNoTracking()
            .Where(item => latestIds.Contains(item.Id))
            .Join(db.Vehicles, position => position.VehicleId, vehicle => vehicle.Id, (position, vehicle) => new { position, vehicle.Name, vehicle.LicensePlate })
            .ToListAsync(cancellationToken);

        return positions
            .Select(row => ToResponse(row.position, row.Name, row.LicensePlate))
            .OrderBy(item => item.VehicleName)
            .ToList();
    }

    public async Task<IReadOnlyList<VehiclePositionResponse>> GetTrackAsync(int vehicleId, int hours, CancellationToken cancellationToken)
    {
        var vehicle = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(item => item.Id == vehicleId, cancellationToken)
            ?? throw new NotFoundException("No se encontró el vehículo.", "vehicle.not_found");

        if (IsDriverOnly() && !(await DriverVehicleIdsAsync(cancellationToken)).Contains(vehicleId))
        {
            throw new ForbiddenException("Solo puedes consultar el recorrido de la unidad de tu carga.", "telemetry.not_your_vehicle");
        }

        var since = clock.UtcNow.AddHours(-Math.Clamp(hours, 1, 72));

        var track = await db.VehiclePositions.AsNoTracking()
            .Where(item => item.VehicleId == vehicleId && item.RecordedAtUtc >= since)
            .OrderBy(item => item.RecordedAtUtc)
            .Take(5000)
            .ToListAsync(cancellationToken);

        return track.Select(item => ToResponse(item, vehicle.Name, vehicle.LicensePlate)).ToList();
    }

    public async Task<TelemetryStatusResponse> GetStatusAsync(CancellationToken cancellationToken)
    {
        var withDevice = await db.Vehicles.CountAsync(item => item.GpsDeviceId != null, cancellationToken);
        var active = await db.Vehicles.CountAsync(item => item.IsActive, cancellationToken);
        var last = await db.VehiclePositions.MaxAsync(item => (DateTime?)item.RecordedAtUtc, cancellationToken);

        return new TelemetryStatusResponse(DeviceApiKey is not null, withDevice, active, last, StaleAfterMinutes);
    }

    private VehiclePositionResponse ToResponse(VehiclePosition item, string vehicleName, string licensePlate) => new(
        item.VehicleId, vehicleName, licensePlate, item.LoadId, item.Latitude, item.Longitude, item.SpeedKmh,
        item.HeadingDegrees, item.AccuracyMeters, item.Source, item.RecordedAtUtc,
        clock.UtcNow - item.RecordedAtUtc > TimeSpan.FromMinutes(StaleAfterMinutes));

    private async Task BroadcastLatestAsync(IEnumerable<VehiclePosition> accepted, IEnumerable<Vehicle> vehicles, CancellationToken cancellationToken)
    {
        var lookup = vehicles.GroupBy(item => item.Id).ToDictionary(group => group.Key, group => group.First());
        var latest = accepted.GroupBy(item => item.VehicleId).Select(group => group.OrderByDescending(item => item.RecordedAtUtc).First());
        var groups = TrackingRoles.Select(NotificationsHub.RoleGroup).ToList();

        foreach (var position in latest)
        {
            if (!lookup.TryGetValue(position.VehicleId, out var vehicle))
            {
                continue;
            }

            var dto = ToResponse(position, vehicle.Name, vehicle.LicensePlate);

            try
            {
                await hub.Clients.Groups(groups).SendAsync(NotificationsHub.VehiclePositionEvent, dto, cancellationToken);

                var driverId = position.LoadId is { } loadId
                    ? await db.Loads.AsNoTracking().Where(load => load.Id == loadId).Select(load => load.DriverUserId).FirstOrDefaultAsync(cancellationToken)
                    : null;

                if (!string.IsNullOrEmpty(driverId))
                {
                    await hub.Clients.User(driverId).SendAsync(NotificationsHub.VehiclePositionEvent, dto, cancellationToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // La lectura ya quedó guardada: el mapa la verá en su próxima consulta.
                logger.LogWarning(exception, "No se pudo difundir la posición de la unidad {VehicleId}", position.VehicleId);
            }
        }
    }

    private bool IsDriverOnly() => currentUser.IsInRole(AppRoles.Driver) && !WorkflowDefinitions.IsSupervisory(currentUser.Role);

    private void EnsureUserCanReport()
    {
        if (!currentUser.IsAuthenticated || !(currentUser.IsInRole(AppRoles.Driver) || currentUser.IsInAnyRole(TrackingRoles)))
        {
            throw new ForbiddenException("Tu rol no puede reportar posiciones de unidades.", "telemetry.forbidden");
        }
    }

    /// <summary>Unidades de las cargas activas del chofer (o sin chofer asignado).</summary>
    private Task<List<int>> DriverVehicleIdsAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        return db.Loads.AsNoTracking()
            .Where(load => LoadLifecycleService.ActiveStatuses.Contains(load.Status) &&
                           (load.DriverUserId == null || load.DriverUserId == userId))
            .Select(load => load.VehicleId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
