using System.ComponentModel.DataAnnotations;
using LOGAPI_CON.Models;

namespace LOGAPI_CON.DTOs;

public sealed class CreateTicketRequest
{
    [Required(ErrorMessage = "Indica un título para el ticket.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "El título debe tener entre 5 y 150 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe el problema.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "La descripción debe tener entre 10 y 4000 caracteres.")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Low, Medium, High o Critical (nombre o 1–4). Medium si se omite.</summary>
    public TicketPriority? Priority { get; set; }

    /// <summary>Hardware, Software, Network, Access, Gps, Printing u Other (Other si se omite).</summary>
    public string? Category { get; set; }

    public int? WarehouseId { get; set; }
}

public sealed class AssignTicketRequest
{
    /// <summary>Usuario de IT o Administración que atenderá el ticket (null = quitar asignación).</summary>
    [StringLength(50)]
    public string? AssignedToUserId { get; set; }
}

public sealed class UpdateTicketStatusRequest
{
    /// <summary>New, InProgress, Resolved o Closed (nombre o 1–4).</summary>
    [Required(ErrorMessage = "Indica el nuevo estatus.")]
    public TicketStatus? Status { get; set; }

    /// <summary>Nota de solución o motivo (obligatoria al resolver o cerrar).</summary>
    [StringLength(2000, ErrorMessage = "La nota admite hasta 2000 caracteres.")]
    public string? Notes { get; set; }
}

public sealed record TicketResponse(
    int Id,
    string TicketCode,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    string Category,
    int? WarehouseId,
    string? WarehouseName,
    string? ReportedByUserId,
    string? ReportedByUsername,
    string? AssignedToUserId,
    string? AssignedToUsername,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? ResolvedAtUtc,
    string? ResolutionNotes,
    TicketSource Source = TicketSource.Manual,
    string? CorrelationId = null,
    string? TraceId = null,
    string? ErrorPath = null,
    string? ExceptionType = null,
    int OccurrenceCount = 1,
    DateTime? LastOccurredAtUtc = null);

/// <summary>Error inesperado capturado por el manejador global, listo para convertirse en ticket de IT.</summary>
public sealed record IncidentReport(
    string CorrelationId,
    string TraceId,
    string Method,
    string Path,
    string ErrorCode,
    int StatusCode,
    string ExceptionType,
    string Message,
    string? StackTrace,
    string? UserId,
    string? UserRole);

public sealed record TicketAssignee(string Id, string Username, string Role);

/// <summary>Conteos por estatus para el tablero (sobre todos los tickets visibles, sin filtros).</summary>
public sealed record TicketBoardSummary(int New, int InProgress, int Resolved, int Closed, int OpenCritical, int Unassigned, int Diagnosis = 0);

/// <summary>Cerrar la etapa actual (notas obligatorias al pasar a Validación: la solución aplicada).</summary>
public sealed class AdvanceTicketRequest
{
    [System.ComponentModel.DataAnnotations.StringLength(2000)]
    public string? Notes { get; set; }
}

public sealed record TicketListResponse(IReadOnlyList<TicketResponse> Items, TicketBoardSummary Summary);
