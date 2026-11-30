using System.ComponentModel.DataAnnotations;
using Digipac.Models;

namespace Digipac.DTOs;

public sealed class CheckSalesAvailabilityRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una opción válida de la lista.")] public int MaterialId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una opción válida de la lista.")] public int WarehouseId { get; set; }
    [Range(typeof(decimal), "0.001", "999999999999", ErrorMessage = "La cantidad debe ser mayor que cero.")] public decimal Quantity { get; set; }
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

public sealed class CreateSalesOrderRequest : DeliveryOrderFieldsRequest
{
    /// <summary>Delivery (domicilio u obra, exige foto de entrega) o Pickup (recoge en sucursal). Por omisión, Delivery.</summary>
    [RegularExpression("^(Delivery|Pickup)$", ErrorMessage = "Indica si se entrega a domicilio/obra o se recoge en sucursal.")]
    public string? DeliveryMethod { get; set; }

    [Required(ErrorMessage = "El celular del cliente es obligatorio.")]
    [StringLength(20, ErrorMessage = "El celular admite hasta 20 caracteres.")]
    public string CustomerPhone { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una opción válida de la lista.")] public int? CustomerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén o sucursal de venta.")]
    public int WarehouseId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una opción válida de la lista.")] public int? DestinationWarehouseId { get; set; }

    [MinLength(1, ErrorMessage = "Agrega al menos un material."), MaxLength(100, ErrorMessage = "Una venta admite hasta 100 partidas.")]
    public List<SalesOrderLineRequest> Lines { get; set; } = [];

    [Required] public SalesPaymentRequest Payment { get; set; } = new();
}

public sealed class SalesOrderLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una opción válida de la lista.")] public int MaterialId { get; set; }
    [Range(typeof(decimal), "0.001", "999999999999", ErrorMessage = "La cantidad debe ser mayor que cero.")] public decimal Quantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El importe no puede ser negativo.")] public decimal? UnitPrice { get; set; }

    [Required, RegularExpression("Reserve|Transfer|Purchase", ErrorMessage = "La forma de surtido debe ser Reserve, Transfer o Purchase.")]
    public string FulfillmentAction { get; set; } = "Reserve";

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una opción válida de la lista.")] public int? SupplierId { get; set; }

    /// <summary>Descuento en importe sobre la partida (antes de impuestos).</summary>
    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El importe no puede ser negativo.")] public decimal? DiscountAmount { get; set; }
}

public sealed class SalesPaymentRequest
{
    /// <summary>Cash y Card son contado (PUE); Credit es venta a crédito (PPD).</summary>
    public SalesPaymentMethod Method { get; set; } = SalesPaymentMethod.Cash;

    /// <summary>Instrumento del contado: efectivo, tarjeta de crédito/débito, SPEI o monedero electrónico.</summary>
    public PaymentInstrument? Instrument { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El importe no puede ser negativo.")] public decimal? AmountTendered { get; set; }

    /// <summary>Autorización del voucher (terminal), clave de rastreo SPEI o folio del monedero.</summary>
    [StringLength(60)] public string? Reference { get; set; }

    /// <summary>Terminal (autorización capturada) o Gateway (cobro en línea con token).</summary>
    [RegularExpression("^(Terminal|Gateway)$", ErrorMessage = "El modo de tarjeta es Terminal o Gateway.")]
    public string? CardEntryMode { get; set; }

    [StringLength(200)] public string? GatewayToken { get; set; }

    /// <summary>Número de tarjeta o sus últimos 4 dígitos: solo se guarda «************1234».</summary>
    [StringLength(23)] public string? CardNumber { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El importe no puede ser negativo.")] public decimal? DownPayment { get; set; }

    public PaymentInstrument? DownPaymentInstrument { get; set; }

    /// <summary>Evaluación crediticia aprobada (obligatoria en Credit).</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una opción válida de la lista.")] public int? CreditEvaluationId { get; set; }
}

public sealed class RegisterSalesPaymentRequest
{
    public PaymentInstrument Instrument { get; set; } = PaymentInstrument.Cash;

    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "El abono debe ser mayor que cero.")]
    public decimal Amount { get; set; }

    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "El importe no puede ser negativo.")] public decimal? AmountTendered { get; set; }

    [StringLength(60)] public string? Reference { get; set; }
    [StringLength(500)] public string? Notes { get; set; }

    /// <summary>En ventas a crédito, genera y timbra el complemento de pago (REP) del abono.</summary>
    public bool GenerateComplement { get; set; } = true;

    /// <summary>Número de tarjeta o sus últimos 4 dígitos: solo se guarda «************1234».</summary>
    [StringLength(23)] public string? CardNumber { get; set; }
}

public sealed record SalesOrderLineResponse(
    int Id, int LineNumber, int MaterialId, string SourceKey, string Description, string UnitOfMeasure,
    decimal Quantity, decimal UnitPrice, decimal TaxRate, decimal Subtotal, decimal TaxAmount, decimal Total, string FulfillmentAction,
    decimal DiscountAmount = 0m, decimal IepsAmount = 0m);

public sealed record SalesPaymentResponse(
    int Id, string Instrument, decimal Amount, decimal? AmountTendered, decimal? ChangeGiven, string? Reference, DateTime ReceivedAtUtc,
    string? MaskedCardNumber = null);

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
    decimal? ChangeGiven = null,
    SalesFiscalSummary? Fiscal = null,
    decimal DiscountAmount = 0m,
    decimal IepsAmount = 0m);

// ---- Portal público de clientes

public sealed class PublicOrderLookupRequest
{
    [Required(ErrorMessage = "Ingresa tu número de celular."), StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el número de pedido o folio."), StringLength(60)]
    public string Folio { get; set; } = string.Empty;
}

public sealed record PublicOrderItem(string Description, decimal Quantity, string UnitOfMeasure);

/// <summary>Sin datos internos (usuarios, costos, almacenes).</summary>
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

// ---- Analítica

public sealed record TopMaterialItem(int MaterialId, string SourceKey, string Description, string UnitOfMeasure, decimal Quantity, decimal Amount, int Orders);

public sealed record TopMaterialsResponse(DateTime From, DateTime To, IReadOnlyList<TopMaterialItem> ByQuantity, IReadOnlyList<TopMaterialItem> ByAmount);

/// <summary>[día 0=lunes..6=domingo][hora 0..23], en hora local de negocio.</summary>
public sealed record SalesHeatmapResponse(
    DateTime From, DateTime To, string TimeZone,
    IReadOnlyList<IReadOnlyList<decimal>> Amount,
    IReadOnlyList<IReadOnlyList<int>> Orders,
    IReadOnlyList<decimal> AmountByWeekday,
    IReadOnlyList<decimal> AmountByHour);

public sealed record TransferSuggestion(int MaterialId, string SourceKey, string Description, decimal Available, decimal DailySales, decimal? CoverageDays);

public sealed record WarehouseSalesItem(
    int WarehouseId, string WarehouseName, int Orders, decimal Quantity, decimal Amount, decimal SharePercent,
    int TransferLines, decimal TransferQuantity, IReadOnlyList<TransferSuggestion> LowCoverage);

public sealed record WarehouseComparisonResponse(DateTime From, DateTime To, decimal TotalAmount, IReadOnlyList<WarehouseSalesItem> Warehouses);
