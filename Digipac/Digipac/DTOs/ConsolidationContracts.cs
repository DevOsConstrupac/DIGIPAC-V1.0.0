using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class CreateConsolidationRequest
{
    [Required, MinLength(2, ErrorMessage = "Un consolidado agrupa al menos 2 pedidos.")]
    public List<int> OrderIds { get; set; } = [];

    /// <summary>Fecha de ruta; si se omite, hoy.</summary>
    public DateTime? RouteDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public sealed class ApplyConsolidationSuggestionRequest
{
    public DateTime? Date { get; set; }
    public int? WarehouseId { get; set; }

    [RegularExpression("^(N|E|S|O|CENTRO|SIN-ZONA)$", ErrorMessage = "Zona logística inválida.")]
    public string? Zone { get; set; }

    /// <summary>Claves de los grupos sugeridos que se aceptan; vacío = todos.</summary>
    public List<string>? GroupKeys { get; set; }
}

public sealed class ConsolidationDecisionRequest
{
    [Required(ErrorMessage = "Indica el motivo."), MinLength(3), MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record ConsolidationOrderResponse(
    int OrderId,
    string? Folio,
    string Customer,
    string DeliveryAddress,
    decimal Weight,
    string Status,
    string StatusLabel,
    DateTime AddedAtUtc,
    string AddedByUserId,
    DateTime? RemovedAtUtc,
    string? RemovalReason);

public sealed record ConsolidationResponse(
    int Id,
    string Folio,
    int? WarehouseId,
    DateTime RouteDate,
    string Zone,
    string ZoneName,
    string Reason,
    string ReasonLabel,
    string Customer,
    string DeliveryAddress,
    decimal? Latitude,
    decimal? Longitude,
    decimal TotalWeight,
    string Status,
    string Stage,
    string StageLabel,
    int? LoadId,
    string? LoadFolio,
    string? Notes,
    DateTime CreatedAtUtc,
    string CreatedByUserId,
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    IReadOnlyList<ConsolidationOrderResponse> Orders,
    IReadOnlyList<string> AvailableActions);

public sealed record SuggestedOrder(int OrderId, string? Folio, string Customer, string DeliveryAddress, decimal Weight, bool IsPriority, int PriorityLevel);

/// <summary>Parada consolidada propuesta (o ya existente, con <see cref="ConsolidationId"/>).</summary>
public sealed record SuggestedGroup(
    string Key,
    int? ConsolidationId,
    string? ConsolidationFolio,
    string Reason,
    string ReasonLabel,
    string Zone,
    string ZoneName,
    int? WarehouseId,
    string Customer,
    string DeliveryAddress,
    decimal Weight,
    double MaxDistanceMeters,
    IReadOnlyList<SuggestedOrder> Orders);

/// <summary>Carga propuesta: una unidad, una zona, paradas (consolidadas o sueltas) que caben en su capacidad.</summary>
public sealed record ProposedLoad(
    int VehicleId,
    string VehicleName,
    decimal Capacity,
    string Zone,
    string ZoneName,
    decimal Weight,
    decimal UtilizationPercent,
    int Stops,
    int Orders,
    IReadOnlyList<string> StopLabels,
    IReadOnlyList<int> OrderIds);

public sealed record ConsolidationSuggestionResponse(
    DateTime Date,
    int RadiusMeters,
    int OrdersConsidered,
    int StopsBefore,
    int StopsAfter,
    IReadOnlyList<SuggestedGroup> Groups,
    IReadOnlyList<ProposedLoad> Loads,
    IReadOnlyList<int> UnassignedOrderIds,
    IReadOnlyList<string> Notes);
