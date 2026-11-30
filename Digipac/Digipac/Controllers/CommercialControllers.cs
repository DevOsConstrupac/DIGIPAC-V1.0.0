using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Security;
using Digipac.Services.Accounting;
using Digipac.Services.Commercial;
using Digipac.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

/// <summary>Cotizaciones de Ventas: Cotización → Pedido/Venta → Factura (CFDI).</summary>
[ApiController]
[Route("api/sales/quotes")]
[Authorize(Policy = AppPolicies.SalesModule)]
public sealed class QuotesController(QuoteService quotes, IUserScope scope) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<QuoteResponse>>> List(
        [FromQuery] string? status, [FromQuery] int? customerId, [FromQuery] int? warehouseId, CancellationToken cancellationToken)
        => Ok(await quotes.ListAsync(status, customerId, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<QuoteResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var quote = await quotes.GetAsync(id, cancellationToken);
        await EnsureAsync(quote.WarehouseId, cancellationToken);
        return Ok(quote);
    }

    [HttpPost]
    public async Task<ActionResult<QuoteResponse>> Create([FromBody] CreateQuoteRequest request, CancellationToken cancellationToken)
    {
        await scope.ResolveWarehouseAsync(request.WarehouseId, cancellationToken);
        var created = await quotes.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Genera la venta con las partidas y precios congelados de la cotización; la venta timbra su CFDI.</summary>
    [HttpPost("{id:int}/convert")]
    public async Task<ActionResult<SalesOrderResponse>> Convert(int id, [FromBody] ConvertQuoteRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync((await quotes.GetAsync(id, cancellationToken)).WarehouseId, cancellationToken);
        return Ok(await quotes.ConvertAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<QuoteResponse>> Cancel(int id, CancellationToken cancellationToken)
    {
        await EnsureAsync((await quotes.GetAsync(id, cancellationToken)).WarehouseId, cancellationToken);
        return Ok(await quotes.CancelAsync(id, cancellationToken));
    }

    private async Task EnsureAsync(int warehouseId, CancellationToken cancellationToken)
    {
        if (!(await scope.RequireAsync(cancellationToken)).Allows(warehouseId))
        {
            throw new ForbiddenException("La cotización pertenece a otra sucursal.", "scope.foreign_warehouse");
        }
    }
}

/// <summary>Existencias del almacén activo de la caja: el vendedor solo ve y valida lo de su sucursal.</summary>
[ApiController]
[Route("api/sales/stock")]
[Authorize(Policy = AppPolicies.SalesModule)]
public sealed class SalesStockController(AppDbContext db, IUserScope scope) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarehouseStockItem>>> Get([FromQuery] int warehouseId, CancellationToken cancellationToken)
    {
        var warehouse = await scope.ResolveWarehouseAsync(warehouseId, cancellationToken) ?? warehouseId;
        return Ok(await db.WarehouseStocks.AsNoTracking().Where(item => item.WarehouseId == warehouse)
            .Select(item => new WarehouseStockItem(item.MaterialId, item.QuantityOnHand, item.QuantityReserved, item.QuantityOnHand - item.QuantityReserved))
            .ToListAsync(cancellationToken));
    }
}

/// <summary>Catálogo de clientes: edición, clasificación frecuente / no frecuente, reporte de buró y línea de crédito.</summary>
[ApiController]
[Route("api/customer-directory")]
[Authorize(Policy = AppPolicies.CustomersRead)]
public sealed class CustomerDirectoryController(CustomerDirectoryService directory, CustomerCreditService credit) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerDirectoryItem>>> List(
        [FromQuery] string? search, [FromQuery] string? classification, CancellationToken cancellationToken, [FromQuery] bool includeInactive = false)
        => Ok(await directory.ListAsync(search, classification, includeInactive, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerDirectoryItem>> Get(int id, CancellationToken cancellationToken) => Ok(await directory.GetAsync(id, cancellationToken));

    /// <summary>Alta rápida (Clientes o Ventas). RFC opcional; el crédito se solicita después y lo autoriza Dirección.</summary>
    [HttpPost]
    [Authorize(Policy = AppPolicies.CustomersWrite)]
    public async Task<ActionResult<CustomerDirectoryItem>> Create(
        [FromBody] CreateCustomerRequest request, [FromServices] CustomerOnboardingService onboarding, CancellationToken cancellationToken)
    {
        var created = await onboarding.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.CustomersWrite)]
    public async Task<ActionResult<CustomerDirectoryItem>> Update(int id, [FromBody] UpdateCustomerRequest request, CancellationToken cancellationToken)
        => Ok(await directory.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/classification")]
    [Authorize(Policy = AppPolicies.CustomersWrite)]
    public async Task<ActionResult<CustomerDirectoryItem>> Reclassify(int id, [FromBody] ReclassifyCustomerRequest request, CancellationToken cancellationToken)
        => Ok(await directory.ReclassifyAsync(id, request, cancellationToken));

    /// <summary>Línea sugerida con el historial crediticio vigente que entregó el cliente (ya no se consulta el buró).</summary>
    [HttpPost("{id:int}/credit-report")]
    [Authorize(Policy = AppPolicies.CustomersWrite)]
    public async Task<ActionResult<CreditReportResponse>> CreditReport(int id, CancellationToken cancellationToken)
        => Ok(await credit.CreditReportAsync(id, cancellationToken));

    /// <summary>Historiales crediticios entregados por el cliente, el vigente primero.</summary>
    [HttpGet("{id:int}/credit-history")]
    public async Task<ActionResult<IReadOnlyList<CreditHistoryResponse>>> CreditHistory(
        int id, [FromServices] CreditHistoryService histories, CancellationToken cancellationToken)
        => Ok(await histories.ListAsync(id, cancellationToken));

    /// <summary>Registra el historial que entregó el cliente (Contabilidad o Ventas). Multipart con «attachment» PDF opcional.</summary>
    [HttpPost("{id:int}/credit-history")]
    [Authorize(Policy = AppPolicies.CustomersWrite)]
    [RequestSizeLimit(CreditHistoryService.MaxAttachmentBytes + 256 * 1024)]
    public async Task<ActionResult<CreditHistoryResponse>> RecordCreditHistory(
        int id, [FromForm] RecordCreditHistoryRequest request, IFormFile? attachment, [FromServices] CreditHistoryService histories,
        CancellationToken cancellationToken)
    {
        await using var content = attachment?.OpenReadStream();
        return Ok(await histories.RecordAsync(id, request, content, attachment?.FileName, cancellationToken));
    }

    [HttpGet("{id:int}/credit-history/{reviewId:int}/attachment")]
    public async Task<IActionResult> CreditHistoryAttachment(int id, int reviewId, [FromServices] CreditHistoryService histories, CancellationToken cancellationToken)
    {
        var (content, fileName) = await histories.OpenAttachmentAsync(id, reviewId, cancellationToken);
        return File(content, "application/pdf", fileName);
    }

    /// <summary>Sin cambios aplica la sugerencia; con monto o plazo editados queda Pendiente de validación.</summary>
    [HttpPost("{id:int}/credit-line")]
    [Authorize(Policy = AppPolicies.CustomersWrite)]
    public async Task<ActionResult<CreditLineRequestResponse>> RequestCreditLine(int id, [FromBody] RequestCreditLineRequest request, CancellationToken cancellationToken)
        => Ok(await credit.RequestLineAsync(id, request, cancellationToken));
}

/// <summary>Solicitudes de línea de crédito: Administración / Dirección autorizan las editadas a mano.</summary>
[ApiController]
[Route("api/credit-lines")]
[Authorize(Policy = AppPolicies.CustomersRead)]
public sealed class CreditLinesController(CustomerCreditService credit) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CreditLineRequestResponse>>> List([FromQuery] string? status, [FromQuery] int? customerId, CancellationToken cancellationToken)
        => Ok(await credit.ListAsync(status, customerId, cancellationToken));

    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = AppPolicies.CreditLineApproval)]
    [AllowReadOnlyRoles("Autorizar líneas de crédito es función exclusiva de Administración y Dirección.")]
    public async Task<ActionResult<CreditLineRequestResponse>> Approve(int id, [FromBody] ReviewCreditLineRequest request, CancellationToken cancellationToken)
        => Ok(await credit.ReviewAsync(id, approve: true, request, cancellationToken));

    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = AppPolicies.CreditLineApproval)]
    [AllowReadOnlyRoles("Rechazar líneas de crédito es función exclusiva de Administración y Dirección.")]
    public async Task<ActionResult<CreditLineRequestResponse>> Reject(int id, [FromBody] ReviewCreditLineRequest request, CancellationToken cancellationToken)
        => Ok(await credit.ReviewAsync(id, approve: false, request, cancellationToken));
}

/// <summary>Herramientas de inventario: baja masiva de catálogo y auditoría de existencias.</summary>
[ApiController]
[Authorize]
public sealed class InventoryToolsController(MaterialBulkService bulk, InventoryAuditService audit, IUserScope scope) : ControllerBase
{
    /// <summary>Vista previa (dryRun) o baja definitiva con la palabra ELIMINAR.</summary>
    [HttpPost("api/materials/bulk-delete")]
    [Authorize(Policy = AppPolicies.MaterialCatalogWrite)]
    public async Task<ActionResult<BulkDeleteMaterialsResponse>> BulkDelete([FromBody] BulkDeleteMaterialsRequest request, CancellationToken cancellationToken)
        => Ok(await bulk.DeleteAsync(request, cancellationToken));

    [HttpGet("api/inventory/audit")]
    [Authorize(Policy = AppPolicies.InventoryAudit)]
    public async Task<ActionResult<InventoryAuditResponse>> Audit(
        [FromQuery] int? warehouseId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken, [FromQuery] bool onlyFindings = false)
        => Ok(await audit.BuildAsync(await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), from, to, onlyFindings, cancellationToken));

    [HttpGet("api/inventory/audit/export")]
    [Authorize(Policy = AppPolicies.InventoryAudit)]
    public async Task<IActionResult> ExportAudit(
        [FromQuery] int? warehouseId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken, [FromQuery] bool onlyFindings = false)
    {
        var report = await audit.BuildAsync(await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), from, to, onlyFindings, cancellationToken);
        return File(InventoryAuditService.ToXlsx(report), XlsxWorkbookWriter.ContentType, $"auditoria-inventario_{report.To:yyyyMMdd}.xlsx");
    }
}

/// <summary>Insumos internos de oficina (papelería, limpieza, consumibles).</summary>
[ApiController]
[Route("api/office-supplies")]
[Authorize(Policy = AppPolicies.OfficeSuppliesRead)]
public sealed class OfficeSuppliesController(OfficeSupplyService supplies) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OfficeSupplyResponse>>> List(
        [FromQuery] string? search, [FromQuery] int? warehouseId, CancellationToken cancellationToken, [FromQuery] bool lowOnly = false)
        => Ok(await supplies.ListAsync(search, lowOnly, cancellationToken, warehouseId));

    [HttpPost]
    [Authorize(Policy = AppPolicies.OfficeSuppliesWrite)]
    public async Task<ActionResult<OfficeSupplyResponse>> Create([FromBody] UpsertOfficeSupplyRequest request, CancellationToken cancellationToken)
        => Ok(await supplies.UpsertAsync(null, request, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.OfficeSuppliesWrite)]
    public async Task<ActionResult<OfficeSupplyResponse>> Update(int id, [FromBody] UpsertOfficeSupplyRequest request, CancellationToken cancellationToken)
        => Ok(await supplies.UpsertAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/movements")]
    [Authorize(Policy = AppPolicies.OfficeSuppliesWrite)]
    public async Task<ActionResult<OfficeSupplyResponse>> Move(int id, [FromBody] OfficeSupplyMovementRequest request, CancellationToken cancellationToken)
        => Ok(await supplies.MoveAsync(id, request, cancellationToken));

    [HttpGet("{id:int}/movements")]
    public async Task<ActionResult<IReadOnlyList<OfficeSupplyMovementResponse>>> Movements(int id, CancellationToken cancellationToken)
        => Ok(await supplies.MovementsAsync(id, cancellationToken));
}
