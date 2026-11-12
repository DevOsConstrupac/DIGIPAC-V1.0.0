using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class VehiclePositionReading
{
    [StringLength(100)]
    public string? DeviceId { get; set; }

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

    public DateTime? RecordedAtUtc { get; set; }
}

public sealed class VehiclePositionBatch
{
    [Required, MinLength(1), MaxLength(500, ErrorMessage = "Envía como máximo 500 lecturas por lote.")]
    public List<VehiclePositionReading> Readings { get; set; } = [];
}

public sealed record TelemetryIngestResult(int Accepted, int Rejected, IReadOnlyList<string> Errors);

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

public sealed record TelemetryStatusResponse(
    bool DeviceIngestionConfigured,
    int VehiclesWithDevice,
    int ActiveVehicles,
    DateTime? LastReadingAtUtc,
    int StaleAfterMinutes);
