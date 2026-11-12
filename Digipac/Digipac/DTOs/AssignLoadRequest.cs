using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class AssignLoadRequest
{
    [Required]
    public DateTime RouteDate { get; set; }

    [Range(1, int.MaxValue)]
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal o almacén de retorno de la unidad.")]
    public int ReturnWarehouseId { get; set; }

    [Range(1, int.MaxValue)]
    public int? OriginWarehouseId { get; set; }

    [StringLength(50)]
    public string? DriverUserId { get; set; }

    [Required]
    [MinLength(1)]
    public List<ManualLoadOrderRequest> Orders { get; set; } = [];
}

public sealed class ManualLoadOrderRequest
{
    [Range(1, int.MaxValue)]
    public int OrderId { get; set; }

    [Range(1, int.MaxValue)]
    public int Sequence { get; set; }
}
