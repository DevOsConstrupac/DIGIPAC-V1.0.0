namespace Digipac.Models;

public static class TelemetrySources
{
    public const string Device = "Device";

    public const string DriverApp = "DriverApp";
}

public sealed class VehiclePosition
{
    public long Id { get; set; }
    public int VehicleId { get; set; }

    public int? LoadId { get; set; }

    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal? SpeedKmh { get; set; }
    public decimal? HeadingDegrees { get; set; }
    public decimal? AccuracyMeters { get; set; }
    public string Source { get; set; } = TelemetrySources.Device;
    public string? DeviceId { get; set; }

    public DateTime RecordedAtUtc { get; set; }

    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
}
