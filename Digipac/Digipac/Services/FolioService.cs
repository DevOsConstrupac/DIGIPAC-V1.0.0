using System.Text;
using System.Text.RegularExpressions;
using Digipac.Data;
using Digipac.Errors;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

/// <summary>Tipos de documento del folio {PREFIJO}-{TIPO}-{000000}.</summary>
public static class FolioTypes
{
    public const string Sale = "VENTA";
    public const string Transfer = "TR";
    public const string Requisition = "REQ";
    public const string PurchaseRequest = "SOL";
    public const string PurchaseOrder = "OC";
    public const string Quote = "COT";
    public const string SalesReturn = "DEV";
    public const string Load = "CARGA";
    public const string Movement = "MOV";
    public const string Hold = "APT";
    public const string WarehouseTransfer = "TRA";
    public const string OfficeSupplyTransfer = "TRI";
    public const string Finding = "HAL";
    public const string SupplyRequest = "RSI";
    public const string Audit = "AUD";
    public const string Consolidation = "CON";
    public const string ExtraordinaryRoute = "REX";
    public const string Incident = "INC";
    public const string PurchaseReceipt = "REC";
    public const string SupplierInvoice = "FPR";
    public const string SupplierPayment = "PPR";
    public const string TreasuryMovement = "TES";
    public const string Expense = "GTO";
    public const string SupplierReturn = "DPR";
}

/// <summary>
/// Formato único de folios con prefijo de almacén para trazabilidad y auditoría: <c>MER-VENTA-000123</c>.
/// El consecutivo es global (el Id del documento). Sin prefijo (almacenes anteriores a la migración 007 que aún no lo
/// tengan) se conserva el formato histórico <c>VENTA-000123</c>. Los folios ya emitidos nunca se reescriben.
/// </summary>
public static partial class Folios
{
    public const int PrefixMaxLength = 5;

    /// <summary>De 2 a 5 caracteres: letra inicial y luego letras o dígitos, en mayúsculas.</summary>
    public const string PrefixPattern = "^[A-Z][A-Z0-9]{1,4}$";

    public static string Build(string? prefix, string type, long number, int? part = null)
    {
        var core = $"{type}-{number:000000}";
        if (part is { } value) core += $"-{value}";
        return string.IsNullOrWhiteSpace(prefix) ? core : $"{prefix}-{core}";
    }

    /// <summary>Mayúsculas y sin espacios; null si viene vacío. Lanza si no cumple el patrón.</summary>
    public static string? NormalizePrefix(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var prefix = value.Trim().ToUpperInvariant();
        return PrefixRegex().IsMatch(prefix)
            ? prefix
            : throw new BadRequestException(
                "El prefijo de folio debe tener de 2 a 5 letras o dígitos y empezar con letra (p. ej. MER).", "warehouse.invalid_prefix");
    }

    /// <summary>Sugerencia a partir de la clave: primeras 3 letras/dígitos sin acentos ni símbolos (MERIDA-CENTRO → MER).</summary>
    public static string SuggestBase(string code)
    {
        var builder = new StringBuilder();
        foreach (var ch in code.Normalize(NormalizationForm.FormD).ToUpperInvariant())
        {
            if (ch is >= 'A' and <= 'Z' || (ch is >= '0' and <= '9' && builder.Length > 0)) builder.Append(ch);
            if (builder.Length == 3) break;
        }

        while (builder.Length < 2) builder.Append('X');
        return builder.ToString();
    }

    /// <summary>Candidatos en orden: MER, MER2…MER9, MERA…MERZ, MER10…MER99.</summary>
    public static IEnumerable<string> Candidates(string code)
    {
        var root = SuggestBase(code);
        yield return root;
        for (var digit = 2; digit <= 9; digit++) yield return root + digit;
        for (var letter = 'A'; letter <= 'Z'; letter++) yield return root + letter;
        for (var number = 10; number <= 99; number++) yield return root + number;
    }

    /// <summary>
    /// Folio base de una venta dentro del folio compuesto (MER-VENTA-000123-MER-TR-000123 → MER-VENTA-000123); si no
    /// tiene forma de venta (folios importados de MasAdmin) se devuelve tal cual.
    /// </summary>
    public static string SaleCore(string folio)
    {
        var match = SaleRegex().Match(folio);
        return match.Success ? match.Value : folio;
    }

    /// <summary>Número de pedido escrito como folio de venta, con o sin prefijo ("MER-VENTA-000123", "VENTA-123").</summary>
    public static int? SaleNumber(string folio)
    {
        var match = SaleNumberRegex().Match(folio.Trim().ToUpperInvariant());
        return match.Success && int.TryParse(match.Groups[1].Value, out var number) ? number : null;
    }

    [GeneratedRegex(PrefixPattern)]
    private static partial Regex PrefixRegex();

    [GeneratedRegex(@"^(?:[A-Z][A-Z0-9]{1,4}-)?VENTA-\d+")]
    private static partial Regex SaleRegex();

    [GeneratedRegex(@"^(?:[A-Z][A-Z0-9]{1,4}-)?VENTA-0*(\d{1,9})$")]
    private static partial Regex SaleNumberRegex();
}

/// <summary>Resuelve el prefijo de cada almacén y arma los folios (extensiones del contexto: sin cambios de inyección).</summary>
public static class FolioService
{
    public static async Task<string?> FolioPrefixOfAsync(this AppDbContext db, int? warehouseId, CancellationToken cancellationToken)
    {
        if (warehouseId is not { } id) return null;

        return db.Warehouses.Local.FirstOrDefault(item => item.Id == id)?.FolioPrefix
               ?? await db.Warehouses.AsNoTracking().Where(item => item.Id == id)
                   .Select(item => item.FolioPrefix).FirstOrDefaultAsync(cancellationToken);
    }

    public static async Task<string> BuildFolioAsync(
        this AppDbContext db, int? warehouseId, string type, long number, CancellationToken cancellationToken, int? part = null)
        => Folios.Build(await db.FolioPrefixOfAsync(warehouseId, cancellationToken), type, number, part);

    /// <summary>
    /// Prefijo final al guardar un almacén: el capturado (validado y único) o, si no se indicó, el actual o una sugerencia
    /// libre derivada de la clave.
    /// </summary>
    public static async Task<string> ResolveFolioPrefixAsync(
        this AppDbContext db, string? requested, string code, int? warehouseId, string? current, CancellationToken cancellationToken)
    {
        var prefix = Folios.NormalizePrefix(requested);

        if (prefix is null)
        {
            return current ?? await db.SuggestFolioPrefixAsync(code, warehouseId, cancellationToken);
        }

        if (await db.Warehouses.AnyAsync(item => item.Id != (warehouseId ?? 0) && item.FolioPrefix == prefix, cancellationToken)
            || db.Warehouses.Local.Any(item => item.Id != (warehouseId ?? 0) && item.FolioPrefix == prefix))
        {
            throw new ConflictException($"El prefijo {prefix} ya lo usa otro almacén o sucursal.", "warehouse.duplicate_prefix");
        }

        return prefix;
    }

    public static async Task<string> SuggestFolioPrefixAsync(this AppDbContext db, string code, int? excludeWarehouseId, CancellationToken cancellationToken)
    {
        var taken = await TakenAsync(db, excludeWarehouseId, cancellationToken);
        return Folios.Candidates(code).FirstOrDefault(candidate => !taken.Contains(candidate))
               ?? throw new ConflictException("No se pudo sugerir un prefijo libre: captúralo manualmente.", "warehouse.prefix_exhausted");
    }

    private static async Task<HashSet<string>> TakenAsync(AppDbContext db, int? excludeWarehouseId, CancellationToken cancellationToken)
    {
        var exclude = excludeWarehouseId ?? 0;
        var stored = await db.Warehouses.AsNoTracking()
            .Where(item => item.Id != exclude && item.FolioPrefix != null)
            .Select(item => item.FolioPrefix!).ToListAsync(cancellationToken);
        return stored
            .Concat(db.Warehouses.Local.Where(item => item.Id != exclude && item.FolioPrefix != null).Select(item => item.FolioPrefix!))
            .ToHashSet(StringComparer.Ordinal);
    }
}
