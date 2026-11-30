using System.Text.RegularExpressions;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

/// <summary>
/// Catálogo de proveedores: alta, edición y baja lógica con validación fiscal (RFC/CP/régimen) y bancaria (CLABE con
/// dígito verificador). La cuenta bancaria se guarda completa pero nunca se devuelve: la bitácora la oculta y las
/// respuestas solo muestran los últimos 4 dígitos.
/// </summary>
public sealed partial class SupplierService(AppDbContext db, ICurrentUser currentUser)
{
    private static readonly PurchaseOrderStatus[] OpenStatuses =
        [PurchaseOrderStatus.Draft, PurchaseOrderStatus.PendingApproval, PurchaseOrderStatus.Approved, PurchaseOrderStatus.PartiallyReceived];

    public async Task<IReadOnlyList<SupplierSummary>> ListAsync(string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var query = db.Suppliers.AsNoTracking();
        if (!includeInactive) query = query.Where(item => item.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item =>
                item.LegalName.Contains(term) || item.SupplierCode.Contains(term) || item.TaxId.Contains(term) ||
                (item.TradeName != null && item.TradeName.Contains(term)));
        }

        return await query
            .OrderBy(item => item.LegalName)
            .Select(item => new SupplierSummary(
                item.Id, item.SupplierCode, item.LegalName, item.TaxId, item.ContactName, item.Phone, item.Email, item.IsActive,
                item.IsForeign, item.DefaultCurrency, item.CreditDays, item.Category))
            .ToListAsync(cancellationToken);
    }

    public async Task<SupplierDetail> GetAsync(int id, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException("El proveedor no existe.", "supplier.not_found");
        return ToDetail(supplier);
    }

    public async Task<SupplierDetail> CreateAsync(UpsertSupplierRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var supplier = new Supplier { CreatedAtUtc = DateTime.UtcNow, IsActive = true };
        await ApplyAsync(supplier, request, isNew: true, cancellationToken);
        supplier.UpdatedByUserId = userId;

        db.Suppliers.Add(supplier);
        await SaveAsync(cancellationToken);
        return ToDetail(supplier);
    }

    public async Task<SupplierDetail> UpdateAsync(int id, UpsertSupplierRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var supplier = await db.Suppliers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException("El proveedor no existe.", "supplier.not_found");

        await ApplyAsync(supplier, request, isNew: false, cancellationToken);
        supplier.UpdatedAtUtc = DateTime.UtcNow;
        supplier.UpdatedByUserId = userId;

        await SaveAsync(cancellationToken);
        return ToDetail(supplier);
    }

    /// <summary>Baja lógica: no se permite con órdenes abiertas (se cancelan o se terminan de recibir primero).</summary>
    public async Task<SupplierDetail> DeactivateAsync(int id, string reason, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var cleanReason = reason?.Trim() ?? string.Empty;
        if (cleanReason.Length < 5)
        {
            throw new BadRequestException("Indica el motivo de la baja (al menos 5 caracteres).", "supplier.deactivation_reason_required");
        }

        var supplier = await db.Suppliers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException("El proveedor no existe.", "supplier.not_found");
        if (!supplier.IsActive)
        {
            throw new ConflictException($"{supplier.LegalName} ya está dado de baja.", "supplier.already_inactive");
        }

        var open = await db.PurchaseOrders.AsNoTracking()
            .Where(item => item.SupplierId == id && OpenStatuses.Contains(item.Status))
            .OrderBy(item => item.Id).Select(item => item.Folio).Take(5).ToListAsync(cancellationToken);
        if (open.Count > 0)
        {
            throw new BusinessRuleException(
                $"{supplier.LegalName} tiene órdenes abiertas ({string.Join(", ", open)}); cancélalas o termina de recibirlas antes de darlo de baja.",
                "supplier.has_open_orders");
        }

        supplier.IsActive = false;
        supplier.DeactivationReason = Truncate(cleanReason, 500);
        supplier.UpdatedAtUtc = DateTime.UtcNow;
        supplier.UpdatedByUserId = userId;
        await db.SaveChangesAsync(cancellationToken);
        return ToDetail(supplier);
    }

    public async Task<SupplierDetail> ActivateAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var supplier = await db.Suppliers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException("El proveedor no existe.", "supplier.not_found");
        if (supplier.IsActive)
        {
            throw new ConflictException($"{supplier.LegalName} ya está activo.", "supplier.already_active");
        }

        supplier.IsActive = true;
        supplier.DeactivationReason = null;
        supplier.UpdatedAtUtc = DateTime.UtcNow;
        supplier.UpdatedByUserId = userId;
        await db.SaveChangesAsync(cancellationToken);
        return ToDetail(supplier);
    }

    private async Task ApplyAsync(Supplier supplier, UpsertSupplierRequest request, bool isNew, CancellationToken cancellationToken)
    {
        var code = Required(request.SupplierCode, "la clave").ToUpperInvariant();
        var legalName = Required(request.LegalName, "la razón social");
        var taxId = Required(request.TaxId, "el RFC o la identificación fiscal").ToUpperInvariant().Replace(" ", string.Empty);
        var isForeign = request.IsForeign;
        var country = (request.Country?.Trim().ToUpperInvariant()) is { Length: 2 } value ? value : (isForeign ? null : "MX");

        if (isForeign)
        {
            if (country is null or "MX")
            {
                throw new BadRequestException("Indica el país (ISO de 2 letras, distinto de MX) del proveedor extranjero.", "supplier.country_required");
            }
        }
        else
        {
            if (country != "MX")
            {
                throw new BadRequestException("Un proveedor nacional debe tener país MX; márcalo como extranjero si no lo es.", "supplier.country_mismatch");
            }

            if (!RfcRegex().IsMatch(taxId))
            {
                throw new BadRequestException("El RFC no tiene un formato válido (12 caracteres persona moral, 13 persona física).", "supplier.invalid_rfc");
            }
        }

        var fiscalRegime = Optional(request.FiscalRegime);
        if (fiscalRegime is not null && !isForeign && !ThreeDigitsRegex().IsMatch(fiscalRegime))
        {
            throw new BadRequestException("El régimen fiscal es la clave de 3 dígitos del SAT (p. ej. 601).", "supplier.invalid_regime");
        }

        var postalCode = Optional(request.PostalCode);
        if (postalCode is not null && !isForeign && !FiveDigitsRegex().IsMatch(postalCode))
        {
            throw new BadRequestException("El código postal debe tener 5 dígitos.", "supplier.invalid_postal_code");
        }

        var currency = Currencies.Normalize(request.DefaultCurrency);
        if (!Currencies.IsSupported(currency))
        {
            throw new BadRequestException("La moneda debe ser MXN o USD.", "supplier.invalid_currency");
        }

        var bankAccount = Optional(request.BankAccount)?.Replace(" ", string.Empty).ToUpperInvariant();
        if (bankAccount is not null)
        {
            if (!isForeign && !IsValidClabe(bankAccount))
            {
                throw new BadRequestException("La CLABE debe tener 18 dígitos y un dígito verificador correcto.", "supplier.invalid_clabe");
            }

            if (isForeign && !ForeignAccountRegex().IsMatch(bankAccount))
            {
                throw new BadRequestException("La cuenta bancaria extranjera debe tener de 5 a 34 letras o dígitos (IBAN/ABA/SWIFT).", "supplier.invalid_account");
            }
        }

        var excludeId = isNew ? 0 : supplier.Id;
        if (await db.Suppliers.AnyAsync(item => item.Id != excludeId && item.SupplierCode == code, cancellationToken))
        {
            throw new ConflictException($"La clave {code} ya la usa otro proveedor.", "supplier.duplicate_code");
        }

        if (await db.Suppliers.AnyAsync(item => item.Id != excludeId && item.TaxId == taxId, cancellationToken))
        {
            throw new ConflictException($"El RFC/identificación {taxId} ya está registrado en otro proveedor.", "supplier.duplicate_tax_id");
        }

        supplier.SupplierCode = code;
        supplier.LegalName = legalName;
        supplier.TradeName = Optional(request.TradeName);
        supplier.TaxId = taxId;
        supplier.IsForeign = isForeign;
        supplier.Country = country!;
        supplier.FiscalRegime = fiscalRegime;
        supplier.PostalCode = postalCode;
        supplier.Address = Optional(request.Address);
        supplier.ContactName = Optional(request.ContactName) ?? string.Empty;
        supplier.Phone = Optional(request.Phone) ?? string.Empty;
        supplier.Email = Optional(request.Email)?.ToLowerInvariant() ?? string.Empty;
        supplier.DefaultCurrency = currency;
        supplier.CreditDays = request.CreditDays;
        supplier.CreditLimit = Math.Round(request.CreditLimit, 2);
        supplier.BankName = Optional(request.BankName);
        if (bankAccount is not null) supplier.BankAccount = bankAccount; // vacío al editar: se conserva
        supplier.Category = Optional(request.Category);
        supplier.Notes = Optional(request.Notes);
    }

    /// <summary>Dos altas simultáneas con la misma clave o RFC: el índice único decide.</summary>
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("La clave o el RFC ya los registró otro usuario; recarga e intenta de nuevo.", "supplier.duplicate");
        }
    }

    /// <summary>CLABE: 18 dígitos; el último es (10 − Σ(dígito × peso 3,7,1) mod 10) mod 10.</summary>
    public static bool IsValidClabe(string value)
    {
        if (value.Length != 18 || !value.All(char.IsAsciiDigit)) return false;

        int[] weights = [3, 7, 1];
        var sum = 0;
        for (var index = 0; index < 17; index++)
        {
            sum += (value[index] - '0') * weights[index % 3] % 10;
        }

        return (10 - sum % 10) % 10 == value[17] - '0';
    }

    public static string? Mask(string? account) =>
        string.IsNullOrWhiteSpace(account) ? null : account.Length <= 4 ? new string('*', account.Length) : new string('*', account.Length - 4) + account[^4..];

    private static SupplierDetail ToDetail(Supplier supplier) => new(
        supplier.Id, supplier.SupplierCode, supplier.LegalName, supplier.TradeName, supplier.TaxId, supplier.IsForeign, supplier.Country,
        supplier.FiscalRegime, supplier.PostalCode, supplier.Address, supplier.ContactName, supplier.Phone, supplier.Email,
        supplier.DefaultCurrency, supplier.CreditDays, supplier.CreditLimit, supplier.BankName, Mask(supplier.BankAccount),
        supplier.Category, supplier.Notes, supplier.IsActive, supplier.DeactivationReason, supplier.CreatedAtUtc,
        supplier.UpdatedAtUtc, supplier.UpdatedByUserId);

    private static string Required(string? value, string label) =>
        Optional(value) ?? throw new BadRequestException($"Captura {label}.", "supplier.required_field");

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    [GeneratedRegex("^[A-ZÑ&]{3,4}[0-9]{6}[A-Z0-9]{3}$")]
    private static partial Regex RfcRegex();

    [GeneratedRegex("^[0-9]{3}$")]
    private static partial Regex ThreeDigitsRegex();

    [GeneratedRegex("^[0-9]{5}$")]
    private static partial Regex FiveDigitsRegex();

    [GeneratedRegex("^[A-Z0-9]{5,34}$")]
    private static partial Regex ForeignAccountRegex();
}
