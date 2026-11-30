using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

/// <summary>Órdenes de auditoría/conteo y hallazgos por sucursal e inventario (Etapa 5).</summary>
[ApiController]
[Authorize(Roles = Readers)]
public sealed class InventoryAuditOrdersController(
    InventoryAuditOrderService audits, InventoryFindingService findings, IUserScope scope, AppDbContext db) : ControllerBase
{
    private const string Readers = AppRoles.OversightCsv + "," + AppRoles.Inventory + "," + AppRoles.Warehouse;
    private const string Planners = AppRoles.IT + "," + AppRoles.Inventory;
    private const string Counters = AppRoles.IT + "," + AppRoles.Inventory + "," + AppRoles.Warehouse;

    // ---- Órdenes de auditoría

    [HttpGet("api/inventory/audit-orders")]
    public async Task<ActionResult<IReadOnlyList<AuditOrderResponse>>> List(
        [FromQuery] int? warehouseId, [FromQuery] string? status, CancellationToken cancellationToken, [FromQuery] bool openOnly = false)
        => Ok(await audits.ListAsync(await MyWarehousesAsync(cancellationToken), warehouseId, status, openOnly, cancellationToken));

    [HttpGet("api/inventory/audit-orders/{id:int}")]
    public async Task<ActionResult<AuditOrderResponse>> Get(int id, CancellationToken cancellationToken)
    {
        await EnsureAsync(await audits.WarehouseOfAsync(id, cancellationToken), cancellationToken);
        return Ok(await audits.GetAsync(id, cancellationToken));
    }

    [HttpPost("api/inventory/audit-orders")]
    [Authorize(Roles = Planners)]
    public async Task<ActionResult<AuditOrderResponse>> Create([FromBody] CreateAuditOrderRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(request.WarehouseId, cancellationToken);
        return Ok(await audits.CreateAsync(request, cancellationToken));
    }

    [HttpPost("api/inventory/audit-orders/{id:int}/start")]
    [Authorize(Roles = Counters)]
    public async Task<ActionResult<AuditOrderResponse>> Start(int id, CancellationToken cancellationToken)
    {
        await EnsureAsync(await audits.WarehouseOfAsync(id, cancellationToken), cancellationToken);
        return Ok(await audits.StartAsync(id, cancellationToken));
    }

    /// <summary>Captura de conteos y del texto de hallazgo por partida.</summary>
    [HttpPut("api/inventory/audit-orders/{id:int}/counts")]
    [Authorize(Roles = Counters)]
    public async Task<ActionResult<AuditOrderResponse>> SaveCounts(int id, [FromBody] SaveAuditCountsRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(await audits.WarehouseOfAsync(id, cancellationToken), cancellationToken);
        return Ok(await audits.SaveCountsAsync(id, request, cancellationToken));
    }

    [HttpPost("api/inventory/audit-orders/{id:int}/submit")]
    [Authorize(Roles = Counters)]
    public async Task<ActionResult<AuditOrderResponse>> Submit(int id, CancellationToken cancellationToken)
    {
        await EnsureAsync(await audits.WarehouseOfAsync(id, cancellationToken), cancellationToken);
        return Ok(await audits.SubmitAsync(id, cancellationToken));
    }

    /// <summary>Cierre: hallazgos por cada diferencia o texto; ajustes opcionales con cuatro ojos.</summary>
    [HttpPost("api/inventory/audit-orders/{id:int}/close")]
    [Authorize(Roles = Planners)]
    public async Task<ActionResult<AuditOrderResponse>> Close(int id, [FromBody] CloseAuditOrderRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(await audits.WarehouseOfAsync(id, cancellationToken), cancellationToken);
        return Ok(await audits.CloseAsync(id, request, cancellationToken));
    }

    [HttpPost("api/inventory/audit-orders/{id:int}/cancel")]
    [Authorize(Roles = Planners)]
    public async Task<ActionResult<AuditOrderResponse>> Cancel(int id, [FromBody] CancelAuditOrderRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(await audits.WarehouseOfAsync(id, cancellationToken), cancellationToken);
        return Ok(await audits.CancelAsync(id, request, cancellationToken));
    }

    [HttpPost("api/inventory/audit-orders/reminders/run")]
    [Authorize(Roles = Planners)]
    public async Task<ActionResult<AuditReminderRunResult>> RunReminders(CancellationToken cancellationToken, [FromQuery] int daysBefore = 1)
        => Ok(await audits.RunRemindersAsync(daysBefore, cancellationToken));

    // ---- Hallazgos

    /// <summary>Reporte por sucursal y por inventario (mercancía/insumos) con el detalle filtrado.</summary>
    [HttpGet("api/inventory/findings")]
    public async Task<ActionResult<InventoryFindingReport>> Findings([FromQuery] FindingQuery query, CancellationToken cancellationToken)
        => Ok(await findings.ReportAsync(await MyWarehousesAsync(cancellationToken), query.ToFilter(), cancellationToken));

    [HttpGet("api/inventory/findings/export")]
    public async Task<IActionResult> ExportFindings([FromQuery] FindingQuery query, CancellationToken cancellationToken)
    {
        var report = await findings.ReportAsync(await MyWarehousesAsync(cancellationToken), query.ToFilter(), cancellationToken);
        return File(InventoryFindingService.ToXlsx(report), XlsxWorkbookWriter.ContentType, $"hallazgos_{report.To:yyyyMMdd}.xlsx");
    }

    [HttpGet("api/inventory/findings/{id:int}")]
    public async Task<ActionResult<InventoryFindingResponse>> Finding(int id, CancellationToken cancellationToken)
    {
        await EnsureAsync(await findings.WarehouseOfAsync(id, cancellationToken), cancellationToken);
        return Ok(await findings.GetAsync(id, cancellationToken));
    }

    [HttpPost("api/inventory/findings")]
    [Authorize(Roles = Counters)]
    public async Task<ActionResult<InventoryFindingResponse>> CreateFinding([FromBody] CreateInventoryFindingRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(request.WarehouseId, cancellationToken);
        return Ok(await findings.CreateAsync(request, cancellationToken));
    }

    [HttpPut("api/inventory/findings/{id:int}")]
    [Authorize(Roles = Planners)]
    public async Task<ActionResult<InventoryFindingResponse>> UpdateFinding(int id, [FromBody] UpdateInventoryFindingRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(await findings.WarehouseOfAsync(id, cancellationToken), cancellationToken);
        return Ok(await findings.UpdateAsync(id, request, cancellationToken));
    }

    public sealed class FindingQuery
    {
        public int? WarehouseId { get; set; }
        public string? Scope { get; set; }
        public string? Status { get; set; }
        public string? Source { get; set; }
        public string? Severity { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public string? Search { get; set; }

        public InventoryFindingFilter ToFilter() => new(WarehouseId, Scope, Status, Source, Severity, From, To, Search);
    }

    private async Task<IReadOnlyCollection<int>?> MyWarehousesAsync(CancellationToken cancellationToken)
    {
        var current = await scope.RequireAsync(cancellationToken);
        if (current.IsGlobal) return null;

        var own = current.WarehouseId!.Value;
        var main = await db.Warehouses.AsNoTracking().Where(item => item.Id == own)
            .Select(item => item.MainWarehouseId).FirstOrDefaultAsync(cancellationToken);
        return main is { } mainId && mainId != own ? [own, mainId] : [own];
    }

    private async Task EnsureAsync(int warehouseId, CancellationToken cancellationToken)
    {
        var mine = await MyWarehousesAsync(cancellationToken);
        if (mine is not null && !mine.Contains(warehouseId))
        {
            throw new ForbiddenException("La auditoría o el hallazgo no corresponde a tu sucursal.", "scope.foreign_warehouse");
        }
    }
}
