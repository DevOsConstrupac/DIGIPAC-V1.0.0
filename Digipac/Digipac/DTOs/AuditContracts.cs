using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

// ---- Órdenes de auditoría / conteo

/// <param name="SystemQuantity">Null mientras el conteo está en curso (conteo ciego) o antes de iniciar.</param>
public sealed record AuditLineResponse(
    int Id, int? MaterialId, int? OfficeSupplyId, int? DepartmentId, string? DepartmentName, string ItemKey, string Description, string UnitOfMeasure,
    decimal? SystemQuantity, decimal? CountedQuantity, decimal? Difference, string? FindingText, string? CountedByUserId, DateTime? CountedAtUtc,
    int? FindingId, string? FindingFolio, decimal? AdjustedQuantity);

public sealed record AuditOrderResponse(
    int Id, string Folio, int WarehouseId, string? WarehouseName, string Type, string TypeLabel, string Title, string? MaterialGroup,
    DateTime ScheduledDate, string? AuditorUserId, string? AuditorUsername, string Status, string StatusLabel, string? Notes,
    string CreatedByUserId, DateTime CreatedAtUtc, DateTime? StartedAtUtc, DateTime? SubmittedAtUtc, DateTime? ClosedAtUtc, string? ClosedByUserId,
    bool AdjustmentsApplied, string? ClosingNotes, string? CancellationReason, int TotalLines, int CountedLines, int LinesWithDifference,
    int LinesWithFindingText, bool IsOverdue, bool BlindCount, IReadOnlyList<string> AvailableActions, IReadOnlyList<AuditLineResponse>? Lines = null);

public sealed class CreateAuditOrderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén o sucursal a auditar.")]
    public int WarehouseId { get; set; }

    [Required, RegularExpression("^(Cycle|Full|OfficeSupply)$", ErrorMessage = "El tipo es Cycle, Full u OfficeSupply.")]
    public string Type { get; set; } = "Cycle";

    [Required(ErrorMessage = "Pon un título a la auditoría."), StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Conteo cíclico por grupo de materiales.</summary>
    [StringLength(100)]
    public string? MaterialGroup { get; set; }

    /// <summary>Conteo cíclico de materiales específicos.</summary>
    public List<int>? MaterialIds { get; set; }

    /// <summary>Día programado (se toma la fecha de negocio).</summary>
    public DateTime ScheduledDate { get; set; }

    [StringLength(100)]
    public string? AuditorUserId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class SaveAuditCountLine
{
    [Range(1, int.MaxValue)] public int LineId { get; set; }

    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "La cantidad contada no puede ser negativa.")]
    public decimal? CountedQuantity { get; set; }

    /// <summary>Texto libre del hallazgo de la partida (vacío lo borra).</summary>
    [StringLength(1000)]
    public string? FindingText { get; set; }
}

public sealed class SaveAuditCountsRequest
{
    [MinLength(1)] public List<SaveAuditCountLine> Lines { get; set; } = [];
}

public sealed class CloseAuditOrderRequest
{
    /// <summary>Ajustar el kárdex con las diferencias contadas (lo debe aprobar alguien distinto al auditor y a quien contó).</summary>
    public bool ApplyAdjustments { get; set; }

    [StringLength(1000)] public string? Notes { get; set; }
}

public sealed class CancelAuditOrderRequest
{
    [Required, StringLength(500, MinimumLength = 5, ErrorMessage = "Describe el motivo (mínimo 5 caracteres).")]
    public string Reason { get; set; } = string.Empty;
}

public sealed record AuditReminderRunResult(int Reminders, int OverdueNotices);

// ---- Hallazgos

public sealed record InventoryFindingResponse(
    int Id, string Folio, int WarehouseId, string? WarehouseName, string Scope, string Source, int? SourceId, string? SourceFolio,
    int? MaterialId, int? OfficeSupplyId, string? ItemKey, string? ItemName, decimal? ExpectedQuantity, decimal? ActualQuantity, decimal? Difference,
    string Severity, string Title, string Description, string Status, string StatusLabel, string? AssignedUserId, string CreatedByUserId,
    DateTime CreatedAtUtc, string? ResolvedByUserId, DateTime? ResolvedAtUtc, string? ResolutionNotes);

public sealed record InventoryFindingReportRow(
    int WarehouseId, string? WarehouseName, string? WarehousePrefix, string Scope, int Total, int Open, int InReview, int Resolved, int Dismissed,
    int High, decimal Shortage, decimal Overage);

public sealed record InventoryFindingReport(
    DateTime From, DateTime To, int Total, int Open, IReadOnlyList<InventoryFindingReportRow> Rows, IReadOnlyList<InventoryFindingResponse> Items);

public sealed class CreateInventoryFindingRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal o almacén.")] public int WarehouseId { get; set; }

    [Required, RegularExpression("^(Inventory|OfficeSupply)$")] public string Scope { get; set; } = "Inventory";

    [Range(1, int.MaxValue)] public int? MaterialId { get; set; }
    [Range(1, int.MaxValue)] public int? OfficeSupplyId { get; set; }

    [Required, RegularExpression("^(Low|Medium|High)$")] public string Severity { get; set; } = "Medium";

    [Required(ErrorMessage = "Pon un título al hallazgo."), StringLength(200, MinimumLength = 5)] public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe el hallazgo."), StringLength(2000, MinimumLength = 5)] public string Description { get; set; } = string.Empty;

    [StringLength(100)] public string? AssignedUserId { get; set; }
}

public sealed class UpdateInventoryFindingRequest
{
    [RegularExpression("^(Open|InReview|Resolved|Dismissed)$")] public string? Status { get; set; }
    [RegularExpression("^(Low|Medium|High)$")] public string? Severity { get; set; }

    /// <summary>Responsable del seguimiento ("" lo quita).</summary>
    [StringLength(100)] public string? AssignedUserId { get; set; }

    /// <summary>Obligatorio al resolver o descartar.</summary>
    [StringLength(2000)] public string? ResolutionNotes { get; set; }

    /// <summary>Nota de seguimiento que se agrega a la descripción con fecha y usuario.</summary>
    [StringLength(1000)] public string? FollowUpNote { get; set; }
}
