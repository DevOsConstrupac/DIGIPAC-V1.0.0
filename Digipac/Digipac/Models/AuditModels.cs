namespace Digipac.Models;

public static class AuditOrderTypes
{
    /// <summary>Conteo cíclico: un grupo de materiales o una selección.</summary>
    public const string Cycle = "Cycle";

    /// <summary>Inventario total del almacén (todo lo que tiene existencia registrada).</summary>
    public const string Full = "Full";

    /// <summary>Insumos de oficina del almacén (existencia general y de sus departamentos).</summary>
    public const string OfficeSupply = "OfficeSupply";

    public static readonly IReadOnlyCollection<string> All = [Cycle, Full, OfficeSupply];
}

public static class AuditOrderStatuses
{
    public const string Scheduled = "Scheduled";
    public const string Counting = "Counting";
    public const string InReview = "InReview";
    public const string Closed = "Closed";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyCollection<string> Open = [Scheduled, Counting, InReview];
}

/// <summary>
/// Tabla ORDENESAUDITORIA (Etapa 5): auditoría o conteo programado de un almacén. Al iniciar se congela la existencia del
/// sistema (conteo ciego); al cerrar, cada diferencia o texto capturado levanta un hallazgo y, si se aprueba (cuatro ojos),
/// se ajusta el kárdex con la diferencia contada.
/// </summary>
public sealed class InventoryAuditOrder
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }
    public string Type { get; set; } = AuditOrderTypes.Cycle;
    public string Title { get; set; } = string.Empty;

    /// <summary>Grupo de materiales (conteo cíclico por grupo).</summary>
    public string? MaterialGroup { get; set; }

    /// <summary>Día de negocio programado (sin zona).</summary>
    public DateTime ScheduledDate { get; set; }

    public string? AuditorUserId { get; set; }
    public string Status { get; set; } = AuditOrderStatuses.Scheduled;
    public string? Notes { get; set; }

    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public string? StartedByUserId { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public string? SubmittedByUserId { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public string? ClosedByUserId { get; set; }
    public bool AdjustmentsApplied { get; set; }
    public string? ClosingNotes { get; set; }
    public string? CancellationReason { get; set; }

    /// <summary>Último recordatorio enviado (previo a la fecha) y último aviso de vencida (día de negocio).</summary>
    public DateTime? ReminderSentAtUtc { get; set; }
    public DateTime? OverdueNotifiedDate { get; set; }

    public string? FolioPrefix { get; set; }
    public List<InventoryAuditLine> Lines { get; set; } = [];
    public byte[] RowVersion { get; set; } = [];

    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.Audit, Id);
}

/// <summary>Tabla PARTIDASAUDITORIA: existencia del sistema congelada, cantidad contada, diferencia y texto del hallazgo.</summary>
public sealed class InventoryAuditLine
{
    public int Id { get; set; }
    public int InventoryAuditOrderId { get; set; }
    public int? MaterialId { get; set; }
    public int? OfficeSupplyId { get; set; }

    /// <summary>Departamento de la existencia de insumos (null = existencia general).</summary>
    public int? DepartmentId { get; set; }

    public string ItemKey { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty;

    /// <summary>Existencia del sistema al iniciar el conteo.</summary>
    public decimal? SystemQuantity { get; set; }
    public decimal? CountedQuantity { get; set; }
    public string? CountedByUserId { get; set; }
    public DateTime? CountedAtUtc { get; set; }

    /// <summary>Texto libre del hallazgo capturado en la tabla de la orden.</summary>
    public string? FindingText { get; set; }

    public int? FindingId { get; set; }
    public decimal? AdjustedQuantity { get; set; }

    public decimal? Difference => CountedQuantity is { } counted && SystemQuantity is { } system ? counted - system : null;
}
