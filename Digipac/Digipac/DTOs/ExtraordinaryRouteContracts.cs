using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class CreateExtraordinaryRouteRequest
{
    [Required, RegularExpression("^(Extraordinary|Urgent)$", ErrorMessage = "El tipo de ruta debe ser Extraordinaria o Urgente.")]
    public string Kind { get; set; } = "Extraordinary";

    [Required, RegularExpression("^(CustomerUrgency|MissedDelivery|Replenishment|Rescue|Other)$", ErrorMessage = "Motivo de ruta inválido.")]
    public string Reason { get; set; } = "Other";

    [Required(ErrorMessage = "La justificación es obligatoria."),
     MinLength(15, ErrorMessage = "Explica la justificación (mínimo 15 caracteres)."), MaxLength(1000)]
    public string Justification { get; set; } = string.Empty;

    /// <summary>1 = alta, 2 = media, 3 = baja.</summary>
    [Range(1, 3, ErrorMessage = "La prioridad va de 1 (alta) a 3 (baja).")]
    public int Priority { get; set; } = 2;

    /// <summary>Día de la ruta; si se omite, hoy.</summary>
    public DateTime? RouteDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la unidad.")]
    public int VehicleId { get; set; }

    [Required(ErrorMessage = "Asigna al operador (chofer) de la ruta."), StringLength(50)]
    public string DriverUserId { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? OriginWarehouseId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal o almacén de retorno de la unidad.")]
    public int ReturnWarehouseId { get; set; }

    /// <summary>Pedidos en el orden de visita.</summary>
    [Required, MinLength(1, ErrorMessage = "Elige al menos un pedido para la ruta.")]
    public List<int> OrderIds { get; set; } = [];
}

public sealed class ApproveExtraordinaryRouteRequest
{
    [MaxLength(500)]
    public string? Notes { get; set; }
}

public sealed class RejectExtraordinaryRouteRequest
{
    [Required(ErrorMessage = "Indica el motivo del rechazo."), MinLength(5, ErrorMessage = "Explica el motivo (mínimo 5 caracteres)."), MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record ExtraordinaryRouteEvent(string Stage, string Label, DateTime AtUtc, string? UserName, string? Notes);

public sealed record ExtraordinaryRouteOrder(int OrderId, string? Folio, string Customer, string DeliveryAddress, decimal Weight, string StatusLabel);

public sealed record ExtraordinaryRouteResponse(
    int Id,
    string Folio,
    int LoadId,
    string LoadFolio,
    string Kind,
    string KindLabel,
    string Reason,
    string ReasonLabel,
    string Justification,
    int Priority,
    int? WarehouseId,
    DateTime RouteDate,
    int VehicleId,
    string VehicleName,
    string? DriverUserId,
    string? DriverName,
    string RequestedByUserId,
    string? RequestedByName,
    DateTime RequestedAtUtc,
    string ApprovalStatus,
    string ApprovalLabel,
    DateTime ApprovalDueDate,
    bool RequiresPostApproval,
    bool ApprovalOverdue,
    string? DecidedByName,
    DateTime? DecidedAtUtc,
    string? DecisionNotes,
    bool DecidedAfterDispatch,
    string Stage,
    string StageLabel,
    string LoadStatus,
    decimal TotalWeight,
    decimal? EstimatedKm,
    decimal? TrackedKm,
    IReadOnlyList<ExtraordinaryRouteOrder> Orders,
    IReadOnlyList<ExtraordinaryRouteEvent> Timeline,
    IReadOnlyList<string> AvailableActions);

public sealed record ExtraordinaryReasonRow(string Reason, string Label, int Routes, int Urgent, int Rejected, decimal EstimatedKm, decimal TrackedKm);

/// <summary>Rutas extraordinarias del periodo por motivo, con su costo en kilómetros.</summary>
public sealed record ExtraordinaryRouteReport(
    DateTime From,
    DateTime To,
    int Routes,
    int Extraordinary,
    int Urgent,
    int PendingApproval,
    int Overdue,
    int Rejected,
    decimal EstimatedKm,
    decimal TrackedKm,
    IReadOnlyList<ExtraordinaryReasonRow> ByReason);
