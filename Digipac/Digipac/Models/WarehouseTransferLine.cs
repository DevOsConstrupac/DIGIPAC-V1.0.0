namespace Digipac.Models;

public sealed class WarehouseTransferLine
{
    public int Id { get; set; }

    public int WarehouseTransferId { get; set; }

    public WarehouseTransfer WarehouseTransfer { get; set; } = null!;

    public string PartNumber { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public int? MaterialId { get; set; }
}
