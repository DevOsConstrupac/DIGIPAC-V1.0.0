namespace Digipac.Models;

/// <summary>Cómo recibe el cliente su pedido. La recogida en sucursal no exige foto de entrega.</summary>
public static class DeliveryMethods
{
    /// <summary>Entrega a domicilio u obra: exige al menos una foto de tipo <see cref="EvidenceTypes.Delivery"/>.</summary>
    public const string Delivery = "Delivery";
    /// <summary>El cliente recoge en sucursal: exenta de evidencia fotográfica.</summary>
    public const string Pickup = "Pickup";

    public static readonly IReadOnlyList<string> All = [Delivery, Pickup];

    public static string Label(string method) => method == Pickup ? "Recoge en sucursal" : "Entrega a domicilio u obra";
}

/// <summary>Tipo de foto. Solo <see cref="Delivery"/> cuenta para cerrar la entrega; las demás son adicionales.</summary>
public static class EvidenceTypes
{
    public const string Delivery = "Delivery";
    public const string Material = "Material";
    public const string Signature = "Signature";
    public const string Facade = "Facade";
    public const string Other = "Other";

    public static readonly IReadOnlyList<string> All = [Delivery, Material, Signature, Facade, Other];

    public static string Label(string type) => type switch
    {
        Delivery => "Entrega",
        Material => "Material",
        Signature => "Firma o acuse",
        Facade => "Fachada u obra",
        Other => "Otra",
        _ => type,
    };
}

public static class LogisticsIncidentTypes
{
    /// <summary>El supervisor autorizó cerrar la entrega sin foto (Etapa 3).</summary>
    public const string EvidenceWaived = "EvidenceWaived";
    /// <summary>Retorno sin lectura GPS válida (sin ubicación, vieja o imprecisa), autorizado por el supervisor (Etapa 4).</summary>
    public const string ReturnWithoutGps = "ReturnWithoutGps";
    /// <summary>Retorno con la unidad fuera del radio de la sucursal de llegada, autorizado por el supervisor (Etapa 4).</summary>
    public const string ReturnOutOfRange = "ReturnOutOfRange";

    public static string Label(string type) => type switch
    {
        EvidenceWaived => "Entrega sin evidencia autorizada",
        ReturnWithoutGps => "Retorno sin GPS válido autorizado",
        ReturnOutOfRange => "Retorno fuera de rango autorizado",
        _ => type,
    };
}

public static class LogisticsIncidentStatus
{
    public const string Open = "Open";
    public const string Resolved = "Resolved";

    public static string Label(string status) => status == Resolved ? "Resuelta" : "Abierta";
}

/// <summary>
/// Incidencia de logística (tabla INCIDENCIASLOGISTICA): excepciones autorizadas que deben revisarse, por ejemplo una
/// entrega cerrada sin foto. Folio {PREFIJO}-INC-000001. Se revisa y se resuelve con notas; nunca se borra.
/// </summary>
public sealed class LogisticsIncident
{
    public int Id { get; set; }
    public string Type { get; set; } = LogisticsIncidentTypes.EvidenceWaived;
    public string Status { get; set; } = LogisticsIncidentStatus.Open;
    public int? OrderId { get; set; }
    public int? LoadId { get; set; }
    public int? WarehouseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RaisedByUserId { get; set; } = string.Empty;
    public DateTime RaisedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ResolvedByUserId { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public string? ResolutionNotes { get; set; }
    public string? FolioPrefix { get; set; }
    public byte[] RowVersion { get; set; } = [];

    /// <summary>MTZ-INC-000001.</summary>
    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.Incident, Id);
}
