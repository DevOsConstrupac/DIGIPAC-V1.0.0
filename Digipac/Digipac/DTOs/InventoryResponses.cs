namespace Digipac.DTOs;

public sealed record WarehouseStockResponse(
    int Id,
    int WarehouseId,
    int MaterialId,
    string MaterialDescription,
    string UnitOfMeasure,
    decimal QuantityOnHand,
    decimal QuantityReserved,
    decimal AvailableQuantity,
    decimal AverageUnitCost,
    DateTime UpdatedAtUtc,
    decimal QuantityInTransit = 0m);
