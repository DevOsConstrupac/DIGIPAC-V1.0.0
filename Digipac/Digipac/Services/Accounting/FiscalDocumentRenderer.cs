using System.Globalization;
using Digipac.DTOs;
using Digipac.Models;
using Digipac.Services.Reports;

namespace Digipac.Services.Accounting;

/// <summary>Documentos descargables del módulo contable: reporte fiscal (PDF/XLSX), CFDI impreso y ticket de venta.</summary>
public static class FiscalDocumentRenderer
{
    private static readonly CultureInfo Mx = CultureInfo.GetCultureInfo("es-MX");

    public static string Money(decimal value) => value.ToString("C2", Mx);

    private static string Date(DateTime value) => value.ToString("dd/MM/yyyy", Mx);

    private static string Local(DateTime utc, TimeZoneInfo zone) => TimeZoneInfo.ConvertTimeFromUtc(utc, zone).ToString("dd/MM/yyyy HH:mm", Mx);

    public static string StatusLabel(string status) => status switch
    {
        nameof(CfdiStatus.Stamped) => "Timbrada",
        nameof(CfdiStatus.Pending) => "Pendiente de timbrar",
        nameof(CfdiStatus.Error) => "Error de timbrado",
        nameof(CfdiStatus.Cancelled) => "Cancelada",
        _ => status,
    };

    private static string RiskLabel(string risk) => risk switch
    {
        AgingRisk.Green => "Verde · al corriente",
        AgingRisk.Yellow => "Amarillo · hasta 30 días",
        AgingRisk.Red => "Rojo · más de 30 días",
        _ => risk,
    };

    private static PdfColor RiskColor(string risk) => risk switch
    {
        AgingRisk.Green => PdfColor.Green,
        AgingRisk.Yellow => PdfColor.Amber,
        _ => PdfColor.Red,
    };

    // ---- Reporte contable y fiscal

    public static byte[] FiscalReportPdf(FiscalReport report, TimeZoneInfo zone)
    {
        var h = report.Header;
        var pdf = new PdfDocumentWriter($"Reporte contable y fiscal {Date(h.From)}-{Date(h.To)}",
            $"{h.LegalName} · RFC {h.Rfc} · Generado {Local(h.GeneratedAtUtc, zone)} por {h.GeneratedBy}{(h.IsSandbox ? " · PAC SANDBOX (sin validez fiscal)" : string.Empty)}");

        pdf.Title("Reporte contable y fiscal", $"Periodo del {Date(h.From)} al {Date(h.To)} · {h.Branch}");

        pdf.Heading("1. Encabezado fiscal de la empresa");
        pdf.KeyValues([
            ("Razón social", h.LegalName), ("RFC", h.Rfc),
            ("Régimen fiscal", h.FiscalRegimeLabel), ("Sucursal", h.Branch),
            ("Periodo", $"{Date(h.From)} al {Date(h.To)}"), ("Generado", $"{Local(h.GeneratedAtUtc, zone)} · {h.GeneratedBy}"),
        ]);

        var i = report.Income;
        pdf.Heading("2. Resumen de ingresos y ventas del periodo");
        pdf.Metrics([
            ("Ventas netas", Money(i.NetSales), PdfColor.Brand),
            ("IVA trasladado", Money(i.Iva), PdfColor.Brand),
            ("Total facturable", Money(i.Total), PdfColor.Green),
            ("Pedidos", i.Orders.ToString(Mx), null),
        ]);
        pdf.Table(
            [new("Concepto", 3), new("Importe", 1.4f, PdfAlign.Right)],
            [
                ["Ventas brutas (antes de descuentos)", Money(i.GrossSales)],
                ["(-) Descuentos", Money(i.Discounts)],
                ["Ventas netas", Money(i.NetSales)],
                ["Cargos por entrega (no objeto de impuesto)", Money(i.DeliveryCharges)],
                ["IVA trasladado (16 %)", Money(i.Iva)],
                ["IEPS trasladado", Money(i.Ieps)],
                ["Ventas de contado (PUE)", Money(i.CashSales)],
                ["Ventas a crédito (PPD)", Money(i.CreditSales)],
            ],
            ["Total del periodo", Money(i.Total)]);

        var c = report.Cfdi;
        pdf.Heading("3. Control de facturación CFDI");
        pdf.Metrics([
            ("Emitidas", c.Issued.ToString(Mx), PdfColor.Brand),
            ("Timbradas PUE", c.StampedPue.ToString(Mx), PdfColor.Green),
            ("Timbradas PPD", c.StampedPpd.ToString(Mx), PdfColor.Green),
            ("Canceladas", c.Cancelled.ToString(Mx), PdfColor.Muted),
            ("Pendientes / error", $"{c.Pending} / {c.Errors}", c.Pending + c.Errors > 0 ? PdfColor.Red : PdfColor.Green),
        ]);
        pdf.Table(
            [new("Serie-Folio", 1.1f), new("Fecha", 1.1f), new("Tipo", 1f), new("Método", 0.7f), new("RFC receptor", 1.4f),
             new("Total", 1.1f, PdfAlign.Right), new("Estatus", 1.3f), new("UUID", 2.6f)],
            c.Invoices.Select(row => (IReadOnlyList<string>)[
                $"{row.Serie}-{row.Folio}", Local(row.CreatedAtUtc, zone), row.Type, row.Method ?? "—", row.ReceiverRfc,
                Money(row.Total), StatusLabel(row.Status), row.Uuid ?? "—"]).ToList(),
            ["", "", "", "", "Timbrado:", Money(c.StampedAmount), $"{c.PaymentComplements} REP", ""],
            (rowIndex, column) => column == 6 ? c.Invoices[rowIndex].Status switch
            {
                nameof(CfdiStatus.Stamped) => PdfColor.Green,
                nameof(CfdiStatus.Error) => PdfColor.Red,
                nameof(CfdiStatus.Pending) => PdfColor.Amber,
                _ => PdfColor.Muted,
            } : null);

        var a = report.Aging;
        pdf.Heading($"4. Antigüedad de saldos de cuentas por cobrar (al {Date(a.AsOf)})");
        pdf.Table(
            [new("Cliente", 2.6f), new("RFC", 1.4f), new("Corriente", 1f, PdfAlign.Right), new("1-30", 1f, PdfAlign.Right),
             new("31-60", 1f, PdfAlign.Right), new("61-90", 1f, PdfAlign.Right), new("90+", 1f, PdfAlign.Right),
             new("Total", 1.1f, PdfAlign.Right), new("Semáforo", 1.5f)],
            a.Customers.Select(row => (IReadOnlyList<string>)[
                row.CustomerName, row.Rfc ?? "—", Money(row.Current), Money(row.Days1To30), Money(row.Days31To60),
                Money(row.Days61To90), Money(row.Over90), Money(row.Total), RiskLabel(row.Risk)]).ToList(),
            ["Totales", "", Money(a.Totals.Current), Money(a.Totals.Days1To30), Money(a.Totals.Days31To60),
             Money(a.Totals.Days61To90), Money(a.Totals.Over90), Money(a.Totals.Total), ""],
            (rowIndex, column) => column == 8 ? RiskColor(a.Customers[rowIndex].Risk) : null);

        var t = report.Collections.Totals;
        pdf.Heading("5. Corte y recaudación por métodos de pago");
        pdf.Metrics([
            ("Efectivo", Money(t.Cash), PdfColor.Green),
            ("Tarjetas", Money(t.CreditCard + t.DebitCard), PdfColor.Brand),
            ("Transferencias", Money(t.Transfer), PdfColor.Brand),
            ("Monederos", Money(t.Wallet), PdfColor.Brand),
            ("Total recaudado", Money(t.Total), PdfColor.Green),
        ]);
        pdf.Table(
            [new("Fecha", 1f), new("Sucursal", 1.8f), new("Corte", 0.6f, PdfAlign.Center), new("Efectivo", 1.1f, PdfAlign.Right),
             new("T. crédito", 1.1f, PdfAlign.Right), new("T. débito", 1.1f, PdfAlign.Right), new("SPEI", 1.1f, PdfAlign.Right),
             new("Monedero", 1f, PdfAlign.Right), new("Total", 1.1f, PdfAlign.Right), new("Estatus", 0.9f)],
            report.Collections.Cuts.Select(cut => (IReadOnlyList<string>)[
                Date(cut.BusinessDate), cut.WarehouseName, cut.Sequence.ToString(Mx), Money(cut.Cash), Money(cut.CreditCard), Money(cut.DebitCard),
                Money(cut.Transfer), Money(cut.Wallet), Money(cut.Total), cut.Status == nameof(CashCutStatus.Closed) ? "Cerrado" : "Abierto"]).ToList(),
            ["Totales", "", "", Money(t.Cash), Money(t.CreditCard), Money(t.DebitCard), Money(t.Transfer), Money(t.Wallet), Money(t.Total), $"{t.PaymentsCount} cobros"]);

        pdf.Heading("6. Relación de complementos de pago (REP)");
        pdf.Table(
            [new("Fecha pago", 1.2f), new("Cliente", 2f), new("Factura PPD", 1f), new("Parc.", 0.5f, PdfAlign.Center),
             new("Saldo ant.", 1.1f, PdfAlign.Right), new("Pagado", 1.1f, PdfAlign.Right), new("Insoluto", 1.1f, PdfAlign.Right),
             new("REP", 0.9f), new("UUID REP", 2.4f)],
            report.Complements.Select(row => (IReadOnlyList<string>)[
                Local(row.PaidAtUtc, zone), row.CustomerName, row.InvoiceFolio ?? "—", row.PartialityNumber.ToString(Mx),
                Money(row.PreviousBalance), Money(row.Amount), Money(row.NewBalance),
                row.ComplementStatus is null ? "Sin REP" : StatusLabel(row.ComplementStatus), row.ComplementUuid ?? "—"]).ToList(),
            ["", "Total abonado", "", "", "", Money(report.Complements.Sum(row => row.Amount)), "", "", ""]);

        if (h.IsSandbox)
        {
            pdf.Paragraph("Nota: los CFDI de este reporte se timbraron con el PAC en modo Sandbox; los UUID son simulados y no tienen validez ante el SAT.",
                7.5f, PdfColor.Red);
        }

        return pdf.Save();
    }

    public static byte[] FiscalReportXlsx(FiscalReport report, TimeZoneInfo zone)
    {
        var h = report.Header;
        var i = report.Income;
        var summary = new XlsxSheet("Resumen", 46, 22);
        summary.Row(XlsxCell.Text("Reporte contable y fiscal", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Periodo del {Date(h.From)} al {Date(h.To)}", XlsxStyle.Muted))
            .Blank()
            .Row(XlsxCell.Text("1. Encabezado fiscal", XlsxStyle.Header), XlsxCell.Text("", XlsxStyle.Header))
            .Row(XlsxCell.Text("Razón social", XlsxStyle.Bold), XlsxCell.Text(h.LegalName))
            .Row(XlsxCell.Text("RFC", XlsxStyle.Bold), XlsxCell.Text(h.Rfc))
            .Row(XlsxCell.Text("Régimen fiscal", XlsxStyle.Bold), XlsxCell.Text(h.FiscalRegimeLabel))
            .Row(XlsxCell.Text("Sucursal", XlsxStyle.Bold), XlsxCell.Text(h.Branch))
            .Row(XlsxCell.Text("Generado", XlsxStyle.Bold), XlsxCell.Text($"{Local(h.GeneratedAtUtc, zone)} · {h.GeneratedBy}"))
            .Row(XlsxCell.Text("PAC", XlsxStyle.Bold), XlsxCell.Text(h.IsSandbox ? "Sandbox (UUID simulados, sin validez fiscal)" : "Producción"))
            .Blank()
            .Row(XlsxCell.Text("2. Ingresos y ventas", XlsxStyle.Header), XlsxCell.Text("Importe", XlsxStyle.Header))
            .Row(XlsxCell.Text("Pedidos"), XlsxCell.Int(i.Orders))
            .Row(XlsxCell.Text("Ventas brutas"), XlsxCell.Money(i.GrossSales))
            .Row(XlsxCell.Text("Descuentos"), XlsxCell.Money(i.Discounts))
            .Row(XlsxCell.Text("Ventas netas"), XlsxCell.Money(i.NetSales))
            .Row(XlsxCell.Text("Cargos por entrega"), XlsxCell.Money(i.DeliveryCharges))
            .Row(XlsxCell.Text("IVA trasladado (16 %)"), XlsxCell.Money(i.Iva))
            .Row(XlsxCell.Text("IEPS trasladado"), XlsxCell.Money(i.Ieps))
            .Row(XlsxCell.Text("Ventas de contado (PUE)"), XlsxCell.Money(i.CashSales))
            .Row(XlsxCell.Text("Ventas a crédito (PPD)"), XlsxCell.Money(i.CreditSales))
            .Row(XlsxCell.Text("Total del periodo", XlsxStyle.Bold), XlsxCell.Money(i.Total, bold: true))
            .Blank();

        var c = report.Cfdi;
        summary.Row(XlsxCell.Text("3. Control CFDI", XlsxStyle.Header), XlsxCell.Text("Cantidad", XlsxStyle.Header))
            .Row(XlsxCell.Text("Facturas emitidas"), XlsxCell.Int(c.Issued))
            .Row(XlsxCell.Text("Timbradas PUE"), XlsxCell.Int(c.StampedPue))
            .Row(XlsxCell.Text("Timbradas PPD"), XlsxCell.Int(c.StampedPpd))
            .Row(XlsxCell.Text("Canceladas"), XlsxCell.Int(c.Cancelled))
            .Row(XlsxCell.Text("Pendientes de timbrar"), XlsxCell.Int(c.Pending))
            .Row(XlsxCell.Text("Con error de timbrado"), XlsxCell.Int(c.Errors))
            .Row(XlsxCell.Text("Complementos de pago timbrados"), XlsxCell.Int(c.PaymentComplements))
            .Row(XlsxCell.Text("Importe timbrado", XlsxStyle.Bold), XlsxCell.Money(c.StampedAmount, bold: true));

        var invoices = new XlsxSheet("CFDI", 12, 18, 14, 9, 16, 36, 14, 20, 40) { FreezeAfterRow = 1 };
        invoices.Row(Headers("Serie-Folio", "Fecha", "Tipo", "Método", "RFC receptor", "Receptor", "Total", "Estatus", "UUID"));
        foreach (var row in c.Invoices)
        {
            invoices.Row(XlsxCell.Text($"{row.Serie}-{row.Folio}"), XlsxCell.Text(Local(row.CreatedAtUtc, zone)), XlsxCell.Text(row.Type),
                XlsxCell.Text(row.Method ?? ""), XlsxCell.Text(row.ReceiverRfc), XlsxCell.Text(row.ReceiverName), XlsxCell.Money(row.Total),
                XlsxCell.Text(StatusLabel(row.Status)), XlsxCell.Text(row.Uuid ?? ""));
        }

        var a = report.Aging;
        var aging = new XlsxSheet("Antigüedad CxC", 36, 16, 14, 14, 14, 14, 14, 15, 12, 22) { FreezeAfterRow = 1 };
        aging.Row(Headers("Cliente", "RFC", "Corriente", "1-30", "31-60", "61-90", "90+", "Total", "Días vencido", "Semáforo"));
        foreach (var row in a.Customers)
        {
            aging.Row(XlsxCell.Text(row.CustomerName), XlsxCell.Text(row.Rfc ?? ""), XlsxCell.Money(row.Current), XlsxCell.Money(row.Days1To30),
                XlsxCell.Money(row.Days31To60), XlsxCell.Money(row.Days61To90), XlsxCell.Money(row.Over90), XlsxCell.Money(row.Total),
                XlsxCell.Int(row.MaxDaysOverdue), XlsxCell.Text(RiskLabel(row.Risk)));
        }

        aging.Row(XlsxCell.Text("Totales", XlsxStyle.Bold), XlsxCell.Text(""), XlsxCell.Money(a.Totals.Current, true), XlsxCell.Money(a.Totals.Days1To30, true),
            XlsxCell.Money(a.Totals.Days31To60, true), XlsxCell.Money(a.Totals.Days61To90, true), XlsxCell.Money(a.Totals.Over90, true),
            XlsxCell.Money(a.Totals.Total, true));

        var t = report.Collections.Totals;
        var collections = new XlsxSheet("Recaudación", 12, 28, 8, 14, 14, 14, 14, 14, 15, 10, 12) { FreezeAfterRow = 1 };
        collections.Row(Headers("Fecha", "Sucursal", "Corte", "Efectivo", "T. crédito", "T. débito", "SPEI", "Monedero", "Total", "Cobros", "Estatus"));
        foreach (var cut in report.Collections.Cuts)
        {
            collections.Row(XlsxCell.Text(Date(cut.BusinessDate)), XlsxCell.Text(cut.WarehouseName), XlsxCell.Int(cut.Sequence), XlsxCell.Money(cut.Cash),
                XlsxCell.Money(cut.CreditCard), XlsxCell.Money(cut.DebitCard), XlsxCell.Money(cut.Transfer), XlsxCell.Money(cut.Wallet),
                XlsxCell.Money(cut.Total), XlsxCell.Int(cut.PaymentsCount), XlsxCell.Text(cut.Status == nameof(CashCutStatus.Closed) ? "Cerrado" : "Abierto"));
        }

        collections.Row(XlsxCell.Text("Totales", XlsxStyle.Bold), XlsxCell.Text(""), XlsxCell.Text(""), XlsxCell.Money(t.Cash, true), XlsxCell.Money(t.CreditCard, true),
            XlsxCell.Money(t.DebitCard, true), XlsxCell.Money(t.Transfer, true), XlsxCell.Money(t.Wallet, true), XlsxCell.Money(t.Total, true), XlsxCell.Int(t.PaymentsCount));

        var reps = new XlsxSheet("Complementos REP", 18, 32, 15, 12, 40, 8, 14, 14, 14, 10, 12, 40, 16) { FreezeAfterRow = 1 };
        reps.Row(Headers("Fecha pago", "Cliente", "RFC", "Factura PPD", "UUID factura", "Parc.", "Saldo anterior", "Pagado", "Insoluto",
            "Forma", "REP", "UUID REP", "Estatus REP"));
        foreach (var row in report.Complements)
        {
            reps.Row(XlsxCell.Text(Local(row.PaidAtUtc, zone)), XlsxCell.Text(row.CustomerName), XlsxCell.Text(row.CustomerRfc ?? ""),
                XlsxCell.Text(row.InvoiceFolio ?? ""), XlsxCell.Text(row.InvoiceUuid ?? ""), XlsxCell.Int(row.PartialityNumber),
                XlsxCell.Money(row.PreviousBalance), XlsxCell.Money(row.Amount), XlsxCell.Money(row.NewBalance), XlsxCell.Text(row.PaymentForm),
                XlsxCell.Text(row.ComplementFolio ?? ""), XlsxCell.Text(row.ComplementUuid ?? ""),
                XlsxCell.Text(row.ComplementStatus is null ? "Sin REP" : StatusLabel(row.ComplementStatus)));
        }

        return XlsxWorkbookWriter.Build("Reporte contable y fiscal", [summary, invoices, aging, collections, reps]);
    }

    private static XlsxCell[] Headers(params string[] labels) => labels.Select(label => XlsxCell.Text(label, XlsxStyle.Header)).ToArray();

    // ---- Representación impresa del CFDI

    public static byte[] InvoicePdf(CfdiInvoice invoice, IReadOnlyList<CfdiLineInput> lines, CreditPayment? payment, CfdiInvoice? related, TimeZoneInfo zone)
    {
        var isPayment = invoice.Type == CfdiType.Payment;
        var pdf = new PdfDocumentWriter($"CFDI {invoice.Serie}-{invoice.Folio}",
            invoice.Status == CfdiStatus.Stamped
                ? $"Este documento es una representación impresa de un CFDI 4.0{(invoice.PacProvider == SandboxPacService.Provider ? " · SANDBOX: sin validez fiscal" : string.Empty)}"
                : "Representación preliminar: el comprobante aún no está timbrado y no tiene validez fiscal.");

        pdf.Title(isPayment ? "Recepción de pagos (REP 2.0)" : $"Factura {invoice.PaymentMethodCode}",
            $"Serie {invoice.Serie} · Folio {invoice.Folio} · {StatusLabel(invoice.Status.ToString())}");

        pdf.KeyValues([
            ("Emisor", invoice.IssuerName), ("RFC emisor", invoice.IssuerRfc),
            ("Régimen emisor", SatCatalogs.RegimeLabel(invoice.IssuerFiscalRegime)), ("Lugar de expedición", invoice.ExpeditionPostalCode),
            ("Receptor", invoice.ReceiverName), ("RFC receptor", invoice.ReceiverRfc),
            ("Régimen receptor", SatCatalogs.RegimeLabel(invoice.ReceiverFiscalRegime)), ("Domicilio fiscal (CP)", invoice.ReceiverPostalCode),
            ("Uso CFDI", $"{invoice.CfdiUse} - {SatCatalogs.CfdiUses.GetValueOrDefault(invoice.CfdiUse, "")}"),
            ("Forma / método de pago", $"{invoice.PaymentFormCode ?? "—"} / {invoice.PaymentMethodCode ?? "—"}"),
            ("Fecha de emisión", Local(invoice.CreatedAtUtc, zone)), ("Moneda", isPayment ? "XXX (pago en MXN)" : invoice.Currency),
        ]);

        if (isPayment && payment is not null)
        {
            pdf.Heading("Documento relacionado");
            pdf.Table(
                [new("Factura PPD", 1.1f), new("UUID", 2.8f), new("Parcialidad", 0.8f, PdfAlign.Center), new("Saldo anterior", 1.2f, PdfAlign.Right),
                 new("Pagado", 1.1f, PdfAlign.Right), new("Insoluto", 1.1f, PdfAlign.Right)],
                [[related is null ? "—" : $"{related.Serie}-{related.Folio}", related?.Uuid ?? "—", payment.PartialityNumber.ToString(Mx),
                  Money(payment.PreviousBalance), Money(payment.Amount), Money(payment.NewBalance)]]);
            pdf.KeyValues([("Fecha de pago", Local(payment.PaidAtUtc, zone)), ("Forma de pago", payment.PaymentFormCode), ("Monto", Money(payment.Amount)), ("Referencia", payment.Reference ?? "—")]);
        }
        else
        {
            pdf.Heading("Conceptos");
            pdf.Table(
                [new("Clave SAT", 0.9f), new("Cant.", 0.6f, PdfAlign.Right), new("Unidad", 0.7f), new("Descripción", 3f),
                 new("P. unitario", 1f, PdfAlign.Right), new("Descuento", 0.9f, PdfAlign.Right), new("Importe", 1f, PdfAlign.Right)],
                lines.Select(line => (IReadOnlyList<string>)[
                    line.ProductKey, line.Quantity.ToString("0.###", Mx), line.Unit, line.Description,
                    Money(line.UnitPrice), Money(line.Discount), Money(line.Amount)]).ToList());

            pdf.Table(
                [new("Concepto", 3), new("Importe", 1, PdfAlign.Right)],
                [
                    ["Subtotal", Money(invoice.Subtotal)],
                    ["Descuento", Money(invoice.Discount)],
                    ["IEPS trasladado", Money(invoice.IepsAmount)],
                    ["IVA trasladado", Money(invoice.IvaAmount)],
                ],
                ["Total", Money(invoice.Total)]);
        }

        pdf.Heading("Timbre fiscal digital");
        pdf.KeyValues([
            ("Folio fiscal (UUID)", invoice.Uuid ?? "Sin timbrar"),
            ("Fecha de timbrado", invoice.StampedAtUtc is { } stamped ? Local(stamped, zone) : "—"),
            ("No. certificado SAT", invoice.SatCertificateNumber ?? "—"),
            ("PAC", invoice.PacProvider ?? "—"),
        ]);

        if (invoice.Status == CfdiStatus.Error && invoice.LastError is not null)
        {
            pdf.Paragraph($"Error de timbrado: {invoice.LastError}", 8, PdfColor.Red);
        }

        if (invoice.Status == CfdiStatus.Cancelled)
        {
            pdf.Paragraph($"CANCELADA el {(invoice.CancelledAtUtc is { } at ? Local(at, zone) : "—")} · motivo {invoice.CancellationReason} " +
                          $"({SatCatalogs.CancellationReasons.GetValueOrDefault(invoice.CancellationReason ?? "", "")})", 9, PdfColor.Red);
        }

        return pdf.Save();
    }

    // ---- Ticket de venta (parcial en crédito)

    public static byte[] SaleTicketPdf(SalesOrderResponse sale, CompanyFiscalProfile company, string warehouseName, TimeZoneInfo zone)
    {
        var isPartial = sale.PaymentMethod == nameof(SalesPaymentMethod.Credit);
        var pdf = new PdfDocumentWriter($"Ticket {sale.Folio}", $"{company.LegalName} · RFC {company.Rfc} · {warehouseName}");

        pdf.Title(isPartial ? "Ticket de venta parcial (crédito)" : "Ticket de venta",
            $"{sale.Folio} · Pedido #{sale.Id} · {Local(sale.CreatedAt, zone)}");

        pdf.KeyValues([
            ("Cliente", sale.Customer), ("Celular", sale.CustomerPhone ?? "—"),
            ("Sucursal", warehouseName), ("Forma de pago", isPartial ? "Crédito (PPD)" : "Contado (PUE)"),
        ]);

        pdf.Table(
            [new("Clave", 1f), new("Descripción", 3f), new("Cant.", 0.7f, PdfAlign.Right), new("Precio", 1f, PdfAlign.Right), new("Importe", 1.1f, PdfAlign.Right)],
            sale.Lines.Select(line => (IReadOnlyList<string>)[
                line.SourceKey, line.Description, $"{line.Quantity.ToString("0.###", Mx)} {line.UnitOfMeasure}", Money(line.UnitPrice), Money(line.Total)]).ToList());

        pdf.Table(
            [new("Concepto", 3), new("Importe", 1, PdfAlign.Right)],
            [
                ["Subtotal", Money(sale.Subtotal)],
                ["IVA", Money(sale.TaxAmount)],
                ["Total de la venta", Money(sale.Total)],
                [isPartial ? "Anticipo / pagado" : "Pagado", Money(sale.AmountPaid)],
            ],
            [isPartial ? "Saldo a crédito" : "Saldo", Money(sale.BalanceDue)]);

        if (sale.Payments.Count > 0)
        {
            pdf.Table(
                [new("Fecha", 1.4f), new("Instrumento", 1.4f), new("Referencia", 1.6f), new("Importe", 1f, PdfAlign.Right)],
                sale.Payments.Select(payment => (IReadOnlyList<string>)[
                    Local(payment.ReceivedAtUtc, zone), payment.Instrument, payment.Reference ?? "—", Money(payment.Amount)]).ToList());
        }

        if (sale.Fiscal is { } fiscal)
        {
            pdf.KeyValues([
                ("Factura", fiscal.InvoiceId is null ? "—" : $"{fiscal.InvoiceSerie}-{fiscal.InvoiceFolio} ({fiscal.PaymentMethodCode})"),
                ("Estatus fiscal", fiscal.InvoiceStatus is null ? "—" : StatusLabel(fiscal.InvoiceStatus)),
                ("Folio fiscal (UUID)", fiscal.InvoiceUuid ?? "Pendiente"),
                ("Vencimiento del saldo", fiscal.DueDate is { } due ? Date(due) : "—"),
            ]);
        }

        if (isPartial)
        {
            pdf.Paragraph("El saldo pendiente se registró en cuentas por cobrar con vencimiento a 30 días. Cada abono genera su " +
                          "complemento de pago (REP). Conserve este ticket como comprobante de su anticipo.", 8, PdfColor.Muted);
        }

        return pdf.Save();
    }
}
