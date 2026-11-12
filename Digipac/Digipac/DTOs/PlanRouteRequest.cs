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
}
