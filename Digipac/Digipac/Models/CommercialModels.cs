using System.Text.Json.Serialization;

namespace Digipac.Models;

/// <summary>Documento de Ventas estilo Intelisis: Cotización → Pedido/Venta → Factura (CFDI).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<QuoteStatus>))]
public enum QuoteStatus
{
    Draft = 1,
    Converted = 2,
    Expired = 3,
    Cancelled = 4,
}

/// <summary>Tabla COTIZACIONES. Los precios quedan congelados al cotizar y se respetan al convertir en venta.</summary>
public sealed class Quote
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public int WarehouseId { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Draft;

    /// <summary>Día de calendario de negocio (sin zona).</summary>
    public DateTime ValidUntil { get; set; }

    public string? Notes { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public int? ConvertedOrderId { get; set; }
    public DateTime? ConvertedAtUtc { get; set; }
    public List<QuoteLine> Lines { get; set; } = [];
    public byte[] RowVersion { get; set; } = [];

    /// <summary>Prefijo del almacén al cotizar (congelado para la trazabilidad).</summary>
    public string? FolioPrefix { get; set; }

    public string Folio => Digipac.Services.Folios.Build(FolioPrefix, Digipac.Services.FolioTypes.Quote, Id);
}

public sealed class QuoteLine
{
    public int Id { get; set; }
    public int QuoteId { get; set; }
    public int LineNumber { get; set; }
    public int MaterialId { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxRate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<CreditLineRequestStatus>))]
public enum CreditLineRequestStatus
{
    /// <summary>Monto o plazo editados a mano: esperan a Administración / Dirección.</summary>
    Pending = 1,
    Approved = 2,
    Rejected = 3,

    /// <summary>Se aceptó tal cual la sugerencia del sistema: entra en vigor sin autorización.</summary>
    AutoApplied = 4,
}

/// <summary>Tabla SOLICITUDESLINEACREDITO: sugerencia automática y, si se editó, autorización de Dirección.</summary>
public sealed class CreditLineRequest
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int Score { get; set; }
    public bool Eligible { get; set; }
    public decimal SuggestedLimit { get; set; }
    public int SuggestedDays { get; set; }
    public decimal RequestedLimit { get; set; }
    public int RequestedDays { get; set; }
    public CreditLineRequestStatus Status { get; set; }
    public string? Reason { get; set; }
    public string RequestedByUserId { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewNotes { get; set; }
}

/// <summary>Tabla INSUMOSOFICINA: papelería, limpieza y consumibles internos (no se venden ni afectan el inventario comercial).</summary>
public sealed class OfficeSupply
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Papelería";
    public string UnitOfMeasure { get; set; } = "PZA";
    public decimal Quantity { get; set; }
    public decimal MinimumQuantity { get; set; }
    public string? Location { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public static class OfficeSupplyMovementTypes
{
    public const string Entry = "Entry";
    public const string Issue = "Issue";
    public const string Adjustment = "Adjustment";

    /// <summary>Salida del almacén origen por traspaso de insumos.</summary>
    public const string TransferOut = "TransferOut";

    /// <summary>Entrada confirmada en el almacén destino por traspaso de insumos.</summary>
    public const string TransferIn = "TransferIn";

    /// <summary>Sale de la existencia general de la sucursal para surtir a un departamento.</summary>
    public const string SupplyToDepartment = "SupplyToDepartment";

    /// <summary>Entra a la existencia del departamento por resurtimiento.</summary>
    public const string FromWarehouse = "FromWarehouse";
}

/// <summary>Tabla MOVIMIENTOSINSUMOS: entradas, salidas por área y ajustes, con el saldo resultante.</summary>
public sealed class OfficeSupplyMovement
{
    public int Id { get; set; }
    public int OfficeSupplyId { get; set; }
    public string Type { get; set; } = OfficeSupplyMovementTypes.Entry;
    public decimal Quantity { get; set; }
    public decimal Balance { get; set; }
    public string? Area { get; set; }
    public string? Notes { get; set; }

    /// <summary>Almacén del movimiento (null en movimientos anteriores a la Etapa 3).</summary>
    public int? WarehouseId { get; set; }
    public int? WarehouseTransferId { get; set; }

    /// <summary>Departamento del movimiento (Etapa 4) y solicitud de resurtimiento que lo originó.</summary>
    public int? DepartmentId { get; set; }
    public int? OfficeSupplyRequestId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
