namespace Digipac.Models;

public sealed class PriceList
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Currency { get; set; } = "MXN";

    public int? WarehouseId { get; set; }

    public int? CustomerId { get; set; }

    /// <summary>Precios especiales y ofertas solo para clientes clasificados como frecuentes.</summary>
    public bool FrequentCustomersOnly { get; set; }

    public string? SeasonName { get; set; }

    public DateTime? ValidFrom { get; set; }

    public DateTime? ValidTo { get; set; }

    /// <summary>Desempate entre listas igual de específicas: gana el mayor.</summary>
    public int Priority { get; set; }

    public bool IsActive { get; set; } = true;
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public List<PriceListItem> Items { get; set; } = [];
}

public sealed class PriceListItem
{
    public int Id { get; set; }
    public int PriceListId { get; set; }
    public PriceList PriceList { get; set; } = null!;
    public int MaterialId { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal MinQuantity { get; set; } = 1m;
}
