namespace Digipac.Models;

/// <summary>
/// Tabla EXISTENCIASINSUMOS: existencia de cada insumo de oficina por almacén/sucursal (Etapa 3). La Etapa 4 agrega el
/// departamento. <c>OfficeSupply.Quantity</c> se mantiene como el total de todos los almacenes.
/// </summary>
public sealed class OfficeSupplyStock
{
    public int Id { get; set; }
    public int OfficeSupplyId { get; set; }
    public OfficeSupply OfficeSupply { get; set; } = null!;
    public int WarehouseId { get; set; }

    /// <summary>Departamento dueño de esta existencia (Etapa 4); null = existencia general de la sucursal (bodega).</summary>
    public int? DepartmentId { get; set; }

    public decimal Quantity { get; set; }

    /// <summary>Despachado hacia este almacén y aún sin confirmar su entrada.</summary>
    public decimal QuantityInTransit { get; set; }

    /// <summary>En o debajo del mínimo: «hace falta».</summary>
    public decimal MinimumQuantity { get; set; }

    /// <summary>En o debajo del punto de reorden (y arriba del mínimo): «por agotarse».</summary>
    public decimal ReorderPoint { get; set; }

    /// <summary>Nivel al que se resurte (la solicitud sugerida completa hasta aquí).</summary>
    public decimal TargetQuantity { get; set; }

    public string? Location { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public static class InventoryFindingScopes
{
    public const string Inventory = "Inventory";
    public const string OfficeSupply = "OfficeSupply";
}

public static class InventoryFindingSources
{
    public const string Transfer = "Transfer";
    public const string Audit = "Audit";
    public const string Manual = "Manual";
}

public static class InventoryFindingStatuses
{
    public const string Open = "Open";
    public const string InReview = "InReview";
    public const string Resolved = "Resolved";
    public const string Dismissed = "Dismissed";
}

public static class InventoryFindingSeverities
{
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
}

/// <summary>
/// Tabla HALLAZGOS: diferencias y observaciones para investigación y seguimiento, por sucursal e inventario
/// (mercancía o insumos). En la Etapa 3 los genera la confirmación de un traspaso con diferencias; la Etapa 5 agrega
/// los de auditorías/conteos y la captura manual.
/// </summary>
public sealed class InventoryFinding
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }

    /// <summary>Inventory u OfficeSupply.</summary>
    public string Scope { get; set; } = InventoryFindingScopes.Inventory;

    /// <summary>Transfer, Audit o Manual.</summary>
    public string Source { get; set; } = InventoryFindingSources.Manual;
    public int? SourceId { get; set; }
    public string? SourceFolio { get; set; }

    public int? MaterialId { get; set; }
    public int? OfficeSupplyId { get; set; }
    public decimal? ExpectedQuantity { get; set; }
    public decimal? ActualQuantity { get; set; }
    public decimal? Difference { get; set; }

    public string Severity { get; set; } = InventoryFindingSeverities.Medium;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = InventoryFindingStatuses.Open;
    public string? AssignedUserId { get; set; }

    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public string? ResolvedByUserId { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public string? ResolutionNotes { get; set; }

    /// <summary>Prefijo del almacén al levantar el hallazgo (congelado).</summary>
    public string? FolioPrefix { get; set; }

    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.Finding, Id);
}
