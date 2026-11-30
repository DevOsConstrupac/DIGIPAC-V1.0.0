using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>Devoluciones a proveedor (doble autorización) y aplicación del saldo a favor; cuarentena de devoluciones de cliente dañadas.</summary>
[ApiController]
[Route("api")]
[Authorize(Policy = AppPolicies.SupplierReturnsRead)]
public sealed class SupplierReturnsController(SupplierReturnService returns) : ControllerBase
{
    [HttpGet("supplier-returns")]
    public async Task<ActionResult<IReadOnlyList<SupplierReturnResponse>>> List([FromQuery] string? status, [FromQuery] int? supplierId, CancellationToken cancellationToken)
        => Ok(await returns.ListAsync(status, supplierId, cancellationToken));

    [HttpGet("supplier-returns/{id:int}")]
    public async Task<ActionResult<SupplierReturnResponse>> Get(int id, CancellationToken cancellationToken)
        => Ok(await returns.GetAsync(id, cancellationToken));

    /// <summary>Buscador de recepciones facturadas con material por devolver (folio REC/FPR, documento o proveedor).</summary>
    [HttpGet("supplier-returns/receipts")]
    public async Task<ActionResult<IReadOnlyList<ReturnableReceiptSummary>>> SearchReceipts([FromQuery] string? search, [FromQuery] int? supplierId,
        CancellationToken cancellationToken)
        => Ok(await returns.SearchReceiptsAsync(search, supplierId, cancellationToken));

    /// <summary>Facturas por pagar del proveedor a las que se puede aplicar la nota de crédito de la devolución.</summary>
    [HttpGet("supplier-returns/{id:int}/invoices")]
    public async Task<ActionResult<IReadOnlyList<CreditTargetInvoice>>> OpenInvoices(int id, CancellationToken cancellationToken)
        => Ok(await returns.OpenInvoicesAsync(id, cancellationToken));

    [HttpGet("supplier-returns/receipts/{receiptId:int}")]
    public async Task<ActionResult<ReturnableReceipt>> Returnable(int receiptId, CancellationToken cancellationToken)
        => Ok(await returns.ReturnableAsync(receiptId, cancellationToken));

    [HttpPost("supplier-returns")]
    [Authorize(Policy = AppPolicies.SupplierReturnsWrite)]
    public async Task<ActionResult<SupplierReturnResponse>> Create([FromBody] CreateSupplierReturnRequest request, CancellationToken cancellationToken)
    {
        var created = await returns.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPost("supplier-returns/{id:int}/approve")]
    [AllowReadOnlyRoles("La segunda autorización de devoluciones a proveedor puede darla Dirección o Administración.")]
    public async Task<ActionResult<SupplierReturnResponse>> Approve(int id, CancellationToken cancellationToken)
        => Ok(await returns.ApproveAsync(id, cancellationToken));

    [HttpPost("supplier-returns/{id:int}/cancel")]
    [Authorize(Policy = AppPolicies.SupplierReturnsWrite)]
    public async Task<ActionResult<SupplierReturnResponse>> Cancel(int id, [FromBody] CancelPayablesDocumentRequest request, CancellationToken cancellationToken)
        => Ok(await returns.CancelAsync(id, request, cancellationToken));

    [HttpPost("supplier-returns/{id:int}/settle")]
    public async Task<ActionResult<SupplierReturnResponse>> Settle(int id, [FromBody] SettleSupplierReturnRequest request, CancellationToken cancellationToken)
        => Ok(await returns.SettleAsync(id, request, cancellationToken));

    [HttpGet("quarantine")]
    public async Task<ActionResult<IReadOnlyList<QuarantineItemResponse>>> Quarantine([FromQuery] string? status, [FromQuery] int? warehouseId, CancellationToken cancellationToken)
        => Ok(await returns.QuarantineAsync(status, warehouseId, cancellationToken));

    [HttpPost("quarantine/{id:int}/resolve")]
    [Authorize(Policy = AppPolicies.QuarantineWrite)]
    public async Task<ActionResult<QuarantineItemResponse>> Resolve(int id, [FromBody] ResolveQuarantineRequest request, CancellationToken cancellationToken)
        => Ok(await returns.ResolveQuarantineAsync(id, request, cancellationToken));
}
