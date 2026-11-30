using System.Text.Json.Serialization;
using Digipac.Services;

namespace Digipac.Models;

[JsonConverter(typeof(JsonStringEnumConverter<QuarantineStatus>))]
public enum QuarantineStatus
{
    Pending = 1,

    /// <summary>Revisado y en buen estado: regresa a existencia.</summary>
    Restocked = 2,

    /// <summary>Merma: se da de baja (nunca regresó a existencia).</summary>
    WrittenOff = 3,

    /// <summary>Se devolvió físicamente al proveedor (referencia de su nota o guía).</summary>
    ReturnedToSupplier = 4,
}

/// <summary>
/// Tabla CUARENTENA: material dañado devuelto por un cliente. No forma parte de la existencia disponible hasta que se
/// revisa: regresa a existencia, se da de baja como merma o se devuelve al proveedor.
/// </summary>
public sealed class QuarantineItem
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }
    public int MaterialId { get; set; }
    public int? SalesReturnLineId { get; set; }
    public SalesReturnLine? SalesReturnLine { get; set; }
    public decimal Quantity { get; set; }

    /// <summary>Costo promedio al momento de entrar (para valuar la merma o el regreso a existencia).</summary>
    public decimal UnitCost { get; set; }

    public string Reason { get; set; } = string.Empty;
    public QuarantineStatus Status { get; set; } = QuarantineStatus.Pending;
    public string? ResolutionNotes { get; set; }
    public string? ResolvedByUserId { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

[JsonConverter(typeof(JsonStringEnumConverter<SupplierReturnStatus>))]
public enum SupplierReturnStatus
{
    /// <summary>Capturada; espera la segunda autorización.</summary>
    Requested = 1,

    /// <summary>Autorizada: salió del almacén y genera saldo a favor.</summary>
    Approved = 2,

    /// <summary>Saldo a favor aplicado o reembolsado por completo.</summary>
    Settled = 3,
    Cancelled = 4,
}

[JsonConverter(typeof(JsonStringEnumConverter<SupplierReturnSettlementKind>))]
public enum SupplierReturnSettlementKind
{
    /// <summary>Nota de crédito del proveedor aplicada contra una factura por pagar.</summary>
    ApplyToInvoice = 1,

    /// <summary>El proveedor devuelve el dinero: entra a una cuenta de tesorería.</summary>
    Refund = 2,
}

/// <summary>
/// Tabla DEVOLUCIONESPROVEEDOR ({PREFIJO}-DPR-000000): material de una recepción ya facturada que se regresa al
/// proveedor. Doble autorización (quien la captura no la autoriza); al autorizarse sale del kárdex (SupplierReturn) al
/// costo de la recepción y genera saldo a favor (cargo a 201.01 contra 115.01). Solo MXN en esta etapa.
/// </summary>
public sealed class SupplierReturn
{
    public int Id { get; set; }
    public string? FolioPrefix { get; set; }
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public int WarehouseId { get; set; }
    public int PurchaseReceiptId { get; set; }
    public PurchaseReceipt PurchaseReceipt { get; set; } = null!;
    public string Reason { get; set; } = string.Empty;
    public SupplierReturnStatus Status { get; set; } = SupplierReturnStatus.Requested;
    public string Currency { get; set; } = Currencies.Mxn;

    /// <summary>Saldo a favor total (costo de recepción × cantidad) y lo ya aplicado o reembolsado.</summary>
    public decimal CreditAmount { get; set; }
    public decimal SettledAmount { get; set; }

    public string RequestedByUserId { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; }
    public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? CancelledByUserId { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    public List<SupplierReturnLine> Lines { get; set; } = [];
    public List<SupplierReturnSettlement> Settlements { get; set; } = [];
    public byte[] RowVersion { get; set; } = [];

    public string Folio => Folios.Build(FolioPrefix, FolioTypes.SupplierReturn, Id);
    public decimal OpenCredit => CreditAmount - SettledAmount;
}

/// <summary>Tabla PARTIDASDEVOLUCIONPROVEEDOR: lo que se regresa de cada partida de la recepción.</summary>
public sealed class SupplierReturnLine
{
    public int Id { get; set; }
    public int SupplierReturnId { get; set; }
    public int PurchaseReceiptLineId { get; set; }
    public int MaterialId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCostMxn { get; set; }
    public decimal TotalMxn { get; set; }
    public long? InventoryMovementId { get; set; }
}

/// <summary>Tabla APLICACIONESDEVOLUCIONPROVEEDOR: cómo se consumió el saldo a favor (contra factura o reembolso).</summary>
public sealed class SupplierReturnSettlement
{
    public int Id { get; set; }
    public int SupplierReturnId { get; set; }
    public SupplierReturnSettlementKind Kind { get; set; }
    public int? SupplierInvoiceId { get; set; }
    public int? TreasuryMovementId { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Folio o UUID de la nota de crédito del proveedor, o referencia del depósito.</summary>
    public string? Reference { get; set; }

    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
