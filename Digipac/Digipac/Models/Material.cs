namespace Digipac.Models;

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

    /// <summary>Tasa de IEPS en porcentaje; 0 para materiales de construcción.</summary>
    public decimal IepsRate { get; set; }

    /// <summary>c_ClaveProdServ del SAT; sin ella se factura con 01010101.</summary>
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

    public bool IsObsolete { get; set; }
    public DateTime? ObsoletedAtUtc { get; set; }
    public string? ObsoletedByUserId { get; set; }
    public string? ObsoleteReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
