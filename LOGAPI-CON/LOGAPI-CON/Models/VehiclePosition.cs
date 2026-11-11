namespace LOGAPI_CON.Models;

/// <summary>Origen de una lectura de posición.</summary>
public static class TelemetrySources
{
    /// <summary>Equipo GPS instalado en la unidad (se identifica por <see cref="Vehicle.GpsDeviceId"/>).</summary>
    public const string Device = "Device";

    /// <summary>Teléfono del chofer (respaldo mientras no haya equipo instalado).</summary>
    public const string DriverApp = "DriverApp";
}

/// <summary>Lectura de telemetría GPS de una unidad (bitácora inmutable).</summary>
public sealed class VehiclePosition
{
    public long Id { get; set; }
    public int VehicleId { get; set; }

    /// <summary>Carga activa de la unidad al momento de la lectura (si tenía).</summary>
    public int? LoadId { get; set; }

    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal? SpeedKmh { get; set; }
    public decimal? HeadingDegrees { get; set; }
    public decimal? AccuracyMeters { get; set; }
    public string Source { get; set; } = TelemetrySources.Device;
    public string? DeviceId { get; set; }

    /// <summary>Momento en que el equipo tomó la lectura.</summary>
    public DateTime RecordedAtUtc { get; set; }

    /// <summary>Momento en que la API la recibió.</summary>
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
}
