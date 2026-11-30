using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

// ---- Cotizaciones

public sealed class QuoteLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un material de la lista.")] public int MaterialId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999", ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Quantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El precio no puede ser negativo.")] public decimal? UnitPrice { get; set; }
    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El descuento no puede ser negativo.")] public decimal? DiscountAmount { get; set; }
}

public sealed class CreateQuoteRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el cliente de la cotización.")] public int CustomerId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén o sucursal.")] public int WarehouseId { get; set; }
    [Range(1, 90, ErrorMessage = "La vigencia va de 1 a 90 días.")] public int ValidDays { get; set; } = 15;
    [StringLength(1000)] public string? Notes { get; set; }

    [MinLength(1, ErrorMessage = "Agrega al menos un material."), MaxLength(100, ErrorMessage = "Una cotización admite hasta 100 partidas.")]
    public List<QuoteLineRequest> Lines { get; set; } = [];
}

public sealed record QuoteLineResponse(
    int LineNumber, int MaterialId, string SourceKey, string Description, string UnitOfMeasure, decimal Quantity, decimal UnitPrice,
    decimal DiscountAmount, decimal TaxRate, decimal Subtotal, decimal TaxAmount, decimal Total, decimal? AvailableInWarehouse);

public sealed record QuoteResponse(
    int Id, string Folio, int CustomerId, string CustomerName, string? CustomerPhone, int WarehouseId, string Status, DateTime ValidUntil,
    bool IsExpired, string? Notes, decimal Subtotal, decimal DiscountAmount, decimal TaxAmount, decimal Total, DateTime CreatedAtUtc,
    string CreatedByUserId, int? ConvertedOrderId, string? ConvertedOrderFolio, int? InvoiceId, string? InvoiceStatus, string? InvoiceUuid,
    IReadOnlyList<QuoteLineResponse> Lines);

/// <summary>Convierte la cotización en venta: entrega y cobro; cantidades y precios salen de la cotización.</summary>
public sealed class ConvertQuoteRequest : DeliveryOrderFieldsRequest
{
    [StringLength(20)] public string? CustomerPhone { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una opción válida de la lista.")] public int? DestinationWarehouseId { get; set; }
    [Required] public SalesPaymentRequest Payment { get; set; } = new();

    /// <summary>Forma de surtido por material (Reserve, Transfer o Purchase); sin dato, Reserve.</summary>
    public List<SalesOrderLineRequest> Fulfillment { get; set; } = [];
}

// ---- Clientes: catálogo, clasificación, buró y línea de crédito

public sealed record CustomerDirectoryItem(
    int Id, string CustomerCode, string LegalName, string? TaxId, string ContactName, string Phone, string Email, string DefaultDeliveryAddress,
    string? DefaultSector, bool IsActive, int SalesLast180Days, decimal AmountLast180Days, DateTime? LastSaleAtUtc, bool IsFrequent,
    string ClassificationSource, string? FrequencyOverrideReason, bool IsCreditCandidate, decimal? CreditLimit, int CreditDays,
    decimal OpenBalance, int? LastBureauScore, DateTime? LastBureauAtUtc, int? PendingCreditRequestId);

public sealed class UpdateCustomerRequest
{
    [Required(ErrorMessage = "La razón social es obligatoria."), StringLength(250)] public string LegalName { get; set; } = string.Empty;
    [StringLength(200)] public string? ContactName { get; set; }
    [StringLength(50)] public string? Phone { get; set; }
    [StringLength(200), EmailAddress(ErrorMessage = "El correo no es válido.")] public string? Email { get; set; }
    [StringLength(500)] public string? DefaultDeliveryAddress { get; set; }
    [StringLength(100)] public string? DefaultSector { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Alta rápida desde Clientes o Ventas. Solo la razón social es obligatoria; sin RFC el cliente factura como público en
/// general. Con RFC se exigen régimen y CP fiscal (uso de CFDI por omisión G03) para que la venta pueda timbrar.
/// El crédito no se captura aquí: pasa por la solicitud de línea y la autorización de Dirección.
/// </summary>
public sealed class CreateCustomerRequest
{
    [Required(ErrorMessage = "La razón social o nombre es obligatorio."), StringLength(250)] public string LegalName { get; set; } = string.Empty;
    /// <summary>Clave del sistema anterior (migración). Vacía = se genera.</summary>
    [StringLength(50)] public string? CustomerCode { get; set; }
    [StringLength(13)] public string? TaxId { get; set; }
    [StringLength(3)] public string? FiscalRegime { get; set; }
    [StringLength(5)] public string? FiscalPostalCode { get; set; }
    [StringLength(4)] public string? CfdiUse { get; set; }
    [StringLength(200)] public string? ContactName { get; set; }
    [StringLength(50)] public string? Phone { get; set; }
    [StringLength(200), EmailAddress(ErrorMessage = "El correo no es válido.")] public string? Email { get; set; }
    [StringLength(500)] public string? DefaultDeliveryAddress { get; set; }
    [StringLength(100)] public string? DefaultSector { get; set; }
}

public sealed class ReclassifyCustomerRequest
{
    /// <summary>true = frecuente, false = no frecuente, null = volver a la clasificación automática.</summary>
    public bool? IsFrequent { get; set; }

    [StringLength(300)] public string? Reason { get; set; }
}

public sealed record CustomerHistorySummary(
    int Sales12Months, decimal Purchased12Months, decimal AverageMonthlyPurchases, int ReceivablesPaid, decimal PaidOnTimePercent,
    decimal OpenBalance, decimal OverdueBalance, int MaxDaysOverdue);

public sealed record CreditSuggestion(bool Eligible, decimal SuggestedLimit, int SuggestedDays, IReadOnlyList<string> Reasons);

/// <summary>
/// Reporte para fijar la línea de crédito: historial crediticio ENTREGADO por el cliente (vigente) + comportamiento interno.
/// Ya no se consulta el buró. Score null = el documento no lo traía (decide el dictamen). CreditHistory null = sin historial vigente.
/// </summary>
public sealed record CreditReportResponse(
    int CustomerId, string CustomerName, string? Rfc, int? Score, string ScoreBand, string Risk, int MinimumScore,
    CreditHistoryResponse? CreditHistory, decimal ExternalDebt, CustomerHistorySummary History, CreditSuggestion Suggestion,
    decimal? CurrentCreditLimit, int CurrentCreditDays, bool CurrentIsCandidate, DateTime GeneratedAtUtc);

public sealed class RequestCreditLineRequest
{
    /// <summary>Vacío = aceptar la sugerencia (entra en vigor sola). Distinto de la sugerencia = Pendiente de validación.</summary>
    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El monto no puede ser negativo.")] public decimal? Limit { get; set; }

    [Range(0, 180, ErrorMessage = "El plazo va de 0 a 180 días.")] public int? Days { get; set; }
    [StringLength(500)] public string? Reason { get; set; }
}

public sealed class ReviewCreditLineRequest
{
    [StringLength(500)] public string? Notes { get; set; }
}

public sealed record CreditLineRequestResponse(
    int Id, int CustomerId, string CustomerName, int Score, bool Eligible, decimal SuggestedLimit, int SuggestedDays, decimal RequestedLimit,
    int RequestedDays, string Status, string? Reason, string RequestedByUserId, DateTime RequestedAtUtc, string? ReviewedByUserId,
    DateTime? ReviewedAtUtc, string? ReviewNotes);

// ---- Inventario: baja masiva, auditoría e insumos de oficina

public sealed class BulkDeleteMaterialsRequest
{
    public List<int> MaterialIds { get; set; } = [];
    [StringLength(150)] public string? Group { get; set; }
    public bool AllMaterials { get; set; }

    /// <summary>Debe escribirse ELIMINAR (salvo en vista previa).</summary>
    [StringLength(20)] public string? Confirmation { get; set; }

    public bool DryRun { get; set; } = true;
}

public sealed record BulkDeleteBlockedItem(int MaterialId, string SourceKey, string Reason);

public sealed record BulkDeleteMaterialsResponse(
    int Requested, int Deleted, int Deactivated, int Blocked, bool DryRun, IReadOnlyList<BulkDeleteBlockedItem> BlockedItems);

public sealed record InventoryAuditRow(
    int WarehouseId, string WarehouseName, int MaterialId, string SourceKey, string Description, string UnitOfMeasure, decimal OnHand,
    decimal Reserved, decimal Available, decimal MinimumStock, decimal AverageUnitCost, decimal StockValue, DateTime? LastMovementAtUtc,
    string? LastMovementType, string? LastMovementUserId, int MovementsInPeriod, decimal EntriesInPeriod, decimal ExitsInPeriod,
    decimal? LedgerBalance, IReadOnlyList<string> Findings);

public sealed record InventoryAuditResponse(
    DateTime From, DateTime To, DateTime GeneratedAtUtc, int Items, int ItemsWithFindings, decimal TotalValue, IReadOnlyList<InventoryAuditRow> Rows);

public sealed class UpsertOfficeSupplyRequest
{
    [Required(ErrorMessage = "La clave es obligatoria."), StringLength(50)] public string Code { get; set; } = string.Empty;
    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(200)] public string Name { get; set; } = string.Empty;
    [StringLength(80)] public string Category { get; set; } = "Papelería";
    [StringLength(30)] public string UnitOfMeasure { get; set; } = "PZA";
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "El mínimo no puede ser negativo.")] public decimal MinimumQuantity { get; set; }
    [StringLength(150)] public string? Location { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class OfficeSupplyMovementRequest
{
    [Required, RegularExpression("^(Entry|Issue|Adjustment)$", ErrorMessage = "El movimiento es Entry, Issue o Adjustment.")]
    public string Type { get; set; } = "Entry";

    /// <summary>Entry/Issue: cantidad positiva. Adjustment: nuevo saldo contado.</summary>
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "La cantidad no puede ser negativa.")] public decimal Quantity { get; set; }

    [StringLength(100)] public string? Area { get; set; }
    [StringLength(300)] public string? Notes { get; set; }

    /// <summary>Almacén del movimiento; vacío = existencia sin almacén asignado (comportamiento anterior a la Etapa 3).</summary>
    [Range(1, int.MaxValue)] public int? WarehouseId { get; set; }
}

public sealed record OfficeSupplyStockResponse(
    int WarehouseId, string? WarehouseName, decimal Quantity, decimal QuantityInTransit, decimal MinimumQuantity, string? Location, bool IsLow);

/// <param name="Quantity">Total (sin almacén + almacenes, incluido lo que viaja) o, filtrado por almacén, la existencia de ese almacén.</param>
public sealed record OfficeSupplyResponse(
    int Id, string Code, string Name, string Category, string UnitOfMeasure, decimal Quantity, decimal MinimumQuantity, string? Location,
    bool IsActive, bool IsLow, DateTime UpdatedAtUtc, decimal UnassignedQuantity = 0m, IReadOnlyList<OfficeSupplyStockResponse>? Stocks = null);

public sealed record OfficeSupplyMovementResponse(
    int Id, string Type, decimal Quantity, decimal Balance, string? Area, string? Notes, string UserId, DateTime CreatedAtUtc, int? WarehouseId = null);

// ---- Ventas: existencias del almacén activo

public sealed record WarehouseStockItem(int MaterialId, decimal OnHand, decimal Reserved, decimal Available);
