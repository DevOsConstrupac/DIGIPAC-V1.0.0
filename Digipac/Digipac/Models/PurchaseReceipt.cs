namespace Digipac.Models;

/// <summary>
/// Tabla RECEPCIONESCOMPRA: cada entrada física de mercancía contra una orden de compra ({PREFIJO}-REC-000000).
/// Lo aceptado entra al kárdex (PurchaseReceipt, referencia = la OC) al costo real convertido a MXN; lo rechazado se
/// regresa en el andén y no mueve inventario. Genera la provisión 115.01 / 201.02 (recepciones por facturar) que la
/// factura del proveedor reclasifica a 201.01 (etapa 2).
/// </summary>
public sealed class PurchaseReceipt
{
    public int Id { get; set; }

    public int PurchaseOrderId { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public int? SupplierId { get; set; }

    public int WarehouseId { get; set; }

    /// <summary>Prefijo del almacén al registrar la recepción (congelado para la trazabilidad).</summary>
    public string? FolioPrefix { get; set; }

    /// <summary>Remisión o factura que acompañó a la mercancía.</summary>
    public string? SupplierDocument { get; set; }

    public string Currency { get; set; } = Currencies.Mxn;

    public decimal ExchangeRate { get; set; } = 1m;

    /// <summary>Order: se tomó el tipo de cambio estimado de la OC; Receipt: se capturó al recibir.</summary>
    public string ExchangeRateSource { get; set; } = ExchangeRateSources.Order;

    /// <summary>Importe aceptado en la moneda del documento.</summary>
    public decimal Subtotal { get; set; }

    /// <summary>Importe aceptado en MXN: monto de la provisión 201.02.</summary>
    public decimal SubtotalMxn { get; set; }

    /// <summary>Motivo cuando algún costo real difiere del de la OC más allá de la tolerancia.</summary>
    public string? CostVarianceReason { get; set; }

    public string? Notes { get; set; }

    public string ReceivedByUserId { get; set; } = string.Empty;

    public DateTime ReceivedAtUtc { get; set; }

    public List<PurchaseReceiptLine> Lines { get; set; } = [];

    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.PurchaseReceipt, Id);
}

/// <summary>Tabla PARTIDASRECEPCION: lo entregado por partida, lo aceptado, lo rechazado y la trazabilidad del costo.</summary>
public sealed class PurchaseReceiptLine
{
    public int Id { get; set; }

    public int PurchaseReceiptId { get; set; }

    public PurchaseReceipt PurchaseReceipt { get; set; } = null!;

    public int PurchaseOrderLineId { get; set; }

    public int LineNumber { get; set; }

    public int? MaterialId { get; set; }

    public string PartNumber { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Lo que llegó al andén (aceptado + rechazado).</summary>
    public decimal DeliveredQuantity { get; set; }

    /// <summary>Lo que entra al almacén y abona a lo recibido de la OC.</summary>
    public decimal AcceptedQuantity { get; set; }

    /// <summary>Lo que se regresa al transportista: no mueve inventario y sigue pendiente en la OC.</summary>
    public decimal RejectedQuantity { get; set; }

    public string? RejectionReason { get; set; }

    /// <summary>Costo unitario pactado en la OC (moneda del documento).</summary>
    public decimal OrderedUnitCost { get; set; }

    /// <summary>Costo unitario real (moneda del documento).</summary>
    public decimal UnitCost { get; set; }

    /// <summary>Costo unitario real en MXN (UnitCost × tipo de cambio): es el que entra al kárdex.</summary>
    public decimal UnitCostMxn { get; set; }

    public decimal TotalCostMxn { get; set; }

    /// <summary>(Real − pactado) / pactado × 100.</summary>
    public decimal CostVariancePercent { get; set; }

    /// <summary>Costo promedio del almacén antes y después de la entrada (null si el material no lleva inventario).</summary>
    public decimal? PreviousAverageCost { get; set; }

    public decimal? NewAverageCost { get; set; }

    public bool IsInventoryTracked { get; set; }

    /// <summary>Movimiento del kárdex que generó la partida (null si no lleva inventario o todo se rechazó).</summary>
    public long? InventoryMovementId { get; set; }
}

public static class ExchangeRateSources
{
    public const string Order = "Order";
    public const string Receipt = "Receipt";
}
