using System.Text.Json.Serialization;

namespace LOGAPI_CON.Models;

/// <summary>
/// Prioridad de un ticket de soporte. En SQL Server se guarda como entero (1–4);
/// en la API viaja por nombre (<c>"Critical"</c>) y también acepta el número.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<TicketPriority>))]
public enum TicketPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4,
}

/// <summary>
/// Etapa de un ticket. Se guarda como entero; en la API viaja por nombre. El orden real del flujo
/// está en <see cref="TicketWorkflow.Stages"/> (Diagnosis se agregó después, por eso vale 5).
/// Flujo en <see cref="TicketWorkflow"/>.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<TicketStatus>))]
public enum TicketStatus
{
    New = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4,

    /// <summary>Diagnóstico: IT tomó el ticket y analiza la causa.</summary>
    Diagnosis = 5,
}

/// <summary>
/// Flujo estricto por etapas: Nuevo → Diagnóstico → En atención → Validación (Resolved) → Cerrado (archivo).
/// No hay movimientos arbitrarios: solo se cierra la etapa actual y el ticket pasa a la siguiente; al cerrar
/// la última queda archivado en la lista de tickets cerrados.
/// </summary>
public static class TicketWorkflow
{
    public static readonly IReadOnlyList<TicketStatus> Stages =
        [TicketStatus.New, TicketStatus.Diagnosis, TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Closed];

    /// <summary>Siguiente etapa, o null si ya está archivado.</summary>
    public static TicketStatus? Next(TicketStatus status)
    {
        var index = Stages.ToList().IndexOf(status);
        return index >= 0 && index < Stages.Count - 1 ? Stages[index + 1] : null;
    }

    public static bool CanMove(TicketStatus from, TicketStatus to) => Next(from) == to;

    /// <summary>Posición 1–5 para ordenar el tablero.</summary>
    public static int Order(TicketStatus status) => Stages.ToList().IndexOf(status) + 1;

    /// <summary>Resuelto o cerrado: ya no requiere atención.</summary>
    public static bool IsFinished(TicketStatus status) => status is TicketStatus.Resolved or TicketStatus.Closed;
}

/// <summary>Origen del ticket. Se guarda como entero; en la API viaja por nombre.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TicketSource>))]
public enum TicketSource
{
    Manual = 1,
    System = 2,
}

/// <summary>Áreas de soporte de la mesa de ayuda de IT.</summary>
public static class TicketCategories
{
    public const string Hardware = "Hardware";
    public const string Software = "Software";
    public const string Network = "Network";
    public const string Access = "Access";
    public const string Gps = "Gps";
    public const string Printing = "Printing";
    public const string Other = "Other";

    public static readonly IReadOnlyList<string> All = [Hardware, Software, Network, Access, Gps, Printing, Other];
}

/// <summary>Ticket de la mesa de ayuda de IT.</summary>
public sealed class Ticket
{
    public int Id { get; set; }

    /// <summary>Folio legible y único (p. ej. <c>TK-000042</c>), derivado del Id al crearse.</summary>
    public string TicketCode { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public string Category { get; set; } = TicketCategories.Other;

    /// <summary>Sucursal o almacén donde ocurre el problema (opcional).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Quien levantó el ticket. Null en incidentes automáticos sin usuario autenticado.</summary>
    public string? ReportedByUserId { get; set; }
    public string? AssignedToUserId { get; set; }

    /// <summary>Origen: capturado por un usuario o generado por el manejador global de excepciones.</summary>
    public TicketSource Source { get; set; } = TicketSource.Manual;

    // --- Incidente automático (Source = System): datos para rastrear el error en la bitácora.
    /// <summary>Folio corto que vio el usuario (32 hex del trace W3C o X-Correlation-Id).</summary>
    public string? CorrelationId { get; set; }
    public string? TraceId { get; set; }
    /// <summary>Método y ruta de la petición que falló (p. ej. <c>POST /api/sales/orders</c>).</summary>
    public string? ErrorPath { get; set; }
    public string? ExceptionType { get; set; }
    /// <summary>Huella (tipo + ruta + primer marco propio) para agrupar repeticiones en un solo ticket abierto.</summary>
    public string? ErrorFingerprint { get; set; }
    public int OccurrenceCount { get; set; } = 1;
    public DateTime? LastOccurredAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Momento en que se resolvió (o se cerró sin resolverse). Se limpia al reabrir.</summary>
    public DateTime? ResolvedAtUtc { get; set; }

    // --- Campos de soporte (auditoría y concurrencia), adicionales a los del contrato base.
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Nota de solución o motivo del último cambio de estatus.</summary>
    public string? ResolutionNotes { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
