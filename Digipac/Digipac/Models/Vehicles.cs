namespace Digipac.Models;

public sealed class Vehicle
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Capacity { get; set; }

    public string Brand { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string LicensePlate { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int? WarehouseId { get; set; }

    public bool IsAvailable { get; set; } = true;

    public string? AvailabilityReason { get; set; }

    public int? CurrentLoadId { get; set; }

    public DateTime? UnavailableSinceUtc { get; set; }

    public string? GpsDeviceId { get; set; }

    public byte[] RowVersion { get; set; } = [];

}
