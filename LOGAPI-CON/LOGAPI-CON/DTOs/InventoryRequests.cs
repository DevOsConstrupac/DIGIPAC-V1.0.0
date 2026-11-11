using System.ComponentModel.DataAnnotations;
using LOGAPI_CON.Models;

namespace LOGAPI_CON.DTOs;

public sealed class CreateMaterialRequest
{
    [Required, StringLength(100)] public string SourceKey { get; set; } = string.Empty;
    [StringLength(100)] public string? PartNumber { get; set; }
    [StringLength(100)] public string? Barcode { get; set; }
    [Required, StringLength(150)] public string Group { get; set; } = string.Empty;
    [StringLength(150)] public string? Brand { get; set; }
    [Required, StringLength(500)] public string Description { get; set; } = string.Empty;
    [Required, StringLength(50)] public string UnitOfMeasure { get; set; } = string.Empty;
    [StringLength(10)] public string Currency { get; set; } = "MXN";
    [Range(typeof(decimal), "0", "999999999999")] public decimal UnitCost { get; set; }
    [Range(typeof(decimal), "0", "999999999999")] public decimal SuggestedPrice { get; set; }
    [Range(typeof(decimal), "0", "100")] public decimal TaxRate { get; set; }
    [StringLength(50)] public string? SatCode { get; set; }
    [Range(typeof(decimal), "0", "999999999999")] public decimal? WeightKg { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsService { get; set; }
    public bool IsFinishedProduct { get; set; }
    public bool IsPurchasable { get; set; }
    public bool IsSellable { get; set; } = true;
    public bool IsInventoryTracked { get; set; } = true;
    [Range(typeof(decimal), "0", "999999999999")] public decimal MinimumStock { get; set; }
    [Range(typeof(decimal), "0", "999999999999")] public decimal ReorderPoint { get; set; }
    [Range(typeof(decimal), "0", "999999999999")] public decimal MaximumStock { get; set; }
}

public sealed class MarkMaterialObsoleteRequest
{
    [Required(ErrorMessage = "Indica el motivo de la baja."), StringLength(300, MinimumLength = 5, ErrorMessage = "El motivo debe tener entre 5 y 300 caracteres.")]
    public string Reason { get; set; } = string.Empty;
}

public sealed class InventoryAdjustmentRequest
{
    [Range(1, int.MaxValue)] public int WarehouseId { get; set; }
    [Range(1, int.MaxValue)] public int MaterialId { get; set; }
    public InventoryMovementType MovementType { get; set; }
    [Range(typeof(decimal), "0.001", "999999999999")] public decimal Quantity { get; set; }
    [Range(typeof(decimal), "0", "999999999999")] public decimal UnitCost { get; set; }
    [StringLength(500)] public string? Notes { get; set; }
}

public sealed record InventoryDashboardResponse(
    IReadOnlyList<InventoryDashboardMaterialResponse> Materials,
    int TotalMaterials,
    int BelowMinimum,
    int NearMinimum,
    int AboveMaximum,
    decimal TotalInventoryValue);

public sealed record InventoryDashboardMaterialResponse(
    int MaterialId,
    string SourceKey,
    string Description,
    string UnitOfMeasure,
    decimal AvailableQuantity,
    decimal QuantityOnHand,
    decimal QuantityReserved,
    decimal MinimumStock,
    decimal ReorderPoint,
    decimal MaximumStock,
    decimal AverageUnitCost,
    decimal InventoryValue,
    string Status);
