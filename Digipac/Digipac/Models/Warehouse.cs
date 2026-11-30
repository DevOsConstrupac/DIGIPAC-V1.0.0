namespace Digipac.Models;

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

    /// <summary>Prefijo único (2–5) de los folios del almacén: MER-VENTA-000123, MER-TR-000045, MER-MOV-000981.</summary>
    public string? FolioPrefix { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    public string? City { get; set; }

    public string? State { get; set; }

    public string? PostalCode { get; set; }

    public string? Description { get; set; }

    public string Type { get; set; } = WarehouseTypes.Warehouse;

    /// <summary>WGS84 con 8 decimales (≈ 1.1 mm).</summary>
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Serie de las facturas de ingreso emitidas por la sucursal (si no hay, la de la empresa).</summary>
    public string? InvoiceSerie { get; set; }

    /// <summary>Almacén principal de la sucursal (surtido y salida de rutas); null = la propia sucursal.</summary>
    public int? MainWarehouseId { get; set; }
}
