using System.ComponentModel.DataAnnotations;
using LOGAPI_CON.Models;

namespace LOGAPI_CON.DTOs;

public sealed class CheckSalesAvailabilityRequest
{
    [Range(1, int.MaxValue)] public int MaterialId { get; set; }
    [Range(1, int.MaxValue)] public int WarehouseId { get; set; }
    [Range(typeof(decimal), "0.001", "999999999999")] public decimal Quantity { get; set; }
}

public sealed record SalesAvailabilityResponse(
    int MaterialId,
    string MaterialDescription,
    decimal RequestedQuantity,
    decimal LocalAvailableQuantity,
    decimal TransferAvailableQuantity,
    bool CanReserve,
    bool CanTransfer,
    bool CanPurchase,
    string Message);

/// <summary>
/// Venta multi-producto: datos de entrega + celular obligatorio + partidas + forma de pago.
/// Cada partida elige su forma de surtido (reservar, traspasar o comprar).
/// </summary>
public sealed class CreateSalesOrderRequest : DeliveryOrderFieldsRequest
{
    /// <summary>Celular del cliente: 10 dígitos (se aceptan espacios, guiones y prefijo +52).</summary>
    [Required(ErrorMessage = "El celular del cliente es obligatorio.")]
    [StringLength(20, ErrorMessage = "El celular admite hasta 20 caracteres.")]
    public string CustomerPhone { get; set; } = string.Empty;

    [Range(1, int.MaxValue)] public int? CustomerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén o sucursal de venta.")]
    public int WarehouseId { get; set; }

    /// <summary>Destino de los traspasos (por defecto, el almacén de venta).</summary>
    [Range(1, int.MaxValue)] public int? DestinationWarehouseId { get; set; }

    [MinLength(1, ErrorMessage = "Agrega al menos un material."), MaxLength(100, ErrorMessage = "Una venta admite hasta 100 partidas.")]
    public List<SalesOrderLineRequest> Lines { get; set; } = [];

    [Required] public SalesPaymentRequest Payment { get; set; } = new();
}

public sealed class SalesOrderLineRequest
{
    [Range(1, int.MaxValue)] public int MaterialId { get; set; }
    [Range(typeof(decimal), "0.001", "999999999999", ErrorMessage = "La cantidad debe ser mayor que cero.")] public decimal Quantity { get; set; }

    /// <summary>Precio unitario antes de impuestos. Si se omite se cotiza con las listas de precios.</summary>
    [Range(typeof(decimal), "0", "999999999999")] public decimal? UnitPrice { get; set; }

    [Required, RegularExpression("Reserve|Transfer|Purchase", ErrorMessage = "La forma de surtido debe ser Reserve, Transfer o Purchase.")]
    public string FulfillmentAction { get; set; } = "Reserve";

    /// <summary>Obligatorio cuando la partida se surte por compra.</summary>
    [Range(1, int.MaxValue)] public int? SupplierId { get; set; }
}

public sealed class SalesPaymentRequest
{
    public SalesPaymentMethod Method { get; set; } = SalesPaymentMethod.Cash;

    /// <summary>Efectivo: lo que entrega el cliente (debe cubrir el total). Crédito con anticipo en efectivo: lo entregado.</summary>
    [Range(typeof(decimal), "0", "999999999999")] public decimal? AmountTendered { get; set; }

    /// <summary>Tarjeta: número de autorización del voucher. Crédito: referencia del anticipo (si aplica).</summary>
    [StringLength(60)] public string? Reference { get; set; }

    /// <summary>Crédito: anticipo (0 = todo a crédito). Debe ser menor que el total.</summary>
    [Range(typeof(decimal), "0", "999999999999")] public decimal? DownPayment { get; set; }

    /// <summary>Crédito: instrumento del anticipo.</summary>
    public PaymentInstrument? DownPaymentInstrument { get; set; }
}

/// <summary>Abono a una venta a crédito o con pagos parciales.</summary>
public sealed class RegisterSalesPaymentRequest
{
    public PaymentInstrument Instrument { get; set; } = PaymentInstrument.Cash;

    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El abono debe ser mayor que cero.")]
    public decimal Amount { get; set; }

    /// <summary>Efectivo: lo entregado por el cliente (debe cubrir el abono).</summary>
    [Range(typeof(decimal), "0", "999999999999")] public decimal? AmountTendered { get; set; }

    [StringLength(60)] public string? Reference { get; set; }
    [StringLength(500)] public string? Notes { get; set; }
}

public sealed record SalesOrderLineResponse(
    int Id, int LineNumber, int MaterialId, string SourceKey, string Description, string UnitOfMeasure,
    decimal Quantity, decimal UnitPrice, decimal TaxRate, decimal Subtotal, decimal TaxAmount, decimal Total, string FulfillmentAction);

public sealed record SalesPaymentResponse(
    int Id, string Instrument, decimal Amount, decimal? AmountTendered, decimal? ChangeGiven, string? Reference, DateTime ReceivedAtUtc);

public sealed record SalesOrderResponse(
    int Id,
    string? Folio,
    string Customer,
    string? CustomerPhone,
    int Status,
    int? WarehouseId,
    string? PaymentMethod,
    string? PaymentStatus,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    decimal AmountPaid,
    decimal BalanceDue,
    DateTime CreatedAt,
    IReadOnlyList<SalesOrderLineResponse> Lines,
    IReadOnlyList<SalesPaymentResponse> Payments,
    // Cambio entregado en la venta de contado en efectivo.
    decimal? ChangeGiven = null);

// ------------------------------------------------------------------ Portal público de clientes

public sealed class PublicOrderLookupRequest
{
    [Required(ErrorMessage = "Ingresa tu número de celular."), StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el número de pedido o folio."), StringLength(60)]
    public string Folio { get; set; } = string.Empty;
}

public sealed record PublicOrderItem(string Description, decimal Quantity, string UnitOfMeasure);

/// <summary>Lo mínimo que el cliente necesita: sin datos internos (usuarios, costos, almacenes).</summary>
public sealed record PublicOrderStatusResponse(
    int Id,
    string? Folio,
    string Customer,
    string DeliveryAddress,
    decimal Weight,
    int Status,
    DateTime CreatedAt,
    DateTime? ScheduledDate,
    decimal Total,
    decimal BalanceDue,
    string? PaymentStatus,
    IReadOnlyList<PublicOrderItem> Items);

// ------------------------------------------------------------------ Analítica (BI)

public sealed record TopMaterialItem(int MaterialId, string SourceKey, string Description, string UnitOfMeasure, decimal Quantity, decimal Amount, int Orders);

public sealed record TopMaterialsResponse(DateTime From, DateTime To, IReadOnlyList<TopMaterialItem> ByQuantity, IReadOnlyList<TopMaterialItem> ByAmount);

/// <summary>Celdas[día 0=lunes..6=domingo][hora 0..23] en hora local de negocio.</summary>
public sealed record SalesHeatmapResponse(
    DateTime From, DateTime To, string TimeZone,
    IReadOnlyList<IReadOnlyList<decimal>> Amount,
    IReadOnlyList<IReadOnlyList<int>> Orders,
    IReadOnlyList<decimal> AmountByWeekday,
    IReadOnlyList<decimal> AmountByHour);

/// <summary>Material con poca cobertura en una sucursal: candidato a traspaso.</summary>
public sealed record TransferSuggestion(int MaterialId, string SourceKey, string Description, decimal Available, decimal DailySales, decimal? CoverageDays);

public sealed record WarehouseSalesItem(
    int WarehouseId, string WarehouseName, int Orders, decimal Quantity, decimal Amount, decimal SharePercent,
    int TransferLines, decimal TransferQuantity, IReadOnlyList<TransferSuggestion> LowCoverage);

public sealed record WarehouseComparisonResponse(DateTime From, DateTime To, decimal TotalAmount, IReadOnlyList<WarehouseSalesItem> Warehouses);
