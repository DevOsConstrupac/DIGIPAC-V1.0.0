using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class ReturnVehicleRequest
{
    [Range(1, int.MaxValue)]
    public int? ReturnWarehouseId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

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
