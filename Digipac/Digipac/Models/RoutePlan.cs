namespace Digipac.Models;

public class RoutePlan
{
    public int LoadId { get; set; }
    public int VehicleId { get; set; }
    public string VehicleName { get; set; } = string.Empty;
    public decimal VehicleCapacity { get; set; }
    public decimal TotalWeight { get; set; }
    public decimal RemainingCapacity { get; set; }
    public double Distance { get; set; }
    public double Duration { get; set; }
    public string Polyline { get; set; } = string.Empty;
    public string? MapDiagnostic { get; set; }

    public string OptimizationMethod { get; set; } = "priority-sector";

    public string? OptimizationNote { get; set; }

    public string? OriginAddress { get; set; }
    public decimal? OriginLatitude { get; set; }
    public decimal? OriginLongitude { get; set; }

    public int? ReturnWarehouseId { get; set; }
    public string? ReturnName { get; set; }
    public string? ReturnAddress { get; set; }
    public decimal? ReturnLatitude { get; set; }
    public decimal? ReturnLongitude { get; set; }

    /// <summary>Zona logística de la carga (N, NE, CENTRO…): todas sus paradas pertenecen a ella.</summary>
    public string? Zone { get; set; }
    public string? ZoneName { get; set; }

    public List<RouteStop> Stops { get; set; } = [];
}
