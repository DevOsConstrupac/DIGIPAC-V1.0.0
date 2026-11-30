namespace Digipac.Models;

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

    // ---- Perfil fiscal (CFDI 4.0): el nombre fiscal es LegalName y el RFC es TaxId.

    /// <summary>c_RegimenFiscal (p. ej. 601, 612, 626).</summary>
    public string? FiscalRegime { get; set; }

    /// <summary>c_UsoCFDI por omisión (p. ej. G01, G03).</summary>
    public string? CfdiUse { get; set; }

    /// <summary>Código postal del domicilio fiscal (5 dígitos).</summary>
    public string? FiscalPostalCode { get; set; }

    // ---- Crédito

    /// <summary>Solo un cliente candidato puede iniciar una venta a crédito (PPD).</summary>
    public bool IsCreditCandidate { get; set; }

    public decimal? CreditLimit { get; set; }
    public int CreditDays { get; set; } = 30;
    public decimal? DeclaredMonthlyIncome { get; set; }

    // ---- Clasificación comercial

    /// <summary>null = automática por historial; true = frecuente (p. ej. cliente antiguo sin historial); false = no frecuente.</summary>
    public bool? FrequencyOverride { get; set; }

    public string? FrequencyOverrideReason { get; set; }

    public int? LastBureauScore { get; set; }
    public DateTime? LastBureauAtUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
