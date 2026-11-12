namespace Digipac.Models;

public enum LoadStatus
{
    Planned = 1,
    ReadyToLoad = 2,
    Loaded = 3,
    InTransit = 4,
    Finished = 5,
    Returned = 6,
    Cancelled = 7
}

public sealed class Load
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public DateTime RouteDate { get; set; }
    public LoadStatus Status { get; set; } = LoadStatus.Planned;
    public decimal TotalWeight { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string CreatedByUserId { get; set; } = string.Empty;
    public List<LoadOrder> Orders { get; set; } = [];

    public int? OriginWarehouseId { get; set; }

    public int? ReturnWarehouseId { get; set; }

    public int? ActualReturnWarehouseId { get; set; }

    public string? DriverUserId { get; set; }

    public DateTime? DispatchedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public string? ReturnLocation { get; set; }
    public decimal? ReturnLatitude { get; set; }
    public decimal? ReturnLongitude { get; set; }
    public DateTime? ReturnedAtUtc { get; set; }
    public string? ReturnedByUserId { get; set; }
    public string? PlannedPolyline { get; set; }
    public string RouteMode { get; set; } = "Manual";
}
