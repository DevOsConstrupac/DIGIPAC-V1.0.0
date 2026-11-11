namespace LOGAPI_CON.Models;

/// <summary>
/// Tipos de ubicación física. Una unidad siempre debe regresar a una de ellas.
/// </summary>
public static class WarehouseTypes
{
    public const string Warehouse = "Warehouse";
    public const string Branch = "Branch";

    public static readonly IReadOnlyCollection<string> All = [Warehouse, Branch];
}

public sealed class Warehouse
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    /// <summary>Notas libres de la ubicación (horario, referencias de acceso, capacidad…). Opcional.</summary>
    public string? Description { get; set; }

    /// <summary><see cref="WarehouseTypes.Warehouse"/> (almacén) o <see cref="WarehouseTypes.Branch"/> (sucursal).</summary>
    public string Type { get; set; } = WarehouseTypes.Warehouse;

    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsActive { get; set; } = true;
}
