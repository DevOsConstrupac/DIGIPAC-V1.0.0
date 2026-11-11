namespace LOGAPI_CON.DTOs;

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
    DateTime UpdatedAtUtc);
