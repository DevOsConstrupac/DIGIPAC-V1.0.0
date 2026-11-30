using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Accounting;
using Digipac.Services.Imports;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Commercial;

/// <summary>Datos de un cliente ya normalizados y validados (alta rápida e importación comparten las reglas).</summary>
public sealed record CustomerDraft(
    string LegalName, string? TaxId, string? FiscalRegime, string? FiscalPostalCode, string? CfdiUse,
    string? ContactName, string? Phone, string? Email, string? DefaultDeliveryAddress, string? DefaultSector);

/// <summary>Reglas comunes del alta de clientes: nombre, celular, correo y perfil fiscal opcional pero completo.</summary>
public static class CustomerRules
{
    public const string DefaultCfdiUse = "G03";

    /// <summary>Devuelve los problemas encontrados (vacío = válido) y el borrador normalizado.</summary>
    public static (CustomerDraft Draft, List<(string Field, string Message)> Problems) Normalize(
        string? legalName, string? taxId, string? regime, string? postalCode, string? cfdiUse, string? contact, string? phone, string? email,
        string? address, string? sector, string issuerPostalCode)
    {
        var problems = new List<(string, string)>();
        var name = (legalName ?? string.Empty).Trim();
        if (name.Length is < 3 or > 250) problems.Add(("RazonSocial", "La razón social o nombre debe tener entre 3 y 250 caracteres."));

        var rfc = Blank(taxId)?.ToUpperInvariant();
        if (rfc is not null && SatCatalogs.IsGenericRfc(rfc)) rfc = null; // Público en general: sin perfil fiscal propio.
        string? fiscalRegime = null, fiscalPostalCode = null, use = null;
        if (rfc is not null)
        {
            fiscalRegime = Blank(regime);
            fiscalPostalCode = Blank(postalCode);
            use = Blank(cfdiUse)?.ToUpperInvariant() ?? DefaultCfdiUse;
            foreach (var problem in SatCatalogs.ValidateReceiver(rfc, name, fiscalRegime, fiscalPostalCode, use, CfdiType.Income, issuerPostalCode))
            {
                problems.Add(("RFC", problem));
            }

            name = name.ToUpperInvariant(); // Tal como aparece en la constancia de situación fiscal.
        }

        string? normalizedPhone = null;
        if (Blank(phone) is { } rawPhone)
        {
            try { normalizedPhone = SalesOrderService.NormalizePhone(rawPhone); }
            catch (BadRequestException) { problems.Add(("Telefono", $"El celular «{rawPhone}» debe tener 10 dígitos.")); }
        }

        var mail = Blank(email);
        if (mail is not null && (mail.Length > 200 || !mail.Contains('@') || mail.StartsWith('@') || mail.EndsWith('@')))
        {
            problems.Add(("Correo", $"El correo «{mail}» no es válido."));
        }

        var contactName = Blank(contact);
        if (contactName?.Length > 200) problems.Add(("Contacto", "El contacto admite hasta 200 caracteres."));
        var deliveryAddress = Blank(address);
        if (deliveryAddress?.Length > 500) problems.Add(("DireccionEntrega", "La dirección admite hasta 500 caracteres."));
        var deliverySector = Blank(sector);
        if (deliverySector?.Length > 100) problems.Add(("Sector", "El sector admite hasta 100 caracteres."));

        return (new CustomerDraft(name, rfc, fiscalRegime, fiscalPostalCode, use, contactName, normalizedPhone, mail, deliveryAddress, deliverySector), problems);
    }

    /// <summary>Clave libre: CLI-{RFC} si hay RFC; si no, CLI-N000001 consecutiva.</summary>
    public static string NextCode(string? rfc, ISet<string> taken, int seed)
    {
        if (rfc is not null && !taken.Contains($"CLI-{rfc}")) return $"CLI-{rfc}";
        var number = Math.Max(1, seed);
        string code;
        do { code = $"CLI-N{number++:000000}"; } while (taken.Contains(code));
        return code;
    }

    public static void Apply(Customer customer, CustomerDraft draft, DateTime now)
    {
        customer.LegalName = draft.LegalName;
        customer.TaxId = draft.TaxId;
        customer.FiscalRegime = draft.FiscalRegime;
        customer.FiscalPostalCode = draft.FiscalPostalCode;
        customer.CfdiUse = draft.CfdiUse;
        customer.ContactName = draft.ContactName ?? string.Empty;
        customer.Phone = draft.Phone ?? string.Empty;
        customer.Email = draft.Email ?? string.Empty;
        customer.DefaultDeliveryAddress = draft.DefaultDeliveryAddress ?? string.Empty;
        customer.DefaultSector = draft.DefaultSector;
        customer.IsActive = true;
        customer.UpdatedAtUtc = now;
    }

    public static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>
/// Alta rápida de clientes desde Clientes o Ventas (roles con CustomersWrite: IT, Ventas y Contabilidad).
/// Evita duplicados por clave, RFC y nombre. El crédito no se otorga aquí: se solicita después y Dirección lo autoriza.
/// </summary>
public sealed class CustomerOnboardingService(
    AppDbContext db, CompanyFiscalProfile company, IBusinessClock clock, CustomerDirectoryService directory, ILogger<CustomerOnboardingService> logger)
{
    public async Task<CustomerDirectoryItem> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var (draft, problems) = CustomerRules.Normalize(request.LegalName, request.TaxId, request.FiscalRegime, request.FiscalPostalCode,
            request.CfdiUse, request.ContactName, request.Phone, request.Email, request.DefaultDeliveryAddress, request.DefaultSector, company.PostalCode);
        if (problems.Count > 0)
        {
            throw new BadRequestException(string.Join(" ", problems.Select(problem => problem.Message)), "customer.invalid");
        }

        if (draft.TaxId is { } rfc && await db.Customers.AnyAsync(item => item.TaxId == rfc && item.IsActive, cancellationToken))
        {
            var existing = await db.Customers.AsNoTracking().Where(item => item.TaxId == rfc && item.IsActive).Select(item => item.CustomerCode).FirstAsync(cancellationToken);
            throw new ConflictException($"Ya existe un cliente activo con el RFC {rfc} (clave {existing}).", "customer.duplicated_rfc");
        }

        var upperName = draft.LegalName.ToUpperInvariant();
        if (await db.Customers.AnyAsync(item => item.IsActive && item.LegalName.ToUpper() == upperName, cancellationToken))
        {
            throw new ConflictException($"Ya existe un cliente activo llamado «{draft.LegalName}». Búscalo en el catálogo o distingue el nombre (p. ej. con la sucursal).",
                "customer.duplicated_name");
        }

        var code = CustomerRules.Blank(request.CustomerCode);
        if (code is not null)
        {
            if (await db.Customers.AnyAsync(item => item.CustomerCode == code, cancellationToken))
            {
                throw new ConflictException($"Ya existe un cliente con la clave {code}.", "customer.duplicated_code");
            }
        }
        else
        {
            var taken = (await db.Customers.AsNoTracking().Where(item => item.CustomerCode.StartsWith("CLI-")).Select(item => item.CustomerCode)
                .ToListAsync(cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            code = CustomerRules.NextCode(draft.TaxId, taken, taken.Count + 1);
        }

        var now = clock.UtcNow;
        var customer = new Customer { CustomerCode = code, CreatedAtUtc = now };
        CustomerRules.Apply(customer, draft, now);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Cliente {Code} dado de alta (alta rápida, {Fiscal})", code, draft.TaxId is null ? "público en general" : "con RFC");
        return await directory.GetAsync(customer.Id, cancellationToken);
    }
}

/// <summary>
/// Importación de los clientes existentes antes de migrar por completo. Idempotente: busca por Clave, luego por RFC y
/// luego por nombre; actualiza solo las columnas con valor. Límite y días de crédito nunca se aplican directo: quedan como
/// solicitudes pendientes de Dirección (cuatro ojos) a nombre de quien importa.
/// </summary>
public sealed class CustomerImportService(
    AppDbContext db, CompanyFiscalProfile company, IBusinessClock clock, ICurrentUser currentUser, CustomerCreditService credit,
    ILogger<CustomerImportService> logger)
{
    public const string Kind = "customers";

    public static readonly IReadOnlyList<(string Header, string[] Aliases)> Columns =
    [
        ("Clave", ["clave", "clavecliente", "codigo", "codigocliente", "customercode", "idcliente"]),
        ("RazonSocial", ["razonsocial", "nombre", "cliente", "nombrerazonsocial", "legalname"]),
        ("RFC", ["rfc", "taxid"]),
        ("RegimenFiscal", ["regimenfiscal", "regimen", "fiscalregime"]),
        ("CPFiscal", ["cpfiscal", "codigopostalfiscal", "codigopostal", "cp", "fiscalpostalcode"]),
        ("UsoCFDI", ["usocfdi", "uso", "cfdiuse"]),
        ("Contacto", ["contacto", "nombrecontacto", "contactname"]),
        ("Telefono", ["telefono", "celular", "tel", "phone"]),
        ("Correo", ["correo", "email", "correoelectronico"]),
        ("DireccionEntrega", ["direccionentrega", "direccion", "domicilio", "address"]),
        ("Sector", ["sector", "zona"]),
        ("Frecuente", ["frecuente", "clientefrecuente", "isfrequent"]),
        ("IngresoMensual", ["ingresomensual", "ingreso", "monthlyincome"]),
        ("LimiteCredito", ["limitecredito", "limite", "lineacredito", "creditlimit"]),
        ("DiasCredito", ["diascredito", "plazo", "dias", "creditdays"]),
    ];

    public async Task<ImportReport> ImportAsync(Stream content, string fileName, bool dryRun, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var table = SpreadsheetReader.Read(content, fileName);
        var map = Columns.ToDictionary(column => column.Header, column => table.Column(column.Aliases));
        if (map["RazonSocial"] < 0)
        {
            throw new BadRequestException("Falta la columna obligatoria RazonSocial. Descarga la plantilla para ver el formato esperado.", "import.missing_columns");
        }

        string Cell(SpreadsheetRow row, string column) =>
            map[column] is var index and >= 0 && index < row.Cells.Count ? row.Cells[index].Trim() : string.Empty;

        var existing = await db.Customers.ToListAsync(cancellationToken);
        var byCode = existing.ToDictionary(item => item.CustomerCode, StringComparer.OrdinalIgnoreCase);
        var byRfc = existing.Where(item => item.IsActive && item.TaxId is not null).GroupBy(item => item.TaxId!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var byName = existing.Where(item => item.IsActive).GroupBy(item => item.LegalName.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var takenCodes = existing.Select(item => item.CustomerCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var errors = new ImportErrorList();
        var seenRows = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var creditChanges = new List<(Customer Customer, bool Candidate, decimal? Limit, int Days)>();
        int created = 0, updated = 0, unchanged = 0;
        var now = clock.UtcNow;
        var sourceName = Path.GetFileName(fileName);

        foreach (var row in table.Rows)
        {
            var before = errors.Count;
            var (draft, problems) = CustomerRules.Normalize(Cell(row, "RazonSocial"), Cell(row, "RFC"), Cell(row, "RegimenFiscal"), Cell(row, "CPFiscal"),
                Cell(row, "UsoCFDI"), Cell(row, "Contacto"), Cell(row, "Telefono"), Cell(row, "Correo"), Cell(row, "DireccionEntrega"), Cell(row, "Sector"),
                company.PostalCode);
            foreach (var (field, message) in problems) errors.Add(row.RowNumber, field, message);

            var code = CustomerRules.Blank(Cell(row, "Clave"));
            if (code?.Length > 50) errors.Add(row.RowNumber, "Clave", "La clave admite hasta 50 caracteres.");

            bool? frequent = null;
            try { frequent = SpreadsheetReader.ParseBoolean(Cell(row, "Frecuente")); }
            catch (FormatException) { errors.Add(row.RowNumber, "Frecuente", "Usa Sí o No."); }

            decimal? income = ParseAmount(row, "IngresoMensual", Cell(row, "IngresoMensual"), errors);
            decimal? limit = ParseAmount(row, "LimiteCredito", Cell(row, "LimiteCredito"), errors);
            int? days = null;
            var daysText = Cell(row, "DiasCredito");
            if (daysText.Length > 0)
            {
                if (int.TryParse(daysText, out var parsedDays) && parsedDays is >= 0 and <= 180) days = parsedDays;
                else errors.Add(row.RowNumber, "DiasCredito", "Los días de crédito deben ser un entero entre 0 y 180 (0 = solo contado).");
            }
            if (limit is > 0 && days is null) errors.Add(row.RowNumber, "DiasCredito", "Indica los días de crédito junto con el límite.");

            var key = code ?? draft.TaxId ?? draft.LegalName;
            if (seenRows.TryGetValue(key, out var firstRow)) errors.Add(row.RowNumber, code is not null ? "Clave" : draft.TaxId is not null ? "RFC" : "RazonSocial",
                $"Cliente repetido en el archivo (fila {firstRow}).");
            else seenRows[key] = row.RowNumber;

            if (errors.Count > before) continue;

            var customer = code is not null && byCode.TryGetValue(code, out var found) ? found
                : draft.TaxId is not null && byRfc.TryGetValue(draft.TaxId, out var foundRfc) ? foundRfc
                : byName.GetValueOrDefault(draft.LegalName.Trim());

            if (customer is not null && draft.TaxId is not null && byRfc.TryGetValue(draft.TaxId, out var rfcOwner) && rfcOwner.Id != customer.Id)
            {
                errors.Add(row.RowNumber, "RFC", $"El RFC {draft.TaxId} ya pertenece al cliente {rfcOwner.CustomerCode}.");
                continue;
            }

            if (customer is null)
            {
                code ??= CustomerRules.NextCode(draft.TaxId, takenCodes, takenCodes.Count + 1);
                customer = new Customer { CustomerCode = code, CreatedAtUtc = now };
                CustomerRules.Apply(customer, draft, now);
                db.Customers.Add(customer);
                takenCodes.Add(code);
                byCode[code] = customer;
                if (draft.TaxId is not null) byRfc[draft.TaxId] = customer;
                byName[customer.LegalName] = customer;
                created++;
            }
            else if (Merge(customer, draft, now))
            {
                updated++;
            }
            else
            {
                unchanged++;
            }

            if (income is not null && customer.DeclaredMonthlyIncome != income) { customer.DeclaredMonthlyIncome = income; customer.UpdatedAtUtc = now; }
            if (frequent is not null && customer.FrequencyOverride != frequent)
            {
                customer.FrequencyOverride = frequent;
                customer.FrequencyOverrideReason = $"Cliente existente importado de {sourceName} ({currentUser.Username ?? userId})";
                customer.UpdatedAtUtc = now;
            }

            if (days is not null) creditChanges.Add((customer, days > 0, limit, days.Value));
        }

        var applied = !dryRun && errors.Count == 0;
        var queued = 0;
        if (applied)
        {
            await db.SaveChangesAsync(cancellationToken);
            foreach (var (customer, candidate, limit, days) in creditChanges)
            {
                if (await credit.QueueManualChangeAsync(customer, candidate, limit, days, cancellationToken) is { } request)
                {
                    request.Reason = $"Importación de clientes existentes ({sourceName}): pendiente de autorización de Dirección.";
                    queued++;
                }
            }

            if (queued > 0) await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Importación de clientes {File} por {UserId}: {Created} nuevos, {Updated} actualizados, {Unchanged} sin cambios, {Queued} líneas pendientes",
                sourceName, userId, created, updated, unchanged, queued);
        }
        else
        {
            db.ChangeTracker.Clear();
        }

        return new ImportReport(Kind, sourceName, dryRun, applied, table.Rows.Count, created, updated, unchanged,
            errors.Count, errors.Items, map.Where(pair => pair.Value >= 0).Select(pair => pair.Key).ToList());
    }

    /// <summary>Actualiza solo los datos que trae el archivo; nunca borra lo capturado en el sistema.</summary>
    private static bool Merge(Customer customer, CustomerDraft draft, DateTime now)
    {
        var changed = false;
        void Set(string? value, Func<string?> get, Action<string> set)
        {
            if (value is null || string.Equals(get(), value, StringComparison.Ordinal)) return;
            set(value);
            changed = true;
        }

        Set(draft.LegalName, () => customer.LegalName, value => customer.LegalName = value);
        Set(draft.TaxId, () => customer.TaxId, value => customer.TaxId = value);
        Set(draft.FiscalRegime, () => customer.FiscalRegime, value => customer.FiscalRegime = value);
        Set(draft.FiscalPostalCode, () => customer.FiscalPostalCode, value => customer.FiscalPostalCode = value);
        Set(draft.CfdiUse, () => customer.CfdiUse, value => customer.CfdiUse = value);
        Set(draft.ContactName, () => customer.ContactName, value => customer.ContactName = value);
        Set(draft.Phone, () => customer.Phone, value => customer.Phone = value);
        Set(draft.Email, () => customer.Email, value => customer.Email = value);
        Set(draft.DefaultDeliveryAddress, () => customer.DefaultDeliveryAddress, value => customer.DefaultDeliveryAddress = value);
        Set(draft.DefaultSector, () => customer.DefaultSector, value => customer.DefaultSector = value);
        if (!customer.IsActive) { customer.IsActive = true; changed = true; }
        if (changed) customer.UpdatedAtUtc = now;
        return changed;
    }

    private static decimal? ParseAmount(SpreadsheetRow row, string column, string text, ImportErrorList errors)
    {
        if (text.Length == 0) return null;
        if (SpreadsheetReader.TryParseDecimal(text, out var value) && value >= 0) return Math.Round(value, 2);
        errors.Add(row.RowNumber, column, $"'{text}' no es un importe válido.");
        return null;
    }

    private static readonly string[][] SampleRows =
    [
        ["C-0102", "Grupo Constructor Ejemplo", "GCE150319AB9", "601", "97000", "G03", "Ana Pérez", "9991234567", "ana@ejemplo.mx", "Calle 60 #500, Centro, Mérida", "Centro", "Sí", "250000", "100000", "30"],
        ["C-0103", "Juan López (mostrador)", "", "", "", "", "", "9997654321", "", "Calle 21 #100, Chuburná", "Norte", "No", "", "", ""],
    ];

    public static string TemplateCsv() =>
        "﻿" + string.Join(',', Columns.Select(column => column.Header)) + "\r\n" +
        string.Concat(SampleRows.Select(row => string.Join(',', row.Select(cell => cell.Contains(',') ? $"\"{cell}\"" : cell)) + "\r\n"));

    public static byte[] TemplateXlsx()
    {
        var guide = new Dictionary<string, TemplateColumn>
        {
            ["Clave"] = new("Clave", "Clave del cliente en el sistema anterior. Vacía = se genera (CLI-RFC o CLI-N000001). Si ya existe, el cliente se actualiza.", Width: 12),
            ["RazonSocial"] = new("RazonSocial", "Nombre o razón social (3 a 250). Con RFC, tal como aparece en su constancia de situación fiscal.", true, Width: 30),
            ["RFC"] = new("RFC", "Opcional. Sin RFC el cliente factura como público en general. Con RFC se exigen RegimenFiscal y CPFiscal.", Width: 15),
            ["RegimenFiscal"] = new("RegimenFiscal", "Clave c_RegimenFiscal (601, 612, 626…). Obligatoria si hay RFC.", Width: 12),
            ["CPFiscal"] = new("CPFiscal", "Código postal del domicilio fiscal (5 dígitos). Obligatorio si hay RFC.", Width: 10),
            ["UsoCFDI"] = new("UsoCFDI", "Clave c_UsoCFDI. Vacío = G03 (gastos en general).", Width: 9),
            ["Contacto"] = new("Contacto", "Persona de contacto.", Width: 18),
            ["Telefono"] = new("Telefono", "Celular de 10 dígitos (se aceptan espacios, guiones y +52).", Width: 14),
            ["Correo"] = new("Correo", "Correo electrónico.", Width: 22),
            ["DireccionEntrega"] = new("DireccionEntrega", "Dirección de entrega habitual.", Width: 32),
            ["Sector"] = new("Sector", "Zona o sector de entrega (Norte, Centro…).", Width: 10),
            ["Frecuente"] = new("Frecuente", "Sí = conservar como cliente frecuente (precios de frecuente) aunque aún no tenga compras en Digipac.", Kind: TemplateColumnKind.YesNo, Width: 10),
            ["IngresoMensual"] = new("IngresoMensual", "Ingreso mensual comprobable (para la capacidad de pago).", Kind: TemplateColumnKind.Number, Width: 14),
            ["LimiteCredito"] = new("LimiteCredito", "Límite de la línea que tenía. Queda PENDIENTE de autorización de Dirección; no se aplica solo.", Kind: TemplateColumnKind.Number, Width: 14),
            ["DiasCredito"] = new("DiasCredito", "Días de crédito (0 = solo contado). Obligatorio si hay límite.", Kind: TemplateColumnKind.Number, Width: 11),
        };

        return XlsxTemplateWriter.Build(new XlsxTemplate(
            "Plantilla de clientes existentes",
            "Construpac · Digipac — Una fila por cliente. Captura en la hoja «Datos».",
            Columns.Select(column => guide[column.Header]).ToList(),
            SampleRows,
            [
                "No cambies ni reordenes los encabezados de la hoja «Datos»: la importación los usa para reconocer cada columna.",
                "Encabezado azul = obligatoria; marino = opcional.",
                "Cada cliente se busca por Clave, después por RFC y después por nombre: reimportar el archivo no duplica clientes.",
                "Las columnas vacías no borran datos que ya existan en Digipac.",
                "Las líneas de crédito importadas quedan pendientes: Dirección las autoriza en Clientes (control de cuatro ojos).",
                "Las filas sombreadas son ejemplos: reemplázalas o bórralas antes de importar.",
                "Usa primero «Validar». Con un solo error no se guarda ninguna fila.",
            ]));
    }
}
