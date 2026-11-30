using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Digipac.Models;

namespace Digipac.Services.Accounting;

public sealed record CfdiLineInput(
    string ProductKey,
    string? Identification,
    decimal Quantity,
    string UnitKey,
    string Unit,
    string Description,
    decimal UnitPrice,
    decimal Amount,
    decimal Discount,
    bool Taxable,
    decimal IvaRatePercent,
    decimal IvaAmount,
    decimal IepsRatePercent,
    decimal IepsAmount);

/// <summary>Impuesto trasladado agrupado por tasa: Impuesto 002 (IVA) o 003 (IEPS).</summary>
public sealed record CfdiTaxGroup(string Tax, decimal RatePercent, decimal Base, decimal Amount);

public sealed record CfdiPaymentInput(
    DateTime PaidAtLocal,
    string PaymentForm,
    decimal Amount,
    int PartialityNumber,
    decimal PreviousBalance,
    decimal NewBalance,
    string RelatedUuid,
    string RelatedSerie,
    string RelatedFolio,
    IReadOnlyList<CfdiTaxGroup> Taxes);

/// <summary>Arma el XML del CFDI 4.0 (ingreso) y del complemento de recepción de pagos 2.0 (REP).</summary>
public static class CfdiXmlBuilder
{
    public static readonly XNamespace CfdiNamespace = "http://www.sat.gob.mx/cfd/4";
    private static readonly XNamespace Cfdi = CfdiNamespace;
    private static readonly XNamespace Pago20 = "http://www.sat.gob.mx/Pagos20";
    private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";

    private const string CfdiSchema = "http://www.sat.gob.mx/cfd/4 http://www.sat.gob.mx/sitio_internet/cfd/4/cfdv40.xsd";
    private const string PagosSchema = "http://www.sat.gob.mx/Pagos20 http://www.sat.gob.mx/sitio_internet/cfd/Pagos/Pagos20.xsd";

    public const string FreightProductKey = "78101802";
    public const string ServiceUnitKey = "E48";

    public static string BuildIncome(CfdiInvoice invoice, IReadOnlyList<CfdiLineInput> lines, DateTime issuedAtLocal) =>
        BuildWithConcepts(invoice, "I", lines, issuedAtLocal, relatedUuid: null);

    /// <summary>
    /// Nota de crédito (TipoDeComprobante E) por devolución: conceptos devueltos con sus impuestos, MetodoPago PUE y
    /// CfdiRelacionados TipoRelacion 01 («Nota de crédito de los documentos relacionados») con el UUID de la factura.
    /// </summary>
    public static string BuildEgress(CfdiInvoice creditNote, IReadOnlyList<CfdiLineInput> lines, DateTime issuedAtLocal, string relatedUuid) =>
        BuildWithConcepts(creditNote, "E", lines, issuedAtLocal, relatedUuid);

    public const string CreditNoteRelation = "01";

    private static string BuildWithConcepts(CfdiInvoice invoice, string type, IReadOnlyList<CfdiLineInput> lines, DateTime issuedAtLocal, string? relatedUuid)
    {
        var concepts = new XElement(Cfdi + "Conceptos");
        foreach (var line in lines)
        {
            var concept = new XElement(Cfdi + "Concepto",
                new XAttribute("ClaveProdServ", line.ProductKey),
                line.Identification is null ? null : new XAttribute("NoIdentificacion", Truncate(line.Identification, 100)),
                new XAttribute("Cantidad", Quantity(line.Quantity)),
                new XAttribute("ClaveUnidad", line.UnitKey),
                new XAttribute("Unidad", Truncate(line.Unit, 20)),
                new XAttribute("Descripcion", Truncate(line.Description, 1000)),
                new XAttribute("ValorUnitario", Price(line.UnitPrice)),
                new XAttribute("Importe", Money(line.Amount)),
                line.Discount > 0 ? new XAttribute("Descuento", Money(line.Discount)) : null,
                new XAttribute("ObjetoImp", line.Taxable ? "02" : "01"));

            if (line.Taxable)
            {
                var transfers = new XElement(Cfdi + "Traslados");
                var baseAmount = line.Amount - line.Discount;
                if (line.IepsRatePercent > 0)
                {
                    transfers.Add(Transfer(Cfdi + "Traslado", baseAmount, "003", line.IepsRatePercent, line.IepsAmount));
                }

                transfers.Add(Transfer(Cfdi + "Traslado", baseAmount + line.IepsAmount, "002", line.IvaRatePercent, line.IvaAmount));
                concept.Add(new XElement(Cfdi + "Impuestos", transfers));
            }

            concepts.Add(concept);
        }

        var groups = lines.Where(line => line.Taxable)
            .SelectMany(line => new[]
            {
                new CfdiTaxGroup("002", line.IvaRatePercent, line.Amount - line.Discount + line.IepsAmount, line.IvaAmount),
                line.IepsRatePercent > 0 ? new CfdiTaxGroup("003", line.IepsRatePercent, line.Amount - line.Discount, line.IepsAmount) : null,
            })
            .OfType<CfdiTaxGroup>()
            .GroupBy(group => (group.Tax, group.RatePercent))
            .Select(group => new CfdiTaxGroup(group.Key.Tax, group.Key.RatePercent, group.Sum(item => item.Base), group.Sum(item => item.Amount)))
            .OrderBy(group => group.Tax).ThenBy(group => group.RatePercent)
            .ToList();

        var root = Comprobante(invoice, type, issuedAtLocal,
            invoice.PaymentFormCode is null ? null : new XAttribute("FormaPago", invoice.PaymentFormCode),
            new XAttribute("MetodoPago", type == "E" ? SatCatalogs.Pue : invoice.PaymentMethodCode ?? SatCatalogs.Pue),
            new XAttribute("SubTotal", Money(invoice.Subtotal)),
            invoice.Discount > 0 ? new XAttribute("Descuento", Money(invoice.Discount)) : null,
            new XAttribute("Moneda", invoice.Currency),
            new XAttribute("Total", Money(invoice.Total)));

        if (relatedUuid is not null)
        {
            // El SAT exige CfdiRelacionados antes del Emisor.
            root.Add(new XElement(Cfdi + "CfdiRelacionados", new XAttribute("TipoRelacion", CreditNoteRelation),
                new XElement(Cfdi + "CfdiRelacionado", new XAttribute("UUID", relatedUuid))));
        }

        root.Add(Issuer(invoice), Receiver(invoice), concepts);

        if (groups.Count > 0)
        {
            root.Add(new XElement(Cfdi + "Impuestos",
                new XAttribute("TotalImpuestosTrasladados", Money(groups.Sum(group => group.Amount))),
                new XElement(Cfdi + "Traslados", groups.Select(group => Transfer(Cfdi + "Traslado", group.Base, group.Tax, group.RatePercent, group.Amount)))));
        }

        return Seal(root);
    }

    public static string BuildPayment(CfdiInvoice complement, CfdiPaymentInput payment, DateTime issuedAtLocal)
    {
        var root = Comprobante(complement, "P", issuedAtLocal,
            new XAttribute("SubTotal", "0"),
            new XAttribute("Moneda", "XXX"),
            new XAttribute("Total", "0"));

        root.Add(Issuer(complement), Receiver(complement),
            new XElement(Cfdi + "Conceptos",
                new XElement(Cfdi + "Concepto",
                    new XAttribute("ClaveProdServ", SatCatalogs.PaymentProductKey),
                    new XAttribute("Cantidad", "1"),
                    new XAttribute("ClaveUnidad", SatCatalogs.PaymentUnitKey),
                    new XAttribute("Descripcion", "Pago"),
                    new XAttribute("ValorUnitario", "0"),
                    new XAttribute("Importe", "0"),
                    new XAttribute("ObjetoImp", "01"))));

        var documentTaxes = new XElement(Pago20 + "TrasladosDR",
            payment.Taxes.Select(tax => new XElement(Pago20 + "TrasladoDR",
                new XAttribute("BaseDR", Money(tax.Base)),
                new XAttribute("ImpuestoDR", tax.Tax),
                new XAttribute("TipoFactorDR", "Tasa"),
                new XAttribute("TasaOCuotaDR", Rate(tax.RatePercent)),
                new XAttribute("ImporteDR", Money(tax.Amount)))));

        var paymentTaxes = new XElement(Pago20 + "TrasladosP",
            payment.Taxes.Select(tax => new XElement(Pago20 + "TrasladoP",
                new XAttribute("BaseP", Money(tax.Base)),
                new XAttribute("ImpuestoP", tax.Tax),
                new XAttribute("TipoFactorP", "Tasa"),
                new XAttribute("TasaOCuotaP", Rate(tax.RatePercent)),
                new XAttribute("ImporteP", Money(tax.Amount)))));

        var totals = new XElement(Pago20 + "Totales");
        foreach (var tax in payment.Taxes.Where(tax => tax.Tax == "002"))
        {
            var suffix = tax.RatePercent switch { 16m => "16", 8m => "8", 0m => "0", _ => null };
            if (suffix is null) continue;
            totals.Add(new XAttribute($"TotalTrasladosBaseIVA{suffix}", Money(tax.Base)));
            totals.Add(new XAttribute($"TotalTrasladosImpuestoIVA{suffix}", Money(tax.Amount)));
        }

        totals.Add(new XAttribute("MontoTotalPagos", Money(payment.Amount)));

        var hasTaxes = payment.Taxes.Count > 0;
        var related = new XElement(Pago20 + "DoctoRelacionado",
            new XAttribute("IdDocumento", payment.RelatedUuid),
            new XAttribute("Serie", payment.RelatedSerie),
            new XAttribute("Folio", payment.RelatedFolio),
            new XAttribute("MonedaDR", "MXN"),
            new XAttribute("EquivalenciaDR", "1"),
            new XAttribute("NumParcialidad", payment.PartialityNumber.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("ImpSaldoAnt", Money(payment.PreviousBalance)),
            new XAttribute("ImpPagado", Money(payment.Amount)),
            new XAttribute("ImpSaldoInsoluto", Money(payment.NewBalance)),
            new XAttribute("ObjetoImpDR", hasTaxes ? "02" : "01"),
            hasTaxes ? new XElement(Pago20 + "ImpuestosDR", documentTaxes) : null);

        root.Add(new XElement(Cfdi + "Complemento",
            new XElement(Pago20 + "Pagos",
                new XAttribute(XNamespace.Xmlns + "pago20", Pago20),
                new XAttribute(Xsi + "schemaLocation", PagosSchema),
                new XAttribute("Version", "2.0"),
                totals,
                new XElement(Pago20 + "Pago",
                    new XAttribute("FechaPago", payment.PaidAtLocal.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)),
                    new XAttribute("FormaDePagoP", payment.PaymentForm),
                    new XAttribute("MonedaP", "MXN"),
                    new XAttribute("TipoCambioP", "1"),
                    new XAttribute("Monto", Money(payment.Amount)),
                    related,
                    hasTaxes ? new XElement(Pago20 + "ImpuestosP", paymentTaxes) : null))));

        return Seal(root);
    }

    /// <summary>Prorratea los impuestos de la factura PPD según lo pagado (regla del REP 2.0).</summary>
    public static IReadOnlyList<CfdiTaxGroup> ProrateTaxes(IReadOnlyList<CfdiTaxGroup> invoiceTaxes, decimal invoiceTotal, decimal paid)
    {
        if (invoiceTotal <= 0) return [];
        var factor = paid / invoiceTotal;
        return invoiceTaxes
            .Select(tax => new CfdiTaxGroup(tax.Tax, tax.RatePercent,
                Math.Round(tax.Base * factor, 2, MidpointRounding.AwayFromZero),
                Math.Round(tax.Amount * factor, 2, MidpointRounding.AwayFromZero)))
            .ToList();
    }

    public static IReadOnlyList<CfdiTaxGroup> TaxGroups(IEnumerable<SalesOrderLine> lines) => lines
        .SelectMany(line => new[]
        {
            new CfdiTaxGroup("002", line.TaxRate, line.Subtotal + line.IepsAmount, line.TaxAmount),
            line.IepsRate > 0 ? new CfdiTaxGroup("003", line.IepsRate, line.Subtotal, line.IepsAmount) : null,
        })
        .OfType<CfdiTaxGroup>()
        .GroupBy(group => (group.Tax, group.RatePercent))
        .Select(group => new CfdiTaxGroup(group.Key.Tax, group.Key.RatePercent, group.Sum(item => item.Base), group.Sum(item => item.Amount)))
        .ToList();

    public static string? ReadUuid(string? xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return null;
        var document = XDocument.Parse(xml);
        return document.Descendants().FirstOrDefault(element => element.Name.LocalName == "TimbreFiscalDigital")?.Attribute("UUID")?.Value;
    }

    private static XElement Comprobante(CfdiInvoice invoice, string type, DateTime issuedAtLocal, params object?[] amounts)
    {
        var root = new XElement(Cfdi + "Comprobante",
            new XAttribute(XNamespace.Xmlns + "cfdi", Cfdi),
            new XAttribute(XNamespace.Xmlns + "xsi", Xsi),
            new XAttribute(Xsi + "schemaLocation", CfdiSchema),
            new XAttribute("Version", "4.0"),
            new XAttribute("Serie", invoice.Serie),
            new XAttribute("Folio", invoice.Folio),
            new XAttribute("Fecha", issuedAtLocal.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)),
            new XAttribute("Sello", string.Empty),
            new XAttribute("NoCertificado", SandboxPacService.SandboxSatCertificate),
            new XAttribute("Certificado", string.Empty));
        root.Add(amounts.Where(item => item is not null));
        root.Add(new XAttribute("TipoDeComprobante", type),
            new XAttribute("Exportacion", "01"),
            new XAttribute("LugarExpedicion", invoice.ExpeditionPostalCode));
        return root;
    }

    private static XElement Issuer(CfdiInvoice invoice) => new(Cfdi + "Emisor",
        new XAttribute("Rfc", invoice.IssuerRfc),
        new XAttribute("Nombre", invoice.IssuerName),
        new XAttribute("RegimenFiscal", invoice.IssuerFiscalRegime));

    private static XElement Receiver(CfdiInvoice invoice) => new(Cfdi + "Receptor",
        new XAttribute("Rfc", invoice.ReceiverRfc),
        new XAttribute("Nombre", invoice.ReceiverName),
        new XAttribute("DomicilioFiscalReceptor", invoice.ReceiverPostalCode),
        new XAttribute("RegimenFiscalReceptor", invoice.ReceiverFiscalRegime),
        new XAttribute("UsoCFDI", invoice.CfdiUse));

    private static XElement Transfer(XName name, decimal baseAmount, string tax, decimal ratePercent, decimal amount) => new(name,
        new XAttribute("Base", Money(baseAmount)),
        new XAttribute("Impuesto", tax),
        new XAttribute("TipoFactor", "Tasa"),
        new XAttribute("TasaOCuota", Rate(ratePercent)),
        new XAttribute("Importe", Money(amount)));

    /// <summary>Sello simulado (SHA-256 del XML). El sello real con el CSD lo aplica el PAC en modo emisión.</summary>
    private static string Seal(XElement root)
    {
        var unsealed = root.ToString(SaveOptions.DisableFormatting);
        root.SetAttributeValue("Sello", Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(unsealed))));
        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        return document.Declaration + Environment.NewLine + document.Root!.ToString(SaveOptions.DisableFormatting);
    }

    private static string Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.00", CultureInfo.InvariantCulture);

    private static string Price(decimal value) => value.ToString("0.00####", CultureInfo.InvariantCulture);

    private static string Quantity(decimal value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    private static string Rate(decimal percent) => (percent / 100m).ToString("0.000000", CultureInfo.InvariantCulture);

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
