using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

public sealed class AssignLoadRequest
{
    [Required]
    public DateTime RouteDate { get; set; }

    [Range(1, int.MaxValue)]
    public int VehicleId { get; set; }

    /// <summary>Sucursal o almacén al que la unidad DEBE regresar. Obligatorio.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal o almacén de retorno de la unidad.")]
    public int ReturnWarehouseId { get; set; }

    [Range(1, int.MaxValue)]
    public int? OriginWarehouseId { get; set; }

    /// <summary>Chofer responsable (opcional). Si se indica, solo él ve y opera la carga.</summary>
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
