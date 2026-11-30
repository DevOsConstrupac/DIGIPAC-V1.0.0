using System.Text.Json.Serialization;

namespace Digipac.Models;

/// <summary>Deposit: ingreso de efectivo al cajón (cambio adicional). Withdrawal: sangría o retiro parcial (a banco o fondo).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CashMovementKind>))]
public enum CashMovementKind
{
    Deposit = 1,
    Withdrawal = 2,
}

/// <summary>
/// Tabla MOVIMIENTOSCAJA: ingresos y retiros parciales del turno. Si el retiro se entrega a una cuenta de tesorería
/// (banco o fondo), se registra también su entrada en el libro de tesorería (TreasuryMovementId).
/// </summary>
public sealed class CashMovement
{
    public int Id { get; set; }
    public int CashRegisterCutId { get; set; }
    public CashMovementKind Kind { get; set; }

    /// <summary>Siempre positivo; el signo lo da Kind.</summary>
    public decimal Amount { get; set; }

    public string Reason { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public int? TreasuryAccountId { get; set; }
    public int? TreasuryMovementId { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>
/// Tabla ARQUEOSCAJA: conteo por denominación (JSON clave → piezas). El conteo del cajero es ciego: la API no le
/// muestra el efectivo esperado hasta que entrega su conteo.
/// </summary>
public sealed class CashCount
{
    public int Id { get; set; }
    public int CashRegisterCutId { get; set; }
    public string DenominationsJson { get; set; } = "{}";
    public decimal CountedTotal { get; set; }
    public string CountedByUserId { get; set; } = string.Empty;
    public DateTime CountedAtUtc { get; set; }
}

/// <summary>Billetes (B) y monedas (M) en circulación en MXN; la clave del JSON del arqueo.</summary>
public static class MxnDenominations
{
    public static readonly IReadOnlyDictionary<string, decimal> All = new Dictionary<string, decimal>(StringComparer.Ordinal)
    {
        ["B1000"] = 1000m, ["B500"] = 500m, ["B200"] = 200m, ["B100"] = 100m, ["B50"] = 50m, ["B20"] = 20m,
        ["M20"] = 20m, ["M10"] = 10m, ["M5"] = 5m, ["M2"] = 2m, ["M1"] = 1m, ["M0.50"] = 0.5m,
    };
}
