using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class PlanRouteRequest
{
    [Required]
    public DateTime Date { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal o almacén de retorno de las unidades.")]
    public int ReturnWarehouseId { get; set; }

    [Range(1, int.MaxValue)]
    public int? OriginWarehouseId { get; set; }

    /// <summary>Solo estos pedidos (los elegidos en Logística). Vacío = todos los pendientes de ruteo.</summary>
    [MaxLength(200, ErrorMessage = "Selecciona como máximo 200 pedidos por planeación.")]
    public List<int>? OrderIds { get; set; }

    /// <summary>Solo pedidos de esta zona de ruteo: N (Norte), E (Oriente), S (Sur), O (Poniente) o CENTRO.</summary>
    [RegularExpression("^(N|E|S|O|CENTRO)$", ErrorMessage = "Zona logística inválida.")]
    public string? Zone { get; set; }
}

/// <summary>Pedido pendiente de ruteo, con su zona logística y el diagnóstico de sus coordenadas.</summary>
public sealed record PendingRouteOrder(
    int Id,
    string? ExternalFolio,
    string Customer,
    string DeliveryAddress,
    string Sector,
    decimal Weight,
    bool IsPriority,
    int PriorityLevel,
    DateTime? ScheduledDate,
    decimal? Latitude,
    decimal? Longitude,
    string Zone,
    string ZoneName,
    string? CoordinateProblem,
    int? SalesWarehouseId,
    int? ConsolidationId = null,
    string? ConsolidationFolio = null);
