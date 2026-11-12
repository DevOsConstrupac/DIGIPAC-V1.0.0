using System.Text.Json.Serialization;

namespace Digipac.Models;

/// <summary>Se guarda como texto. Sin el convertidor, el "Cash" que manda el frontend se rechazaba con 400.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SalesPaymentMethod>))]
public enum SalesPaymentMethod
{
    Cash = 1,

    Card = 2,

    Credit = 3,
}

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
    Pending = 1,
    Partial = 2,
    Paid = 3,
}

/// <summary>Precio congelado al momento de vender.</summary>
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

    public string FulfillmentAction { get; set; } = string.Empty;

    public int WarehouseId { get; set; }

    /// <summary>Copia del instante de venta para analítica sin unir con el pedido.</summary>
    public DateTime SoldAtUtc { get; set; }
}

public sealed class SalesPayment
{
    public int Id { get; set; }
    public int DeliveryOrderId { get; set; }
    public PaymentInstrument Instrument { get; set; }
    public decimal Amount { get; set; }

    public decimal? AmountTendered { get; set; }

    public decimal? ChangeGiven { get; set; }

    public string? Reference { get; set; }

    public string ReceivedByUserId { get; set; } = string.Empty;
    public DateTime ReceivedAtUtc { get; set; }
    public string? Notes { get; set; }
}
