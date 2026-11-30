namespace Digipac.Models;

public sealed class WarehouseStock
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }
    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;
    public decimal QuantityOnHand { get; set; }
    public decimal QuantityReserved { get; set; }

    /// <summary>Despachado hacia este almacén y aún sin confirmar su entrada: ya es inventario del destino, no se vende.</summary>
    public decimal QuantityInTransit { get; set; }
    public decimal AverageUnitCost { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public decimal AvailableQuantity => QuantityOnHand - QuantityReserved;
}
