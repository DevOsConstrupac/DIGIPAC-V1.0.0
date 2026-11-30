namespace Digipac.Models;

/// <summary>Estado guardado del consolidado; la etapa logística (en carga, en ruta, cerrado) se deriva de su carga.</summary>
public static class ConsolidationStatus
{
    public const string Open = "Open";
    public const string Cancelled = "Cancelled";
}

/// <summary>Etapa visible del consolidado, derivada del estatus guardado y de la carga que lo lleva.</summary>
public static class ConsolidationStages
{
    public const string Open = "Open";
    public const string Loaded = "Loaded";
    public const string InRoute = "InRoute";
    public const string Closed = "Closed";
    public const string Cancelled = "Cancelled";

    public static string Of(string status, LoadStatus? loadStatus) => status == ConsolidationStatus.Cancelled
        ? Cancelled
        : loadStatus switch
        {
            null or LoadStatus.Cancelled => Open,
            LoadStatus.InTransit => InRoute,
            LoadStatus.Finished or LoadStatus.Returned => Closed,
            _ => Loaded,
        };

    public static string Label(string stage) => stage switch
    {
        Open => "Abierto",
        Loaded => "En carga",
        InRoute => "En ruta",
        Closed => "Cerrado",
        Cancelled => "Cancelado",
        _ => stage,
    };
}

/// <summary>Por qué se unieron los pedidos en una sola parada.</summary>
public static class ConsolidationReasons
{
    public const string SameAddress = "SameAddress";
    public const string SameCustomer = "SameCustomer";
    public const string Nearby = "Nearby";

    public static string Label(string reason) => reason switch
    {
        SameAddress => "Misma dirección",
        SameCustomer => "Mismo cliente",
        Nearby => "Direcciones cercanas",
        _ => reason,
    };
}

/// <summary>
/// Consolidado tipo Mercado Libre: varios pedidos que se entregan en un mismo punto (misma dirección normalizada,
/// mismo cliente o direcciones a menos del radio configurado) viajan juntos y forman una sola parada de la ruta.
/// Cada pedido conserva su folio (MTZ-VENTA-…), su estatus y su historial.
/// </summary>
public sealed class Consolidation
{
    public int Id { get; set; }
    /// <summary>Almacén o sucursal de salida de los pedidos (da el prefijo del folio).</summary>
    public int? WarehouseId { get; set; }
    public DateTime RouteDate { get; set; }
    public string Zone { get; set; } = string.Empty;
    public string Reason { get; set; } = ConsolidationReasons.SameAddress;
    /// <summary>Dirección normalizada de la parada (clave de agrupación).</summary>
    public string StopKey { get; set; } = string.Empty;
    public string Customer { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public decimal TotalWeight { get; set; }
    public string Status { get; set; } = ConsolidationStatus.Open;
    /// <summary>Carga que lleva el consolidado; se enlaza sola al guardar la carga.</summary>
    public int? LoadId { get; set; }
    public Load? Load { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }
    /// <summary>Prefijo del almacén de salida congelado al crear el consolidado.</summary>
    public string? FolioPrefix { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public List<ConsolidationOrder> Orders { get; set; } = [];

    /// <summary>MTZ-CON-000001.</summary>
    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.Consolidation, Id);
}

/// <summary>Pedido dentro de un consolidado. Al sacarlo no se borra: queda la fecha, quién y por qué.</summary>
public sealed class ConsolidationOrder
{
    public int Id { get; set; }
    public int ConsolidationId { get; set; }
    public int OrderId { get; set; }
    public DeliveryOrder? Order { get; set; }
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
    public string AddedByUserId { get; set; } = string.Empty;
    public DateTime? RemovedAtUtc { get; set; }
    public string? RemovedByUserId { get; set; }
    public string? RemovalReason { get; set; }
}
