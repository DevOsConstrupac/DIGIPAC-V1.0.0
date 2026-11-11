namespace LOGAPI_CON.Models;

public sealed class Customer
{
    public int Id { get; set; }

    public string CustomerCode { get; set; } = string.Empty;

    public string LegalName { get; set; } = string.Empty;

    public string? TaxId { get; set; }

    public string ContactName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string DefaultDeliveryAddress { get; set; } = string.Empty;

    public string? DefaultSector { get; set; }

    public decimal? DefaultLatitude { get; set; }

    public decimal? DefaultLongitude { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
