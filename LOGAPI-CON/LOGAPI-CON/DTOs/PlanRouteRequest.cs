using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

/// <summary>
/// Parámetros para generar una planificación automática de rutas.
/// </summary>
public sealed class PlanRouteRequest
{
    [Required]
    public DateTime Date { get; set; }

    /// <summary>Sucursal o almacén al que deben regresar TODAS las unidades de esta planeación. Obligatorio.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la sucursal o almacén de retorno de las unidades.")]
    public int ReturnWarehouseId { get; set; }

    /// <summary>Punto de salida. Si se omite, las unidades salen del destino de retorno (viaje redondo).</summary>
    [Range(1, int.MaxValue)]
    public int? OriginWarehouseId { get; set; }
}
