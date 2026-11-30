using System.Text.RegularExpressions;
using Digipac.Models;

namespace Digipac.Services.Accounting;

/// <summary>
/// Datos fiscales del emisor (sección Company). Los valores por omisión son los del contribuyente de pruebas
/// del SAT, útiles solo en modo Sandbox; en producción se configuran con Company__* (ver Documentation/Contabilidad.md).
/// </summary>
public sealed record CompanyFiscalProfile(
    string LegalName,
    string Rfc,
    string FiscalRegime,
    string PostalCode,
    string InvoiceSerie,
    string PaymentSerie,
    string CreditNoteSerie = "NC")
{
    public static CompanyFiscalProfile FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection("Company");
        return new CompanyFiscalProfile(
            Clean(section["LegalName"]) ?? "ESCUELA KEMPER URGATE",
            (Clean(section["Rfc"]) ?? "EKU9003173C9").ToUpperInvariant(),
            Clean(section["FiscalRegime"]) ?? "601",
            Clean(section["PostalCode"]) ?? "42501",
            Clean(section["InvoiceSerie"]) ?? "A",
            Clean(section["PaymentSerie"]) ?? "P",
            Clean(section["CreditNoteSerie"]) ?? "NC");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Catálogos del Anexo 20 (CFDI 4.0) que usa el módulo.</summary>
public static class SatCatalogs
{
    public const string GenericRfc = "XAXX010101000";
    public const string GenericName = "PUBLICO EN GENERAL";
    public const string GenericRegime = "616";
    public const string NoTaxEffectsUse = "S01";
    public const string PaymentsUse = "CP01";
    /// <summary>G02 · Devoluciones, descuentos o bonificaciones: uso de la nota de crédito.</summary>
    public const string ReturnsUse = "G02";

    public const string Pue = "PUE";
    public const string Ppd = "PPD";
    public const string PaymentFormToDefine = "99";

    public const string DefaultProductKey = "01010101";
    public const string DefaultUnitKey = "H87";
    public const string PaymentProductKey = "84111506";
    public const string PaymentUnitKey = "ACT";

    public static readonly IReadOnlyDictionary<string, string> FiscalRegimes = new Dictionary<string, string>
    {
        ["601"] = "General de Ley Personas Morales",
        ["603"] = "Personas Morales con Fines no Lucrativos",
        ["605"] = "Sueldos y Salarios e Ingresos Asimilados a Salarios",
        ["606"] = "Arrendamiento",
        ["607"] = "Régimen de Enajenación o Adquisición de Bienes",
        ["608"] = "Demás ingresos",
        ["610"] = "Residentes en el Extranjero sin Establecimiento Permanente en México",
        ["611"] = "Ingresos por Dividendos (socios y accionistas)",
        ["612"] = "Personas Físicas con Actividades Empresariales y Profesionales",
        ["614"] = "Ingresos por intereses",
        ["615"] = "Régimen de los ingresos por obtención de premios",
        ["616"] = "Sin obligaciones fiscales",
        ["620"] = "Sociedades Cooperativas de Producción que optan por diferir sus ingresos",
        ["621"] = "Incorporación Fiscal",
        ["622"] = "Actividades Agrícolas, Ganaderas, Silvícolas y Pesqueras",
        ["623"] = "Opcional para Grupos de Sociedades",
        ["624"] = "Coordinados",
        ["625"] = "Actividades Empresariales con ingresos a través de Plataformas Tecnológicas",
        ["626"] = "Régimen Simplificado de Confianza",
    };

    private static readonly HashSet<string> CompanyRegimes = ["601", "603", "610", "620", "622", "623", "624", "626"];
    private static readonly HashSet<string> PersonRegimes = ["605", "606", "607", "608", "610", "611", "612", "614", "615", "616", "621", "625", "626"];

    public static readonly IReadOnlyDictionary<string, string> CfdiUses = new Dictionary<string, string>
    {
        ["G01"] = "Adquisición de mercancías",
        ["G02"] = "Devoluciones, descuentos o bonificaciones",
        ["G03"] = "Gastos en general",
        ["I01"] = "Construcciones",
        ["I02"] = "Mobiliario y equipo de oficina por inversiones",
        ["I03"] = "Equipo de transporte",
        ["I04"] = "Equipo de cómputo y accesorios",
        ["I05"] = "Dados, troqueles, moldes, matrices y herramental",
        ["I06"] = "Comunicaciones telefónicas",
        ["I07"] = "Comunicaciones satelitales",
        ["I08"] = "Otra maquinaria y equipo",
        ["D01"] = "Honorarios médicos, dentales y gastos hospitalarios",
        ["D02"] = "Gastos médicos por incapacidad o discapacidad",
        ["D03"] = "Gastos funerales",
        ["D04"] = "Donativos",
        ["D05"] = "Intereses reales pagados por créditos hipotecarios (casa habitación)",
        ["D06"] = "Aportaciones voluntarias al SAR",
        ["D07"] = "Primas por seguros de gastos médicos",
        ["D08"] = "Gastos de transportación escolar obligatoria",
        ["D09"] = "Depósitos en cuentas para el ahorro, primas de planes de pensiones",
        ["D10"] = "Pagos por servicios educativos (colegiaturas)",
        ["S01"] = "Sin efectos fiscales",
        ["CP01"] = "Pagos",
        ["CN01"] = "Nómina",
    };

    public static readonly IReadOnlyDictionary<string, string> CancellationReasons = new Dictionary<string, string>
    {
        ["01"] = "Comprobante emitido con errores con relación",
        ["02"] = "Comprobante emitido con errores sin relación",
        ["03"] = "No se llevó a cabo la operación",
        ["04"] = "Operación nominativa relacionada en una factura global",
    };

    private static readonly Regex RfcPattern = new(
        @"^([A-ZÑ&]{3,4})(\d{2})(0[1-9]|1[0-2])(0[1-9]|[12]\d|3[01])([A-Z\d]{2})([A\d])$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PostalCodePattern = new(@"^\d{5}$", RegexOptions.Compiled);

    /// <summary>c_FormaPago del SAT para cada instrumento de cobro.</summary>
    public static string PaymentFormFor(PaymentInstrument instrument) => instrument switch
    {
        PaymentInstrument.Cash => "01",
        PaymentInstrument.BankTransfer => "03",
        PaymentInstrument.CreditCard or PaymentInstrument.Card => "04",
        PaymentInstrument.ElectronicWallet => "05",
        PaymentInstrument.DebitCard => "28",
        _ => PaymentFormToDefine,
    };

    public static string RegimeLabel(string? code) =>
        code is not null && FiscalRegimes.TryGetValue(code, out var label) ? $"{code} - {label}" : code ?? string.Empty;

    public static bool IsValidRfc(string? rfc) => rfc is not null && RfcPattern.IsMatch(rfc);

    public static bool IsGenericRfc(string? rfc) => string.Equals(rfc, GenericRfc, StringComparison.Ordinal);

    /// <summary>Reglas del SAT que el PAC rechazaría (receptor, régimen, uso y código postal).</summary>
    public static IReadOnlyList<string> ValidateReceiver(
        string? rfc, string? name, string? regime, string? postalCode, string? cfdiUse, CfdiType type, string issuerPostalCode)
    {
        var problems = new List<string>();

        if (!IsValidRfc(rfc))
        {
            problems.Add($"RFC del receptor inválido «{rfc}»: debe tener 12 (moral) o 13 (física) caracteres con fecha válida.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            problems.Add("Falta el nombre o razón social del receptor (tal como aparece en su constancia de situación fiscal).");
        }

        if (regime is null || !FiscalRegimes.ContainsKey(regime))
        {
            problems.Add($"Régimen fiscal del receptor inválido «{regime}» (catálogo c_RegimenFiscal).");
        }
        else if (rfc is not null && IsValidRfc(rfc) && !IsGenericRfc(rfc))
        {
            var allowed = rfc.Length == 12 ? CompanyRegimes : PersonRegimes;
            if (!allowed.Contains(regime))
            {
                problems.Add($"El régimen {regime} no corresponde a una persona {(rfc.Length == 12 ? "moral" : "física")}.");
            }
        }

        if (postalCode is null || !PostalCodePattern.IsMatch(postalCode))
        {
            problems.Add($"Código postal fiscal del receptor inválido «{postalCode}»: deben ser 5 dígitos.");
        }

        if (cfdiUse is null || !CfdiUses.ContainsKey(cfdiUse))
        {
            problems.Add($"Uso de CFDI inválido «{cfdiUse}» (catálogo c_UsoCFDI).");
        }
        else if (type == CfdiType.Payment && cfdiUse != PaymentsUse)
        {
            problems.Add("Un complemento de pago debe usar el uso de CFDI CP01.");
        }
        else if (type == CfdiType.Income && cfdiUse is PaymentsUse or "CN01")
        {
            problems.Add($"El uso {cfdiUse} no aplica a una factura de ingreso.");
        }
        else if (cfdiUse.StartsWith('D') && rfc is { Length: 12 })
        {
            problems.Add($"El uso {cfdiUse} (deducción personal) solo aplica a personas físicas.");
        }

        if (IsGenericRfc(rfc))
        {
            if (regime != GenericRegime) problems.Add("Con RFC genérico el régimen debe ser 616 (Sin obligaciones fiscales).");
            if (cfdiUse != NoTaxEffectsUse && type == CfdiType.Income) problems.Add("Con RFC genérico el uso de CFDI debe ser S01.");
            if (postalCode != issuerPostalCode) problems.Add("Con RFC genérico el código postal debe ser el del lugar de expedición.");
        }

        return problems;
    }
}
