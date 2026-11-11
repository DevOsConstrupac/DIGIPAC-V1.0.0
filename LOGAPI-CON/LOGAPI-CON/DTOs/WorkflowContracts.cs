using System.ComponentModel.DataAnnotations;
using LOGAPI_CON.Models;

namespace LOGAPI_CON.DTOs;

public sealed record DepartmentCount(string Department, string Label, int Count);

public sealed record WorkflowInboxItem(
    int OrderId,
    string? ExternalFolio,
    string Customer,
    string DeliveryAddress,
    string Sector,
    decimal Weight,
    OrderStatus Status,
    string StatusLabel,
    string Department,
    string DepartmentLabel,
    string TaskTitle,
    string? AssignedToUserId,
    string? AssignedToUsername,
    DateTime StageEnteredAtUtc,
    DateTime? ScheduledDate,
    bool IsPriority,
    int PriorityLevel,
    bool CanAct,
    bool IsMine);

public sealed record PendingReturnTask(
    int LoadId,
    int VehicleId,
    string VehicleName,
    string LicensePlate,
    DateTime RouteDate,
    int? ReturnWarehouseId,
    string? ReturnWarehouseName,
    string? ReturnWarehouseType,
    DateTime? CompletedAtUtc,
    int OrdersCount);

public sealed record WorkflowInboxResponse(
    IReadOnlyList<WorkflowInboxItem> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages,
    IReadOnlyList<DepartmentCount> Departments,
    IReadOnlyList<PendingReturnTask> PendingReturns,
    bool IsSupervisory,
    string? MyDepartment);

public sealed record WorkflowActionDto(
    string Code,
    string Label,
    string Kind,
    bool RequiresReason,
    string Style,
    string? NavigateTo,
    string? Help);

public sealed record WorkflowStageDto(
    OrderStatus Status,
    string StatusLabel,
    string Department,
    string DepartmentLabel,
    string TaskTitle,
    string Instructions,
    IReadOnlyList<WorkflowActionDto> Actions);

public sealed record WarehouseSummary(int Id, string Code, string Name, string Address, string Type, decimal? Latitude, decimal? Longitude);

public sealed record OrderLoadInfo(
    int LoadId,
    LoadStatus Status,
    int VehicleId,
    string VehicleName,
    string LicensePlate,
    DateTime RouteDate,
    string? DriverUserId,
    string? DriverUsername,
    int Sequence,
    int StopsCount,
    WarehouseSummary? Origin,
    WarehouseSummary? ReturnDestination);

public sealed record OrderHistoryEntry(
    int Id,
    OrderStatus PreviousStatus,
    string PreviousStatusLabel,
    OrderStatus NewStatus,
    string NewStatusLabel,
    DateTime ChangedAt,
    string ChangedByUserId,
    string? ChangedByUsername,
    string Reason,
    string? TicketReference);

public sealed record OrderWorkDetail(
    DeliveryOrder Order,
    string StatusLabel,
    WorkflowStageDto? Stage,
    bool CanAct,
    bool IsTerminal,
    string? AssignedToUserId,
    string? AssignedToUsername,
    OrderLoadInfo? Load,
    IReadOnlyList<OrderHistoryEntry> History,
    int EvidenceCount,
    int EvidenceSinceStageCount,
    IReadOnlyList<PartialDelivery> PartialDeliveries,
    decimal PendingWeight,
    string RowVersion);

/// <summary>Órdenes seleccionadas en el panel para consultar los destinos comunes de una acción en masa.</summary>
public sealed class BulkSelectionRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(100)]
    public List<int> OrderIds { get; set; } = [];
}

/// <summary>Mover varias órdenes al mismo estatus en una sola transacción (todo o nada).</summary>
public sealed class BulkTransitionRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(100)]
    public List<int> OrderIds { get; set; } = [];

    [Required]
    public OrderStatus TargetStatus { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}

/// <summary>Estatus destino al que pueden pasar TODAS las órdenes seleccionadas.</summary>
public sealed record BulkTransitionOption(
    OrderStatus Status,
    string StatusLabel,
    string Kind,
    bool RequiresReason,
    string Style);

public sealed record BulkTransitionOptionsResponse(int OrdersCount, IReadOnlyList<BulkTransitionOption> Options);

public sealed record BulkTransitionItem(int OrderId, OrderStatus PreviousStatus, OrderStatus NewStatus, string NewStatusLabel);

public sealed record BulkTransitionResponse(int Updated, IReadOnlyList<BulkTransitionItem> Items);

public sealed class WorkflowActionRequest
{
    [StringLength(500)]
    public string? Reason { get; set; }

    [StringLength(1000)]
    public string? Comments { get; set; }

    /// <summary>Solo para la acción de entrega parcial.</summary>
    [Range(typeof(decimal), "0.01", "9999999999")]
    public decimal? DeliveredWeight { get; set; }

    /// <summary>Solo para la acción de entrega parcial.</summary>
    public DateTime? RescheduledDate { get; set; }

    /// <summary>RowVersion (base64) con la que el usuario vio el pedido; evita pisar cambios de otros.</summary>
    [StringLength(64)]
    public string? RowVersion { get; set; }
}
