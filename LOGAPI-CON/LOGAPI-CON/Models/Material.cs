namespace LOGAPI_CON.Models;

/// <summary>
/// Catálogo maestro de materiales, productos y servicios comercializados por la empresa.
/// </summary>
public sealed class Material
{
    public int Id { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public string PartNumber { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string Group { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string Description { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty;
    public string Currency { get; set; } = "MXN";
    public decimal UnitCost { get; set; }
    public decimal SuggestedPrice { get; set; }
    public decimal TaxRate { get; set; }
    public string? SatCode { get; set; }
    public decimal? WeightKg { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsService { get; set; }
    public bool IsFinishedProduct { get; set; }
    public bool IsPurchasable { get; set; }
    public bool IsSellable { get; set; }
    public bool IsInventoryTracked { get; set; }
    public decimal MinimumStock { get; set; }
    public decimal ReorderPoint { get; set; }
    public decimal MaximumStock { get; set; }

    /// <summary>
    /// Material descontinuado (ya no se le compra al proveedor). Se oculta del catálogo de venta y de
    /// compras, pero conserva existencias, kardex, precios e historial para poder reincorporarlo.
    /// </summary>
    public bool IsObsolete { get; set; }
    public DateTime? ObsoletedAtUtc { get; set; }
    public string? ObsoletedByUserId { get; set; }
    public string? ObsoleteReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
