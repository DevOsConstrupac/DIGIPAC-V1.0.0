using System.ComponentModel.DataAnnotations;
using Digipac.Models;

namespace Digipac.DTOs;

public sealed class CreateTicketRequest
{
    [Required(ErrorMessage = "Indica un título para el ticket.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "El título debe tener entre 5 y 150 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe el problema.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "La descripción debe tener entre 10 y 4000 caracteres.")]
    public string Description { get; set; } = string.Empty;

    public TicketPriority? Priority { get; set; }

    public string? Category { get; set; }

    public int? WarehouseId { get; set; }
}

public sealed class AssignTicketRequest
{
    [StringLength(50)]
    public string? AssignedToUserId { get; set; }
}

public sealed class UpdateTicketStatusRequest
{
    [Required(ErrorMessage = "Indica el nuevo estatus.")]
    public TicketStatus? Status { get; set; }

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

public sealed record TicketBoardSummary(int New, int InProgress, int Resolved, int Closed, int OpenCritical, int Unassigned, int Diagnosis = 0);

public sealed class AdvanceTicketRequest
{
    [System.ComponentModel.DataAnnotations.StringLength(2000)]
    public string? Notes { get; set; }
}

public sealed record TicketListResponse(IReadOnlyList<TicketResponse> Items, TicketBoardSummary Summary);
