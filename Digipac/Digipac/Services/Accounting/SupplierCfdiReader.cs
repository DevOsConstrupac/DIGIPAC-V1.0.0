using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Digipac.Errors;

namespace Digipac.Services.Accounting;

/// <summary>Datos de un CFDI de ingreso recibido de un proveedor, ya validado en estructura y aritmética.</summary>
public sealed record SupplierCfdi(
    string Version,
    string Uuid,
    string? Series,
    string Folio,
    DateTime IssueDate,
    string IssuerRfc,
    string IssuerName,
    string ReceiverRfc,
    string Currency,
    decimal? ExchangeRate,
    decimal Subtotal,
    decimal Discount,
    decimal TaxTransferred,
    decimal WithheldVat,
    decimal WithheldIsr,
    decimal Total,
    string? PaymentMethod,
    string? PaymentForm);

/// <summary>
/// Lee el XML de un CFDI 3.3 / 4.0 de proveedor. Sin DTD ni resolución externa (XXE) y con tamaño acotado. Solo acepta
/// comprobantes de ingreso (I) timbrados; comprueba Subtotal − Descuento + Traslados − Retenciones = Total. La validez
/// ante el SAT (estatus del UUID) no se consulta aquí.
/// </summary>
public static class SupplierCfdiReader
{
    public const int MaxCharacters = 2_000_000;

    private static readonly string[] Namespaces = ["http://www.sat.gob.mx/cfd/4", "http://www.sat.gob.mx/cfd/3"];
    private static readonly XNamespace Tfd = "http://www.sat.gob.mx/TimbreFiscalDigital";
    private const decimal ArithmeticTolerance = 0.05m;

    public static SupplierCfdi Read(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) throw Invalid("El XML del CFDI está vacío.", "payables.xml_empty");
        if (xml.Length > MaxCharacters) throw Invalid("El XML del CFDI excede 2 MB.", "payables.xml_too_large");

        XDocument document;
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxCharacters,
                IgnoreComments = true,
            };
            using var reader = XmlReader.Create(new StringReader(xml.TrimStart('﻿')), settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException error)
        {
            throw Invalid($"El archivo no es un XML válido: {error.Message}", "payables.xml_invalid");
        }

        var root = document.Root;
        if (root is null || root.Name.LocalName != "Comprobante" || !Namespaces.Contains(root.Name.NamespaceName))
        {
            throw Invalid("El XML no es un CFDI (falta cfdi:Comprobante 3.3 o 4.0).", "payables.xml_not_cfdi");
        }

        XNamespace cfdi = root.Name.NamespaceName;
        var type = Attr(root, "TipoDeComprobante");
        if (!string.Equals(type, "I", StringComparison.OrdinalIgnoreCase))
        {
            throw Invalid($"Solo se registran CFDI de ingreso (I); este es de tipo «{type}».", "payables.xml_not_income");
        }

        var uuid = root.Element(cfdi + "Complemento")?.Element(Tfd + "TimbreFiscalDigital")?.Attribute("UUID")?.Value?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(uuid) || !Guid.TryParse(uuid, out _))
        {
            throw Invalid("El CFDI no está timbrado (falta el UUID del TimbreFiscalDigital).", "payables.xml_not_stamped");
        }

        var issuer = root.Element(cfdi + "Emisor") ?? throw Invalid("El CFDI no tiene Emisor.", "payables.xml_invalid");
        var receiver = root.Element(cfdi + "Receptor") ?? throw Invalid("El CFDI no tiene Receptor.", "payables.xml_invalid");
        var taxes = root.Element(cfdi + "Impuestos");
        var withholdings = taxes?.Element(cfdi + "Retenciones")?.Elements(cfdi + "Retencion").ToList() ?? [];

        var subtotal = Amount(root, "SubTotal", required: true);
        var discount = Amount(root, "Descuento");
        var transferred = taxes is null ? 0m : Amount(taxes, "TotalImpuestosTrasladados");
        var withheldIsr = withholdings.Where(item => Attr(item, "Impuesto") == "001").Sum(item => Amount(item, "Importe"));
        var withheldVat = withholdings.Where(item => Attr(item, "Impuesto") == "002").Sum(item => Amount(item, "Importe"));
        var total = Amount(root, "Total", required: true);
        if (Math.Abs(subtotal - discount + transferred - withheldIsr - withheldVat - total) > ArithmeticTolerance)
        {
            throw Invalid($"El CFDI no cuadra: SubTotal {subtotal:0.00} − Descuento {discount:0.00} + Traslados {transferred:0.00} − " +
                          $"Retenciones {withheldIsr + withheldVat:0.00} ≠ Total {total:0.00}.", "payables.xml_totals_mismatch");
        }

        var currency = (Attr(root, "Moneda") ?? "MXN").Trim().ToUpperInvariant();
        var rate = Attr(root, "TipoCambio") is { } rateText ? ParseDecimal(rateText, "TipoCambio") : (decimal?)null;
        var issued = Attr(root, "Fecha") ?? throw Invalid("El CFDI no tiene Fecha.", "payables.xml_invalid");
        if (!DateTime.TryParse(issued, CultureInfo.InvariantCulture, DateTimeStyles.None, out var issueDate))
        {
            throw Invalid($"Fecha del CFDI inválida: «{issued}».", "payables.xml_invalid");
        }

        return new SupplierCfdi(
            Attr(root, "Version") ?? "4.0",
            uuid,
            Clean(Attr(root, "Serie")),
            Clean(Attr(root, "Folio")) ?? uuid[..8],
            issueDate.Date,
            (Attr(issuer, "Rfc") ?? string.Empty).Trim().ToUpperInvariant(),
            (Attr(issuer, "Nombre") ?? string.Empty).Trim(),
            (Attr(receiver, "Rfc") ?? string.Empty).Trim().ToUpperInvariant(),
            currency,
            rate,
            subtotal,
            discount,
            transferred,
            withheldVat,
            withheldIsr,
            total,
            Clean(Attr(root, "MetodoPago"))?.ToUpperInvariant(),
            Clean(Attr(root, "FormaPago")));
    }

    private static string? Attr(XElement element, string name) => element.Attribute(name)?.Value;

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static decimal Amount(XElement element, string name, bool required = false)
    {
        var text = Attr(element, name);
        if (text is null)
        {
            return required ? throw Invalid($"Al CFDI le falta el atributo {name}.", "payables.xml_invalid") : 0m;
        }

        return ParseDecimal(text, name);
    }

    private static decimal ParseDecimal(string text, string name) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0
            ? value
            : throw Invalid($"Valor inválido en {name}: «{text}».", "payables.xml_invalid");

    private static BadRequestException Invalid(string message, string code) => new(message, code);
}
