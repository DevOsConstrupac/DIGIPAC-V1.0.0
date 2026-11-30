using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services.Accounting;
using Digipac.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>
/// Cuentas por pagar. Contabilidad registra facturas y pagos; Dirección / Administración autorizan las facturas de
/// excepción; Compras consulta lo de su sucursal (Contabilidad y supervisión ven todas).
/// </summary>
[ApiController]
[Route("api/payables")]
[Authorize(Policy = AppPolicies.PayablesRead)]
public sealed class PayablesController(PayablesService payables, IUserScope scope) : ControllerBase
{
    [HttpGet("invoices")]
    public async Task<ActionResult<IReadOnlyList<SupplierInvoiceResponse>>> Invoices([FromQuery] string? status, [FromQuery] int? supplierId,
        [FromQuery] int? warehouseId, [FromQuery] bool overdue = false, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
        => Ok(await payables.ListInvoicesAsync(status, supplierId, warehouseId, await ScopeAsync(cancellationToken), overdue, search, cancellationToken));

    [HttpGet("invoices/{id:int}")]
    public async Task<ActionResult<SupplierInvoiceResponse>> Invoice(int id, CancellationToken cancellationToken)
        => Ok(await payables.GetInvoiceAsync(id, await ScopeAsync(cancellationToken), cancellationToken));

    [HttpGet("invoices/{id:int}/xml")]
    public async Task<IActionResult> InvoiceXml(int id, CancellationToken cancellationToken)
    {
        var (content, fileName) = await payables.GetInvoiceXmlAsync(id, await ScopeAsync(cancellationToken), cancellationToken);
        return File(content, "application/xml", fileName);
    }

    [HttpPost("invoices")]
    [Authorize(Policy = AppPolicies.PayablesWrite)]
    [RequestSizeLimit(4_000_000)]
    public async Task<ActionResult<SupplierInvoiceResponse>> CreateInvoice([FromBody] CreateSupplierInvoiceRequest request, CancellationToken cancellationToken)
    {
        var created = await payables.CreateInvoiceAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Invoice), new { id = created.Id }, created);
    }

    [HttpPost("invoices/{id:int}/authorize")]
    [Authorize(Policy = AppPolicies.PayablesApproval)]
    [AllowReadOnlyRoles("Autorizar facturas de proveedor de excepción (captura manual o diferencia) es función de Dirección y Administración.")]
    public async Task<ActionResult<SupplierInvoiceResponse>> Authorize(int id, [FromBody] ReviewSupplierInvoiceRequest request, CancellationToken cancellationToken)
        => Ok(await payables.AuthorizeInvoiceAsync(id, request, cancellationToken));

    [HttpPost("invoices/{id:int}/reject")]
    [Authorize(Policy = AppPolicies.PayablesApproval)]
    [AllowReadOnlyRoles("Rechazar facturas de proveedor de excepción es función de Dirección y Administración.")]
    public async Task<ActionResult<SupplierInvoiceResponse>> Reject(int id, [FromBody] ReviewSupplierInvoiceRequest request, CancellationToken cancellationToken)
        => Ok(await payables.RejectInvoiceAsync(id, request, cancellationToken));

    [HttpPost("invoices/{id:int}/cancel")]
    [Authorize(Policy = AppPolicies.PayablesWrite)]
    public async Task<ActionResult<SupplierInvoiceResponse>> CancelInvoice(int id, [FromBody] CancelPayablesDocumentRequest request, CancellationToken cancellationToken)
        => Ok(await payables.CancelInvoiceAsync(id, request, cancellationToken));

    [HttpGet("payments")]
    public async Task<ActionResult<IReadOnlyList<SupplierPaymentResponse>>> Payments([FromQuery] int? supplierId, [FromQuery] DateTime? from,
        [FromQuery] DateTime? to, CancellationToken cancellationToken)
        => Ok(await payables.ListPaymentsAsync(supplierId, await ScopeAsync(cancellationToken), from, to, cancellationToken));

    [HttpGet("payments/{id:int}")]
    public async Task<ActionResult<SupplierPaymentResponse>> Payment(int id, CancellationToken cancellationToken)
        => Ok(await payables.GetPaymentAsync(id, await ScopeAsync(cancellationToken), cancellationToken));

    [HttpPost("payments")]
    [Authorize(Policy = AppPolicies.PayablesWrite)]
    public async Task<ActionResult<SupplierPaymentResponse>> CreatePayment([FromBody] CreateSupplierPaymentRequest request, CancellationToken cancellationToken)
    {
        var created = await payables.CreatePaymentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Payment), new { id = created.Id }, created);
    }

    [HttpPost("payments/{id:int}/cancel")]
    [Authorize(Policy = AppPolicies.PayablesWrite)]
    public async Task<ActionResult<SupplierPaymentResponse>> CancelPayment(int id, [FromBody] CancelPayablesDocumentRequest request, CancellationToken cancellationToken)
        => Ok(await payables.CancelPaymentAsync(id, request, cancellationToken));

    [HttpGet("aging")]
    public async Task<ActionResult<PayablesAgingResponse>> Aging([FromQuery] int? warehouseId, CancellationToken cancellationToken)
        => Ok(await payables.AgingAsync(warehouseId, await ScopeAsync(cancellationToken), cancellationToken));

    /// <summary>Antigüedad de saldos en Excel: resumen por proveedor y detalle de facturas por pagar.</summary>
    [HttpGet("aging/export")]
    public async Task<IActionResult> AgingExport([FromQuery] int? warehouseId, CancellationToken cancellationToken)
    {
        var scoped = await ScopeAsync(cancellationToken);
        var aging = await payables.AgingAsync(warehouseId, scoped, cancellationToken);
        var invoices = await payables.ListInvoicesAsync("Payable", null, warehouseId, scoped, false, null, cancellationToken);
        return File(PayablesService.AgingToXlsx(aging, invoices), XlsxWorkbookWriter.ContentType, $"antiguedad-cxp_{aging.AsOf:yyyyMMdd}.xlsx");
    }

    [HttpGet("uninvoiced-receipts")]
    public async Task<ActionResult<UninvoicedReceiptsResponse>> UninvoicedReceipts([FromQuery] int? supplierId, CancellationToken cancellationToken)
        => Ok(await payables.UninvoicedReceiptsAsync(supplierId, await ScopeAsync(cancellationToken), cancellationToken));

    /// <summary>Null para roles globales; la sucursal propia (o -1 si no tiene) para el resto.</summary>
    private async Task<int?> ScopeAsync(CancellationToken cancellationToken)
    {
        var current = await scope.GetAsync(cancellationToken);
        return current.IsGlobal ? null : current.WarehouseId ?? -1;
    }
}
