namespace LOGAPI_CON.Models;

public sealed class PurchaseOrderLine
{
    public int Id { get; set; }

    public int PurchaseOrderId { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public int LineNumber { get; set; }

    public string PartNumber { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public decimal TotalCost { get; set; }

    /// <summary>Material del catálogo. Las líneas antiguas pueden no tenerlo (se resuelve por número de parte).</summary>
    public int? MaterialId { get; set; }

    /// <summary>Cantidad ya recibida en almacén (permite recepciones parciales).</summary>
    public decimal ReceivedQuantity { get; set; }
}
