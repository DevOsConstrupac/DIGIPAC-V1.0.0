using System.Text.Json.Serialization;

namespace Digipac.Models;

/// <summary>Se guarda como entero; la API lo acepta por nombre o por número.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TicketPriority>))]
public enum TicketPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4,
}

/// <summary>El orden real del flujo está en TicketWorkflow.Stages.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TicketStatus>))]
public enum TicketStatus
{
    New = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4,

    Diagnosis = 5,
}

public static class TicketWorkflow
{
    public static readonly IReadOnlyList<TicketStatus> Stages =
        [TicketStatus.New, TicketStatus.Diagnosis, TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Closed];

    public static TicketStatus? Next(TicketStatus status)
    {
        var index = Stages.ToList().IndexOf(status);
        return index >= 0 && index < Stages.Count - 1 ? Stages[index + 1] : null;
    }

    public static bool CanMove(TicketStatus from, TicketStatus to) => Next(from) == to;

    public static int Order(TicketStatus status) => Stages.ToList().IndexOf(status) + 1;

    public static bool IsFinished(TicketStatus status) => status is TicketStatus.Resolved or TicketStatus.Closed;
}

[JsonConverter(typeof(JsonStringEnumConverter<TicketSource>))]
public enum TicketSource
{
    Manual = 1,
    System = 2,
}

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

public sealed class Ticket
{
    public int Id { get; set; }

    public string TicketCode { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public string Category { get; set; } = TicketCategories.Other;

    public int? WarehouseId { get; set; }

    public string? ReportedByUserId { get; set; }
    public string? AssignedToUserId { get; set; }

    public TicketSource Source { get; set; } = TicketSource.Manual;

    // --- Incidente automático (Source = System)
    public string? CorrelationId { get; set; }
    public string? TraceId { get; set; }
    public string? ErrorPath { get; set; }
    public string? ExceptionType { get; set; }
    /// <summary>Tipo + ruta + primer marco propio, para agrupar repeticiones.</summary>
    public string? ErrorFingerprint { get; set; }
    public int OccurrenceCount { get; set; } = 1;
    public DateTime? LastOccurredAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ResolvedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public string? ResolutionNotes { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
