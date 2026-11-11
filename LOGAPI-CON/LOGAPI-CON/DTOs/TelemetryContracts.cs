using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

/// <summary>Una lectura enviada por un equipo GPS o por la app del chofer.</summary>
public sealed class VehiclePositionReading
{
    /// <summary>Equipo GPS (modo dispositivo). Se resuelve contra Vehicle.GpsDeviceId.</summary>
    [StringLength(100)]
    public string? DeviceId { get; set; }

    /// <summary>Unidad (modo usuario autenticado, p. ej. el teléfono del chofer).</summary>
    [Range(1, int.MaxValue)]
    public int? VehicleId { get; set; }

    [Range(-90, 90)]
    public decimal Latitude { get; set; }

    [Range(-180, 180)]
    public decimal Longitude { get; set; }

    [Range(0, 300)]
    public decimal? SpeedKmh { get; set; }

    [Range(0, 360)]
    public decimal? HeadingDegrees { get; set; }

    [Range(0, 100000)]
    public decimal? AccuracyMeters { get; set; }

    /// <summary>Momento de la lectura (UTC). Si se omite se usa la hora de recepción.</summary>
    public DateTime? RecordedAtUtc { get; set; }
}

public sealed class VehiclePositionBatch
{
    [Required, MinLength(1), MaxLength(500, ErrorMessage = "Envía como máximo 500 lecturas por lote.")]
    public List<VehiclePositionReading> Readings { get; set; } = [];
}

public sealed record TelemetryIngestResult(int Accepted, int Rejected, IReadOnlyList<string> Errors);

/// <summary>
/// Última posición conocida de una unidad (lo que muestra el mapa de seguimiento).
/// <c>IsStale</c>: sin lecturas en más de <see cref="TelemetryStatusResponse.StaleAfterMinutes"/> minutos.
/// </summary>
public sealed record VehiclePositionResponse(
    int VehicleId,
    string VehicleName,
    string LicensePlate,
    int? LoadId,
    decimal Latitude,
    decimal Longitude,
    decimal? SpeedKmh,
    decimal? HeadingDegrees,
    decimal? AccuracyMeters,
    string Source,
    DateTime RecordedAtUtc,
    bool IsStale);

/// <summary>Estado de la integración GPS (para que la UI muestre el espacio reservado mientras no hay equipos).</summary>
public sealed record TelemetryStatusResponse(
    bool DeviceIngestionConfigured,
    int VehiclesWithDevice,
    int ActiveVehicles,
    DateTime? LastReadingAtUtc,
    int StaleAfterMinutes);
