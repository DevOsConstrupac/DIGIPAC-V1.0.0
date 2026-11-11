using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

public sealed class ReturnVehicleRequest
{
    /// <summary>
    /// Sucursal o almacén de llegada. Si se omite se usa el destino planeado en el ruteo.
    /// Si difiere del planeado, <see cref="Notes"/> es obligatorio.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int? ReturnWarehouseId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>Compatibilidad con clientes anteriores: se trata como <see cref="Notes"/>.</summary>
    [StringLength(300)]
    public string? ReturnLocation
    {
        get => null;
        set
        {
            if (string.IsNullOrWhiteSpace(Notes))
            {
                Notes = value;
            }
        }
    }

    [Range(-90, 90)]
    public decimal? ReturnLatitude { get; set; }

    [Range(-180, 180)]
    public decimal? ReturnLongitude { get; set; }
}
