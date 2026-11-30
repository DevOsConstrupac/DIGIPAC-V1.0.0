using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace Digipac.Services.Accounting;

public sealed record PacStampResult(
    bool Success,
    string? Uuid,
    string? StampedXml,
    DateTime? StampedAtUtc,
    string? SatCertificateNumber,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static PacStampResult Fail(string code, string message) => new(false, null, null, null, null, code, message);
}

public sealed record PacCancelResult(bool Success, string? Status, string? ErrorMessage);

/// <summary>
/// Adaptador hacia el Proveedor Autorizado de Certificación. Las implementaciones reciben el XML del comprobante
/// (CFDI 4.0 sin timbre) y devuelven el XML timbrado con su UUID.
/// </summary>
public interface IFacturacionPacService
{
    string ProviderName { get; }

    bool IsSandbox { get; }

    Task<PacStampResult> TimbrarAsync(string xml, CancellationToken cancellationToken);

    /// <summary>
    /// Timbrado idempotente: si el PAC ya timbró un comprobante con esta clave devuelve el mismo UUID en lugar de
    /// timbrar otro. Un PAC sin soporte de idempotencia recae en <see cref="TimbrarAsync(string, CancellationToken)"/>.
    /// </summary>
    Task<PacStampResult> TimbrarAsync(string xml, string idempotencyKey, CancellationToken cancellationToken) => TimbrarAsync(xml, cancellationToken);

    /// <summary>Consulta un timbrado previo por su clave; null si el PAC no lo tiene (o no soporta la consulta).</summary>
    Task<PacStampResult?> ConsultarAsync(string idempotencyKey, CancellationToken cancellationToken) => Task.FromResult<PacStampResult?>(null);

    Task<PacCancelResult> CancelarAsync(string uuid, string issuerRfc, string reason, string? replacementUuid, CancellationToken cancellationToken);
}

/// <summary>Variables PAC_API_URL, PAC_USER, PAC_PASSWORD y PAC_SANDBOX_MODE (o la sección Pac).</summary>
public sealed record PacSettings(string? ApiUrl, string? User, string? Password, bool SandboxMode)
{
    public static PacSettings FromConfiguration(IConfiguration configuration)
    {
        static string? Read(IConfiguration configuration, string env, string key)
        {
            var value = configuration[env] ?? configuration[key];
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        var sandboxRaw = Read(configuration, "PAC_SANDBOX_MODE", "Pac:SandboxMode");
        var sandbox = sandboxRaw is null || !bool.TryParse(sandboxRaw, out var parsed) || parsed;

        return new PacSettings(
            Read(configuration, "PAC_API_URL", "Pac:ApiUrl"),
            Read(configuration, "PAC_USER", "Pac:User"),
            Read(configuration, "PAC_PASSWORD", "Pac:Password"),
            sandbox);
    }

    /// <summary>Fuera de Sandbox, sin URL o credenciales no se arranca: timbrar con UUID simulado en producción sería peor.</summary>
    public void EnsureUsable()
    {
        if (SandboxMode) return;
        if (ApiUrl is null || !Uri.TryCreate(ApiUrl, UriKind.Absolute, out _) || User is null || Password is null)
        {
            throw new InvalidOperationException(
                "PAC_SANDBOX_MODE=false requiere PAC_API_URL (URL absoluta), PAC_USER y PAC_PASSWORD.");
        }
    }
}

/// <summary>
/// PAC simulado: valida estructura y aritmética del comprobante como lo haría el SAT, genera un UUID v4 y agrega el
/// complemento TimbreFiscalDigital 1.1. Los sellos son simulados: el XML no tiene validez fiscal.
/// </summary>
public sealed class SandboxPacService(TimeProvider time) : IFacturacionPacService
{
    public const string Provider = "Sandbox";
    public const string SandboxSatCertificate = "30001000000500003416";
    public const string SandboxPacRfc = "SPR190613I52";

    private static readonly XNamespace Cfdi = CfdiXmlBuilder.CfdiNamespace;
    private static readonly XNamespace Tfd = "http://www.sat.gob.mx/TimbreFiscalDigital";
    private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";

    public string ProviderName => Provider;

    public bool IsSandbox => true;

    /// <summary>Timbrados por clave de idempotencia (memoria del PAC simulado).</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, PacStampResult> _byKey = new(StringComparer.Ordinal);

    public Task<PacStampResult> TimbrarAsync(string xml, CancellationToken cancellationToken) => Stamp(xml, null);

    public Task<PacStampResult> TimbrarAsync(string xml, string idempotencyKey, CancellationToken cancellationToken)
    {
        if (_byKey.TryGetValue(idempotencyKey, out var previous)) return Task.FromResult(previous);
        return Stamp(xml, idempotencyKey);
    }

    public Task<PacStampResult?> ConsultarAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        Task.FromResult(_byKey.TryGetValue(idempotencyKey, out var previous) ? previous : null);

    /// <summary>UUID v4 derivado de la clave: el mismo comprobante recibe el mismo UUID aunque el proceso se reinicie.</summary>
    public static string UuidFor(string idempotencyKey)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(idempotencyKey))[..16];
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x40);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        var hex = Convert.ToHexString(bytes);
        return $"{hex[..8]}-{hex[8..12]}-{hex[12..16]}-{hex[16..20]}-{hex[20..]}";
    }

    private Task<PacStampResult> Stamp(string xml, string? idempotencyKey)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(xml);
        }
        catch (System.Xml.XmlException exception)
        {
            return Task.FromResult(PacStampResult.Fail("CFDI40101", $"XML mal formado: {exception.Message}"));
        }

        var root = document.Root;
        if (root is null || root.Name != Cfdi + "Comprobante" || (string?)root.Attribute("Version") != "4.0")
        {
            return Task.FromResult(PacStampResult.Fail("CFDI40102", "El comprobante debe ser CFDI versión 4.0."));
        }

        if (root.Element(Cfdi + "Complemento")?.Element(Tfd + "TimbreFiscalDigital") is not null)
        {
            return Task.FromResult(PacStampResult.Fail("CFDI40103", "El comprobante ya contiene un timbre fiscal."));
        }

        var arithmetic = CheckTotals(root);
        if (arithmetic is not null)
        {
            return Task.FromResult(PacStampResult.Fail("CFDI40108", arithmetic));
        }

        var uuid = idempotencyKey is null ? Guid.NewGuid().ToString("D").ToUpperInvariant() : UuidFor(idempotencyKey);
        var stampedAt = time.GetUtcNow().UtcDateTime;
        var cfdSeal = (string?)root.Attribute("Sello") ?? string.Empty;
        var satSeal = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(uuid + cfdSeal + xml)));

        var complement = root.Element(Cfdi + "Complemento");
        if (complement is null)
        {
            complement = new XElement(Cfdi + "Complemento");
            root.Add(complement);
        }

        complement.Add(new XElement(Tfd + "TimbreFiscalDigital",
            new XAttribute(XNamespace.Xmlns + "tfd", Tfd),
            new XAttribute(Xsi + "schemaLocation", "http://www.sat.gob.mx/TimbreFiscalDigital http://www.sat.gob.mx/sitio_internet/cfd/TimbreFiscalDigital/TimbreFiscalDigitalv11.xsd"),
            new XAttribute("Version", "1.1"),
            new XAttribute("UUID", uuid),
            new XAttribute("FechaTimbrado", stampedAt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)),
            new XAttribute("RfcProvCertif", SandboxPacRfc),
            new XAttribute("SelloCFD", cfdSeal),
            new XAttribute("NoCertificadoSAT", SandboxSatCertificate),
            new XAttribute("SelloSAT", satSeal)));

        var stamped = document.Declaration + Environment.NewLine + document.ToString(SaveOptions.DisableFormatting);
        var result = new PacStampResult(true, uuid, stamped, stampedAt, SandboxSatCertificate, null, null);
        // Dos reintentos simultáneos con la misma clave: gana el primero y ambos reciben el mismo resultado.
        return Task.FromResult(idempotencyKey is null ? result : _byKey.GetOrAdd(idempotencyKey, result));
    }

    public Task<PacCancelResult> CancelarAsync(string uuid, string issuerRfc, string reason, string? replacementUuid, CancellationToken cancellationToken) =>
        Task.FromResult(new PacCancelResult(true, "Cancelado sin aceptación", null));

    /// <summary>Total = SubTotal − Descuento + Traslados (solo tipo I; el REP lleva SubTotal y Total en 0).</summary>
    private static string? CheckTotals(XElement root)
    {
        if ((string?)root.Attribute("TipoDeComprobante") is not ("I" or "E")) return null;

        static decimal Amount(XElement element, string name) =>
            decimal.TryParse((string?)element.Attribute(name), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : 0m;

        var subtotal = Amount(root, "SubTotal");
        var discount = Amount(root, "Descuento");
        var total = Amount(root, "Total");
        var taxes = root.Element(Cfdi + "Impuestos") is { } impuestos ? Amount(impuestos, "TotalImpuestosTrasladados") : 0m;

        var conceptsTotal = root.Element(Cfdi + "Conceptos")?.Elements(Cfdi + "Concepto").Sum(item => Amount(item, "Importe")) ?? 0m;
        if (Math.Abs(conceptsTotal - subtotal) > 0.01m)
        {
            return $"El SubTotal ({subtotal:0.00}) no coincide con la suma de importes de los conceptos ({conceptsTotal:0.00}).";
        }

        var expected = subtotal - discount + taxes;
        return Math.Abs(expected - total) > 0.01m
            ? $"El Total ({total:0.00}) no coincide con SubTotal − Descuento + Impuestos ({expected:0.00})."
            : null;
    }
}

/// <summary>
/// Cliente REST genérico. Facturama, SW SmarterWEB y otros PAC tienen contratos distintos: este adaptador sigue el
/// contrato documentado en Documentation/Contabilidad.md (POST /stamp y /cancel con Basic auth); para un PAC concreto
/// se implementa otro IFacturacionPacService con su SDK o API y se registra en Program.cs.
/// </summary>
public sealed class RestPacService(HttpClient http, ILogger<RestPacService> logger) : IFacturacionPacService
{
    public string ProviderName => $"REST {http.BaseAddress?.Host}";

    public bool IsSandbox => false;

    public static void Configure(HttpClient client, PacSettings settings)
    {
        client.BaseAddress = new Uri(settings.ApiUrl!.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(30);
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.User}:{settings.Password}"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
    }

    public Task<PacStampResult> TimbrarAsync(string xml, CancellationToken cancellationToken) => StampAsync(xml, null, cancellationToken);

    /// <summary>Envía la clave en el encabezado Idempotency-Key: el PAC devuelve el timbrado previo si ya existe.</summary>
    public Task<PacStampResult> TimbrarAsync(string xml, string idempotencyKey, CancellationToken cancellationToken) => StampAsync(xml, idempotencyKey, cancellationToken);

    /// <summary>GET stamp/{clave}: 200 con el timbrado previo, 404 si no existe.</summary>
    public async Task<PacStampResult?> ConsultarAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync($"stamp/{Uri.EscapeDataString(idempotencyKey)}", cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound || !response.IsSuccessStatusCode) return null;
            return await ReadStampAsync(response, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or FormatException or System.Text.Json.JsonException or InvalidOperationException)
        {
            logger.LogWarning(exception, "No se pudo consultar al PAC el timbrado previo.");
            return null;
        }
    }

    private async Task<PacStampResult> StampAsync(string xml, string? idempotencyKey, CancellationToken cancellationToken)
    {
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, "stamp")
            {
                Content = JsonContent.Create(new StampRequest(Convert.ToBase64String(Encoding.UTF8.GetBytes(xml)))),
            };
            if (idempotencyKey is not null) message.Headers.Add("Idempotency-Key", idempotencyKey);
            using var response = await http.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("El PAC rechazó el timbrado ({Status}): {Body}", (int)response.StatusCode, body);
                return PacStampResult.Fail($"HTTP{(int)response.StatusCode}", Truncate(body, 1500));
            }

            return await ReadStampAsync(response, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or FormatException or System.Text.Json.JsonException or InvalidOperationException)
        {
            logger.LogWarning(exception, "Falla de comunicación con el PAC.");
            return PacStampResult.Fail("PAC_UNAVAILABLE", $"No fue posible comunicarse con el PAC: {exception.Message}");
        }
    }

    public async Task<PacCancelResult> CancelarAsync(string uuid, string issuerRfc, string reason, string? replacementUuid, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("cancel", new CancelRequest(uuid, issuerRfc, reason, replacementUuid), cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return response.IsSuccessStatusCode
                ? new PacCancelResult(true, Truncate(body, 200), null)
                : new PacCancelResult(false, null, Truncate(body, 1500));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return new PacCancelResult(false, null, $"No fue posible comunicarse con el PAC: {exception.Message}");
        }
    }

    private static async Task<PacStampResult> ReadStampAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadFromJsonAsync<StampResponse>(cancellationToken)
                      ?? throw new InvalidOperationException("Respuesta vacía del PAC.");
        var stampedXml = payload.Xml is null ? null : Encoding.UTF8.GetString(Convert.FromBase64String(payload.Xml));
        return payload.Uuid is null || stampedXml is null
            ? PacStampResult.Fail("PAC_INVALID_RESPONSE", "El PAC no devolvió UUID o XML timbrado.")
            : new PacStampResult(true, payload.Uuid.ToUpperInvariant(), stampedXml,
                payload.StampedAt?.ToUniversalTime() ?? DateTime.UtcNow, payload.SatCertificateNumber, null, null);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    private sealed record StampRequest([property: JsonPropertyName("xml")] string Xml);

    private sealed record StampResponse(
        [property: JsonPropertyName("uuid")] string? Uuid,
        [property: JsonPropertyName("xml")] string? Xml,
        [property: JsonPropertyName("fechaTimbrado")] DateTime? StampedAt,
        [property: JsonPropertyName("noCertificadoSAT")] string? SatCertificateNumber);

    private sealed record CancelRequest(
        [property: JsonPropertyName("uuid")] string Uuid,
        [property: JsonPropertyName("rfcEmisor")] string IssuerRfc,
        [property: JsonPropertyName("motivo")] string Reason,
        [property: JsonPropertyName("folioSustitucion")] string? ReplacementUuid);
}
