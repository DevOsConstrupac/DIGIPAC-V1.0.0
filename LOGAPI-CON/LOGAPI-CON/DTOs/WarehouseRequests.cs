using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

/// <summary>Vista administrativa de un almacén/sucursal (incluye inactivos y su uso actual).</summary>
public sealed record WarehouseDetail(
    int Id,
    string Code,
    string Name,
    string Address,
    string? Description,
    string Type,
    decimal? Latitude,
    decimal? Longitude,
    bool IsActive,
    int MaterialsWithStock,
    int PendingReturns);

public sealed class SaveWarehouseRequest
{
    [Required, StringLength(50, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(500, MinimumLength = 5)]
    public string Address { get; set; } = string.Empty;

    /// <summary>Notas opcionales (horario, referencias de acceso, capacidad…).</summary>
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>"Warehouse" (almacén) o "Branch" (sucursal).</summary>
    [Required, RegularExpression("^(Warehouse|Branch)$", ErrorMessage = "El tipo debe ser Warehouse o Branch.")]
    public string Type { get; set; } = "Warehouse";

    [Range(-90, 90)]
    public decimal? Latitude { get; set; }

    [Range(-180, 180)]
    public decimal? Longitude { get; set; }

    public bool IsActive { get; set; } = true;
}
