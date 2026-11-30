namespace Digipac.Models;

/// <summary>Tipo de ruta de la carga. Las regulares salen de la planeación; las otras dos, de una solicitud justificada.</summary>
public static class RouteKinds
{
    public const string Regular = "Regular";
    /// <summary>Fuera de la programación regular: no sale a ruta sin aprobación previa.</summary>
    public const string Extraordinary = "Extraordinary";
    /// <summary>Urgencia: puede salir sin esperar, pero queda pendiente de aprobación posterior (mismo día).</summary>
    public const string Urgent = "Urgent";

    public static bool IsSpecial(string? kind) => kind is Extraordinary or Urgent;

    public static string Label(string kind) => kind switch
    {
        Regular => "Regular",
        Extraordinary => "Extraordinaria",
        Urgent => "Urgente",
        _ => kind,
    };
}

/// <summary>Motivo (categoría) de una ruta extraordinaria, para el reporte por motivo.</summary>
public static class ExtraordinaryRouteReasons
{
    public const string CustomerUrgency = "CustomerUrgency";
    public const string MissedDelivery = "MissedDelivery";
    public const string Replenishment = "Replenishment";
    public const string Rescue = "Rescue";
    public const string Other = "Other";

    public static readonly IReadOnlyList<string> All = [CustomerUrgency, MissedDelivery, Replenishment, Rescue, Other];

    public static string Label(string reason) => reason switch
    {
        CustomerUrgency => "Urgencia del cliente",
        MissedDelivery => "Entrega fallida o pendiente",
        Replenishment => "Resurtido a sucursal u obra",
        Rescue => "Rescate o unidad averiada",
        Other => "Otro",
        _ => reason,
    };
}

public static class ExtraordinaryApproval
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static string Label(string status) => status switch
    {
        Pending => "Pendiente de aprobación",
        Approved => "Aprobada",
        Rejected => "Rechazada",
        _ => status,
    };
}

/// <summary>Etapa visible: solicitada → aprobada → en ruta → cerrada (o rechazada / cancelada). Se deriva de la carga.</summary>
public static class ExtraordinaryRouteStages
{
    public const string Requested = "Requested";
    public const string Approved = "Approved";
    public const string InRoute = "InRoute";
    public const string Closed = "Closed";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";

    public static string Of(string approval, LoadStatus loadStatus) => loadStatus switch
    {
        LoadStatus.Cancelled => approval == ExtraordinaryApproval.Rejected ? Rejected : Cancelled,
        LoadStatus.InTransit => InRoute,
        LoadStatus.Finished or LoadStatus.Returned => Closed,
        _ => approval switch
        {
            ExtraordinaryApproval.Approved => Approved,
            ExtraordinaryApproval.Rejected => Rejected,
            _ => Requested,
        },
    };

    public static string Label(string stage) => stage switch
    {
        Requested => "Solicitada",
        Approved => "Aprobada",
        InRoute => "En ruta",
        Closed => "Cerrada",
        Rejected => "Rechazada",
        Cancelled => "Cancelada",
        _ => stage,
    };
}

/// <summary>
/// Ruta extraordinaria o urgente: una carga fuera de la programación regular, con justificación, prioridad, quién la
/// pidió y la aprobación de Supervisor o Logística (cuatro ojos: nunca quien la solicitó).
/// </summary>
public sealed class ExtraordinaryRoute
{
    public int Id { get; set; }
    public int LoadId { get; set; }
    public Load? Load { get; set; }
    public string Kind { get; set; } = RouteKinds.Extraordinary;
    public string Reason { get; set; } = ExtraordinaryRouteReasons.Other;
    public string Justification { get; set; } = string.Empty;
    /// <summary>1 = alta, 2 = media, 3 = baja.</summary>
    public int Priority { get; set; } = 2;
    /// <summary>Almacén o sucursal de salida (da el prefijo del folio).</summary>
    public int? WarehouseId { get; set; }
    public string RequestedByUserId { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public string ApprovalStatus { get; set; } = ExtraordinaryApproval.Pending;
    /// <summary>Día operativo límite para aprobar (urgentes: el mismo día de la ruta).</summary>
    public DateTime ApprovalDueDate { get; set; }
    public string? DecidedByUserId { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecisionNotes { get; set; }
    /// <summary>La urgente se aprobó o rechazó cuando la unidad ya había salido.</summary>
    public bool DecidedAfterDispatch { get; set; }
    /// <summary>Kilómetros estimados en línea recta (salida → paradas → retorno) al solicitarla.</summary>
    public decimal? EstimatedKm { get; set; }
    public string? FolioPrefix { get; set; }
    public byte[] RowVersion { get; set; } = [];

    /// <summary>MTZ-REX-000001.</summary>
    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.ExtraordinaryRoute, Id);
}
