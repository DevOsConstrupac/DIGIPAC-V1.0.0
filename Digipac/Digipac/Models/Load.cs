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

/// <summary>Lectura GPS del retorno (Etapa 4): solo <see cref="Valid"/> cierra sin autorización del supervisor.</summary>
public static class ReturnGpsStatuses
{
    public const string Valid = "Valid";
    public const string Missing = "Missing";
    public const string Stale = "Stale";
    public const string Inaccurate = "Inaccurate";
    public const string OutOfRange = "OutOfRange";
    public const string NoWarehouseLocation = "NoWarehouseLocation";

    public static string Label(string status) => status switch
    {
        Valid => "Ubicación validada",
        Missing => "Sin ubicación del dispositivo",
        Stale => "Ubicación desactualizada",
        Inaccurate => "Ubicación imprecisa",
        OutOfRange => "Fuera del rango de la sucursal",
        NoWarehouseLocation => "La sucursal no tiene coordenadas",
        _ => status,
    };
}

public static class ReturnValidations
{
    public const string Validated = "Validated";
    public const string Override = "Override";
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

    // ---- Migración 015: validación GPS y cierre previo del retorno (ReturnLatitude/Longitude = posición real del dispositivo).
    /// <summary>Precisión (m) que reportó el dispositivo al registrar el retorno.</summary>
    public decimal? ReturnAccuracyMeters { get; set; }
    /// <summary>Distancia (m) entre la posición del dispositivo y la sucursal o almacén de llegada.</summary>
    public decimal? ReturnDistanceMeters { get; set; }
    /// <summary>Hora de la lectura GPS según el dispositivo.</summary>
    public DateTime? ReturnGpsCapturedAtUtc { get; set; }
    /// <summary>Resultado de la lectura: <see cref="ReturnGpsStatuses"/>.</summary>
    public string? ReturnGpsStatus { get; set; }
    /// <summary>Validated (GPS en rango) u Override (autorización del supervisor con incidencia).</summary>
    public string? ReturnValidation { get; set; }
    /// <summary>Material que regresa sin entregar, declarado en el cierre previo.</summary>
    public string? ReturnUndeliveredNotes { get; set; }
    public string? ReturnOverrideByUserId { get; set; }
    public string? ReturnOverrideReason { get; set; }
    public string? PlannedPolyline { get; set; }
    public string RouteMode { get; set; } = "Manual";

    /// <summary>Regular, Extraordinary o Urgent (migración 013). Las dos últimas llevan su <see cref="ExtraordinaryRoute"/>.</summary>
    public string RouteKind { get; set; } = RouteKinds.Regular;

    /// <summary>Prefijo del almacén de salida al crear la carga (congelado para la trazabilidad).</summary>
    public string? FolioPrefix { get; set; }

    /// <summary>Folio del paquete/carga: MER-CARGA-000012.</summary>
    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.Load, Id);
}
