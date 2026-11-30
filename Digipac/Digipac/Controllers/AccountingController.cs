using System.Text;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Accounting;
using Digipac.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

/// <summary>Contabilidad: monitor fiscal SAT, cuentas por cobrar, crédito, corte de caja, pólizas y reporte fiscal.</summary>
[ApiController]
[Route("api/accounting")]
[Authorize]
public sealed class AccountingController(AppDbContext db, IUserScope scope, IBusinessClock clock) : ControllerBase
{
    // ---- Catálogos SAT

    [HttpGet("catalogs")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public ActionResult<object> Catalogs([FromServices] CompanyFiscalProfile company, [FromServices] IFacturacionPacService pac) => Ok(new
    {
        Company = company,
        Pac = new { pac.ProviderName, pac.IsSandbox },
        FiscalRegimes = SatCatalogs.FiscalRegimes.Select(item => new { Code = item.Key, Label = item.Value }),
        CfdiUses = SatCatalogs.CfdiUses.Select(item => new { Code = item.Key, Label = item.Value }),
        CancellationReasons = SatCatalogs.CancellationReasons.Select(item => new { Code = item.Key, Label = item.Value }),
    });

    // ---- Monitor fiscal

    [HttpGet("invoices")]
    [Authorize(Policy = AppPolicies.AccountingModule)]
    public async Task<ActionResult<CfdiInvoicePage>> Invoices(
        [FromServices] CfdiService cfdi, [FromQuery] string? status, [FromQuery] string? type, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] string? search, [FromQuery] int? warehouseId, CancellationToken cancellationToken, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        => Ok(await cfdi.ListAsync(status, type, from, to, search, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), page, pageSize, cancellationToken));

    [HttpGet("invoices/{id:int}")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public async Task<ActionResult<CfdiInvoiceResponse>> Invoice(int id, [FromServices] CfdiService cfdi, CancellationToken cancellationToken)
    {
        var invoice = await AuthorizedInvoiceAsync(cfdi, id, cancellationToken);
        return Ok(await cfdi.ToResponseAsync(invoice, cancellationToken));
    }

    [HttpGet("invoices/{id:int}/xml")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public async Task<IActionResult> InvoiceXml(int id, [FromServices] CfdiService cfdi, CancellationToken cancellationToken)
    {
        var invoice = await AuthorizedInvoiceAsync(cfdi, id, cancellationToken);
        var (xml, stamped) = await cfdi.GetXmlAsync(invoice.Id, cancellationToken);
        var name = $"{invoice.Serie}-{invoice.Folio}{(stamped ? $"_{invoice.Uuid}" : "_PRELIMINAR")}.xml";
        return File(new UTF8Encoding(false).GetBytes(xml), "application/xml", name);
    }

    [HttpGet("invoices/{id:int}/pdf")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public async Task<IActionResult> InvoicePdf(int id, [FromServices] CfdiService cfdi, CancellationToken cancellationToken)
    {
        var invoice = await AuthorizedInvoiceAsync(cfdi, id, cancellationToken);
        var lines = await cfdi.LinesForAsync(invoice, cancellationToken);
        var payment = invoice.CreditPaymentId is { } paymentId
            ? await db.CreditPayments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == paymentId, cancellationToken)
            : null;
        var related = invoice.RelatedInvoiceId is { } relatedId
            ? await db.CfdiInvoices.AsNoTracking().FirstOrDefaultAsync(item => item.Id == relatedId, cancellationToken)
            : null;

        var pdf = FiscalDocumentRenderer.InvoicePdf(invoice, lines, payment, related, clock.TimeZone);
        return File(pdf, "application/pdf", $"{invoice.Serie}-{invoice.Folio}.pdf");
    }

    [HttpPost("invoices/{id:int}/stamp")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<CfdiInvoiceResponse>> Stamp(int id, [FromBody] StampInvoiceRequest? request, [FromServices] CfdiService cfdi, CancellationToken cancellationToken)
        => Ok(await cfdi.RetryAsync(id, request, cancellationToken));

    [HttpPost("invoices/{id:int}/cancel")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<CfdiInvoiceResponse>> Cancel(int id, [FromBody] CancelInvoiceRequest request, [FromServices] CfdiService cfdi, CancellationToken cancellationToken)
        => Ok(await cfdi.CancelAsync(id, request, cancellationToken));

    // ---- Cuentas por cobrar

    [HttpGet("receivables")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public async Task<ActionResult<ReceivablePage>> Receivables(
        [FromServices] ReceivablesService receivables, [FromQuery] string? status, [FromQuery] string? semaphore, [FromQuery] int? customerId,
        [FromQuery] int? warehouseId, [FromQuery] string? search, CancellationToken cancellationToken)
        => Ok(await receivables.ListAsync(status, semaphore, customerId, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), search, cancellationToken));

    [HttpGet("receivables/{id:int}")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public async Task<ActionResult<ReceivableResponse>> Receivable(int id, [FromServices] ReceivablesService receivables, CancellationToken cancellationToken)
    {
        var receivable = await receivables.GetAsync(id, cancellationToken);
        await EnsureWarehouseAsync(receivable.WarehouseId, cancellationToken);
        return Ok(receivable);
    }

    /// <summary>Abono a la cuenta: entra al corte de caja, genera póliza y (por omisión) el complemento de pago REP.</summary>
    [HttpPost("receivables/{id:int}/payments")]
    [Authorize(Policy = AppPolicies.ReceivablesWrite)]
    public async Task<ActionResult<ReceivableResponse>> RegisterPayment(
        int id, [FromBody] RegisterSalesPaymentRequest request, [FromServices] ReceivablesService receivables, [FromServices] SalesOrderService sales,
        CancellationToken cancellationToken)
    {
        var receivable = await receivables.GetAsync(id, cancellationToken);
        await EnsureWarehouseAsync(receivable.WarehouseId, cancellationToken);
        await sales.RegisterPaymentAsync(receivable.DeliveryOrderId, request, cancellationToken);
        return Ok(await receivables.GetAsync(id, cancellationToken));
    }

    [HttpPost("receivables/payments/{creditPaymentId:int}/complement")]
    [Authorize(Policy = AppPolicies.ReceivablesWrite)]
    public async Task<ActionResult<CfdiInvoiceResponse>> GenerateComplement(
        int creditPaymentId, [FromServices] SalesAccountingService accounting, [FromServices] ICurrentUser currentUser, CancellationToken cancellationToken)
        => Ok(await accounting.GenerateComplementAsync(creditPaymentId, currentUser.RequireId(), cancellationToken));

    // ---- Crédito y clientes

    [HttpPost("credit/evaluations")]
    [Authorize(Policy = AppPolicies.CreditEvaluation)]
    public async Task<ActionResult<CreditEvaluationResponse>> Evaluate(
        [FromBody] CreditEvaluationRequest request, [FromServices] CreditEvaluationService credit, CancellationToken cancellationToken)
        => Ok(await credit.EvaluateAsync(request, cancellationToken));

    [HttpGet("customers")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public async Task<ActionResult<IReadOnlyList<FiscalCustomerResponse>>> Customers(
        [FromServices] FiscalCustomerService customers, [FromQuery] string? search, CancellationToken cancellationToken, [FromQuery] bool creditOnly = false)
        => Ok(await customers.ListAsync(search, creditOnly, cancellationToken));

    [HttpGet("customers/{id:int}")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public async Task<ActionResult<FiscalCustomerResponse>> Customer(int id, [FromServices] FiscalCustomerService customers, CancellationToken cancellationToken)
        => Ok(await customers.GetAsync(id, cancellationToken));

    [HttpPost("customers")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<FiscalCustomerResponse>> CreateCustomer(
        [FromBody] UpsertFiscalCustomerRequest request, [FromServices] FiscalCustomerService customers, CancellationToken cancellationToken)
    {
        var created = await customers.UpsertAsync(null, request, cancellationToken);
        return CreatedAtAction(nameof(Customer), new { id = created.Id }, created);
    }

    [HttpPut("customers/{id:int}")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<FiscalCustomerResponse>> UpdateCustomer(
        int id, [FromBody] UpsertFiscalCustomerRequest request, [FromServices] FiscalCustomerService customers, CancellationToken cancellationToken)
        => Ok(await customers.UpsertAsync(id, request, cancellationToken));

    // ---- Corte de caja

    [HttpGet("cash-cuts")]
    [Authorize(Policy = AppPolicies.AccountingModule)]
    public async Task<ActionResult<DailyCashSummary>> CashCuts(
        [FromServices] CashRegisterService cash, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId, CancellationToken cancellationToken)
        => Ok(await cash.SummaryAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    [HttpPost("cash-cuts/{id:int}/close")]
    [Authorize(Policy = AppPolicies.AccountingWrite)]
    public async Task<ActionResult<CashCutResponse>> CloseCashCut(
        int id, [FromBody] CloseCashCutRequest request, [FromServices] CashRegisterService cash, CancellationToken cancellationToken)
        => Ok(await cash.CloseAsync(id, request, cancellationToken));

    // ---- Pólizas

    [HttpGet("entries")]
    [Authorize(Policy = AppPolicies.AccountingModule)]
    public async Task<ActionResult<IReadOnlyList<AccountingEntryResponse>>> Entries(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? sourceType, [FromQuery] int? orderId, [FromQuery] int? warehouseId,
        CancellationToken cancellationToken)
    {
        var start = (from ?? clock.Today.AddDays(-30)).Date;
        var end = (to ?? clock.Today).Date;
        var query = db.AccountingEntries.AsNoTracking().Include(item => item.Lines)
            .Where(item => item.EntryDate >= start && item.EntryDate <= end);
        if (!string.IsNullOrWhiteSpace(sourceType)) query = query.Where(item => item.SourceType == sourceType);
        if (orderId is { } order) query = query.Where(item => item.DeliveryOrderId == order);
        if (await scope.ResolveWarehouseAsync(warehouseId, cancellationToken) is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);

        var entries = await query.OrderByDescending(item => item.Id).Take(500).ToListAsync(cancellationToken);
        return Ok(entries.Select(entry =>
        {
            var debit = entry.Lines.Sum(line => line.Debit);
            var credit = entry.Lines.Sum(line => line.Credit);
            return new AccountingEntryResponse(entry.Id, entry.Folio, entry.Type.ToString(), entry.EntryDate, entry.Concept, entry.SourceType, entry.SourceId,
                entry.DeliveryOrderId, entry.WarehouseId, debit, credit, debit == credit,
                entry.Lines.OrderBy(line => line.LineNumber)
                    .Select(line => new AccountingEntryLineResponse(line.LineNumber, line.AccountCode, line.AccountName, line.Debit, line.Credit, line.Description))
                    .ToList());
        }).ToList());
    }

    // ---- Reporte contable y fiscal

    [HttpGet("reports/fiscal")]
    [Authorize(Policy = AppPolicies.AccountingModule)]
    public async Task<ActionResult<FiscalReport>> FiscalReport(
        [FromServices] AccountingReportService reports, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        CancellationToken cancellationToken)
        => Ok(await reports.BuildAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    /// <summary>Descarga del reporte en PDF (format=pdf) o Excel (format=xlsx).</summary>
    [HttpGet("reports/fiscal/export")]
    [Authorize(Policy = AppPolicies.AccountingModule)]
    public async Task<IActionResult> ExportFiscalReport(
        [FromServices] AccountingReportService reports, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        CancellationToken cancellationToken, [FromQuery] string format = "pdf")
    {
        var report = await reports.BuildAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken);
        var name = $"reporte-fiscal_{report.Header.Rfc}_{report.Header.From:yyyyMMdd}-{report.Header.To:yyyyMMdd}";

        return format.Trim().ToLowerInvariant() switch
        {
            "pdf" => File(FiscalDocumentRenderer.FiscalReportPdf(report, clock.TimeZone), "application/pdf", $"{name}.pdf"),
            "xlsx" or "excel" => File(FiscalDocumentRenderer.FiscalReportXlsx(report, clock.TimeZone), XlsxWorkbookWriter.ContentType, $"{name}.xlsx"),
            _ => throw new BadRequestException("Formato no soportado: usa pdf o xlsx.", "report.invalid_format"),
        };
    }

    // ---- Ticket de venta

    [HttpGet("sales/{orderId:int}/ticket")]
    [Authorize(Policy = AppPolicies.FiscalDocuments)]
    public async Task<IActionResult> SaleTicket(
        int orderId, [FromServices] SalesOrderService sales, [FromServices] CompanyFiscalProfile company, CancellationToken cancellationToken)
    {
        var sale = await sales.GetAsync(orderId, cancellationToken);
        if (sale.PaymentMethod is null) throw new BusinessRuleException("El pedido no se registró como venta.", "sales.not_a_sale");
        await EnsureWarehouseAsync(sale.WarehouseId, cancellationToken);

        var warehouse = sale.WarehouseId is { } id
            ? await db.Warehouses.AsNoTracking().Where(item => item.Id == id).Select(item => item.Name).FirstOrDefaultAsync(cancellationToken)
            : null;
        var pdf = FiscalDocumentRenderer.SaleTicketPdf(sale, company, warehouse ?? "Sucursal", clock.TimeZone);
        return File(pdf, "application/pdf", $"ticket-{sale.Folio}.pdf");
    }

    private async Task<CfdiInvoice> AuthorizedInvoiceAsync(CfdiService cfdi, int id, CancellationToken cancellationToken)
    {
        var invoice = await cfdi.GetEntityAsync(id, cancellationToken);
        await EnsureWarehouseAsync(invoice.WarehouseId, cancellationToken);
        return invoice;
    }

    private async Task EnsureWarehouseAsync(int? warehouseId, CancellationToken cancellationToken)
    {
        var current = await scope.RequireAsync(cancellationToken);
        if (!current.Allows(warehouseId))
        {
            throw new ForbiddenException("Ese documento pertenece a otra sucursal.", "scope.foreign_warehouse");
        }
    }
}
