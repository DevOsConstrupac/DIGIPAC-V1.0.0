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

    /// <summary>Insumo de oficina (traspasos Kind = OfficeSupply).</summary>
    public int? OfficeSupplyId { get; set; }

    /// <summary>Cantidad que salió del origen al despachar.</summary>
    public decimal? ShippedQuantity { get; set; }

    /// <summary>Cantidad real confirmada en el destino.</summary>
    public decimal? ReceivedQuantity { get; set; }

    /// <summary>Costo promedio del origen al despachar (la entrada se valúa igual).</summary>
    public decimal? UnitCost { get; set; }

    public string? DiscrepancyNotes { get; set; }
}
