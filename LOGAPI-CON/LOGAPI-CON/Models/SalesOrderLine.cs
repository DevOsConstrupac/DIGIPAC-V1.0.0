using System.Text.Json.Serialization;

namespace LOGAPI_CON.Models;

/// <summary>
/// Forma de pago elegida al vender (se guarda como texto). En la API viaja por nombre ("Cash") y también
/// acepta el número: sin el convertidor, el JSON del frontend ("Cash") se rechazaba con 400 al vender.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<SalesPaymentMethod>))]
public enum SalesPaymentMethod
{
    /// <summary>Contado en efectivo: se valida lo recibido en caja y se calcula el cambio.</summary>
    Cash = 1,

    /// <summary>Contado con tarjeta: exige el número de autorización del voucher.</summary>
    Card = 2,

    /// <summary>Pagos parciales / crédito: anticipo opcional y saldo pendiente que se liquida después.</summary>
    Credit = 3,
}

/// <summary>Instrumento con que se recibe cada abono.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PaymentInstrument>))]
public enum PaymentInstrument
{
    Cash = 1,
    Card = 2,
    BankTransfer = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<SalesPaymentStatus>))]
public enum SalesPaymentStatus
{
    /// <summary>Sin abonos (crédito sin anticipo).</summary>
    Pending = 1,
    Partial = 2,
    Paid = 3,
}

/// <summary>Partida de una venta multi-producto (precio congelado al momento de vender).</summary>
public sealed class SalesOrderLine
{
    public int Id { get; set; }
    public int DeliveryOrderId { get; set; }
    public DeliveryOrder DeliveryOrder { get; set; } = null!;
    public int LineNumber { get; set; }
    public int MaterialId { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }

    /// <summary>Reserve, Transfer o Purchase.</summary>
    public string FulfillmentAction { get; set; } = string.Empty;

    /// <summary>Almacén/sucursal que vendió (para comparativos por sucursal).</summary>
    public int WarehouseId { get; set; }

    /// <summary>Copia del instante de venta (UTC) para analítica sin unir con el pedido.</summary>
    public DateTime SoldAtUtc { get; set; }
}

/// <summary>Abono recibido por una venta (contado o liquidación de crédito).</summary>
public sealed class SalesPayment
{
    public int Id { get; set; }
    public int DeliveryOrderId { get; set; }
    public PaymentInstrument Instrument { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Efectivo entregado por el cliente (solo efectivo).</summary>
    public decimal? AmountTendered { get; set; }

    /// <summary>Cambio devuelto (solo efectivo).</summary>
    public decimal? ChangeGiven { get; set; }

    /// <summary>Autorización de tarjeta o referencia de transferencia.</summary>
    public string? Reference { get; set; }

    public string ReceivedByUserId { get; set; } = string.Empty;
    public DateTime ReceivedAtUtc { get; set; }
    public string? Notes { get; set; }
}
