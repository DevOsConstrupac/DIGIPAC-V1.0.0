namespace LOGAPI_CON.Models;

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

    /// <summary>
    /// Cómo se ordenaron las paradas: "google-route-matrix" (tiempos reales de Google),
    /// "haversine" (distancia en línea recta), "priority-sector" (sin coordenadas) o "single-stop".
    /// </summary>
    public string OptimizationMethod { get; set; } = "priority-sector";

    /// <summary>Detalle del método de optimización (p. ej. por qué se usó el respaldo).</summary>
    public string? OptimizationNote { get; set; }

    /// <summary>Dirección de salida (para dibujar el primer pin y la ruta completa).</summary>
    public string? OriginAddress { get; set; }
    public decimal? OriginLatitude { get; set; }
    public decimal? OriginLongitude { get; set; }

    /// <summary>Destino obligatorio de retorno de la unidad.</summary>
    public int? ReturnWarehouseId { get; set; }
    public string? ReturnName { get; set; }
    public string? ReturnAddress { get; set; }
    public decimal? ReturnLatitude { get; set; }
    public decimal? ReturnLongitude { get; set; }

    /// <summary>Paradas en el orden que debe seguir el chofer (ya optimizado si Google lo devolvió).</summary>
    public List<RouteStop> Stops { get; set; } = [];
}
