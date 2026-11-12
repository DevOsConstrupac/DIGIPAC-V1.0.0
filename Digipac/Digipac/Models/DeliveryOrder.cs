namespace Digipac.Models;

public class DeliveryOrder
{
    public int Id { get; set; }
    public string? ExternalFolio { get; set; }
    public string Customer { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ScheduledDate { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Created;
    public bool IsPriority { get; set; }
    public string? PriorityReason { get; set; }
    public int PriorityLevel { get; set; } = 3;
    public decimal? DeliveryLatitude { get; set; }
    public decimal? DeliveryLongitude { get; set; }

    /// <summary>CENTRO, N, NE, E, SE, S, SO, O, NO o FUERA; null si no se pudo ubicar.</summary>
    public string? DeliveryZone { get; set; }

    public decimal DeliverySurcharge { get; set; }
    public int? CustomerId { get; set; }
    public Customer? CustomerEntity { get; set; }

    public string? AssignedToUserId { get; set; }
    public DateTime? AssignedAtUtc { get; set; }

    public DateTime? StageEnteredAtUtc { get; set; }

    // --- Venta (los pedidos capturados fuera de Ventas quedan en null/0)

    public string? CustomerPhone { get; set; }

    public SalesPaymentMethod? PaymentMethod { get; set; }
    public SalesPaymentStatus? PaymentStatus { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
    public decimal AmountPaid { get; set; }

    public decimal BalanceDue => Math.Max(0m, Total - AmountPaid);

    public int? SalesWarehouseId { get; set; }

    public List<SalesOrderLine> SalesLines { get; set; } = [];
    public List<SalesPayment> Payments { get; set; } = [];

    public byte[] RowVersion { get; set; } = [];
}
