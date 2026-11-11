namespace LOGAPI_CON.Models;

/// <summary>
/// Ciclo de vida de una carga:
/// Planned → Loaded → InTransit → Finished (entregas concluidas, unidad regresando) → Returned.
/// Cancelled si se vacía antes de salir.
/// </summary>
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

    /// <summary>Punto de salida de la unidad. Si es null se asume el destino de retorno (viaje redondo).</summary>
    public int? OriginWarehouseId { get; set; }

    /// <summary>Sucursal o almacén al que la unidad DEBE regresar. Obligatorio para cargas nuevas.</summary>
    public int? ReturnWarehouseId { get; set; }

    /// <summary>Destino real registrado al cerrar el retorno (puede diferir con motivo).</summary>
    public int? ActualReturnWarehouseId { get; set; }

    /// <summary>Chofer responsable. Si es null, cualquier chofer puede operar la carga.</summary>
    public string? DriverUserId { get; set; }

    public DateTime? DispatchedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>Notas del retorno (motivo de desvío, observaciones).</summary>
    public string? ReturnLocation { get; set; }
    public decimal? ReturnLatitude { get; set; }
    public decimal? ReturnLongitude { get; set; }
    public DateTime? ReturnedAtUtc { get; set; }
    public string? ReturnedByUserId { get; set; }
    public string? PlannedPolyline { get; set; }
    public string RouteMode { get; set; } = "Manual";
}
