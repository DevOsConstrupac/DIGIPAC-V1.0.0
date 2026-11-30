namespace Digipac.Models;

public sealed class Supplier
{
    public int Id { get; set; }

    public string SupplierCode { get; set; } = string.Empty;

    public string LegalName { get; set; } = string.Empty;

    /// <summary>RFC (proveedor nacional) o identificación fiscal del país de origen (proveedor extranjero).</summary>
    public string TaxId { get; set; } = string.Empty;

    public string ContactName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // ---- Etapa 1 de Compras (016): datos fiscales, comerciales y bancarios

    public string? TradeName { get; set; }

    /// <summary>Extranjero: el RFC no se valida y su CFDI puede capturarse manualmente con autorización (etapa 2).</summary>
    public bool IsForeign { get; set; }

    /// <summary>ISO 3166-1 alfa-2 (MX por defecto).</summary>
    public string Country { get; set; } = "MX";

    /// <summary>c_RegimenFiscal del SAT (601, 612, 626…). Vacío en extranjeros.</summary>
    public string? FiscalRegime { get; set; }

    public string? PostalCode { get; set; }

    public string? Address { get; set; }

    /// <summary>Moneda con la que normalmente factura (MXN o USD): valor por defecto de sus órdenes de compra.</summary>
    public string DefaultCurrency { get; set; } = Currencies.Mxn;

    /// <summary>Días de crédito para el vencimiento de sus facturas (0 = contado).</summary>
    public int CreditDays { get; set; }

    /// <summary>Límite de crédito en MXN (0 = sin límite registrado).</summary>
    public decimal CreditLimit { get; set; }

    public string? BankName { get; set; }

    /// <summary>CLABE de 18 dígitos (o cuenta extranjera). Las respuestas solo exponen los últimos 4 dígitos.</summary>
    public string? BankAccount { get; set; }

    /// <summary>Clasificación libre: Materiales, Fletes, Servicios…</summary>
    public string? Category { get; set; }

    public string? Notes { get; set; }

    /// <summary>Motivo de la baja lógica (IsActive = false).</summary>
    public string? DeactivationReason { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public string? UpdatedByUserId { get; set; }
}

/// <summary>Monedas admitidas. MXN es la moneda base: kárdex, costo promedio y pólizas siempre en MXN.</summary>
public static class Currencies
{
    public const string Mxn = "MXN";
    public const string Usd = "USD";

    public static readonly IReadOnlyList<string> All = [Mxn, Usd];

    public static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? Mxn : value.Trim().ToUpperInvariant();

    public static bool IsSupported(string? value) => All.Contains(Normalize(value));
}
