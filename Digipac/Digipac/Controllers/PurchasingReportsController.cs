using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>
/// Tablero y reportes ejecutivos de Compras y Tesorería (solo lectura, con exportación a Excel). Compras y los roles con
/// sucursal ven solo la suya; gastos y cortes de caja exigen además ExpensesRead.
/// </summary>
[ApiController]
[Route("api/reports/purchasing")]
[Authorize(Policy = AppPolicies.PurchasingReports)]
public sealed class PurchasingReportsController(PurchasingTreasuryReportService reports, IUserScope scope) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<PurchasingDashboardResponse>> Dashboard([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        CancellationToken cancellationToken)
        => Ok(await reports.DashboardAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    [HttpGet("by-supplier")]
    public async Task<ActionResult<IReadOnlyList<PurchasesBySupplierRow>>> BySupplier([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        CancellationToken cancellationToken)
        => Ok(await reports.PurchasesBySupplierAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    [HttpGet("by-supplier/export")]
    public async Task<IActionResult> BySupplierExport([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId, CancellationToken cancellationToken)
    {
        var rows = await reports.PurchasesBySupplierAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken);
        var (start, end) = Period(from, to);
        return File(PurchasingTreasuryReportService.PurchasesBySupplierToXlsx(start, end, rows), XlsxWorkbookWriter.ContentType, $"compras-por-proveedor_{start:yyyyMMdd}-{end:yyyyMMdd}.xlsx");
    }

    [HttpGet("cost-variance")]
    public async Task<ActionResult<IReadOnlyList<CostVarianceRow>>> CostVariance([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromQuery] int? supplierId, [FromQuery] decimal? minPercent, [FromQuery] bool onlyOverTolerance = false, CancellationToken cancellationToken = default)
        => Ok(await reports.CostVarianceAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), supplierId, minPercent, onlyOverTolerance,
            cancellationToken));

    [HttpGet("cost-variance/export")]
    public async Task<IActionResult> CostVarianceExport([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId, [FromQuery] int? supplierId,
        [FromQuery] decimal? minPercent, [FromQuery] bool onlyOverTolerance = false, CancellationToken cancellationToken = default)
    {
        var rows = await reports.CostVarianceAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), supplierId, minPercent, onlyOverTolerance,
            cancellationToken);
        var (start, end) = Period(from, to);
        return File(PurchasingTreasuryReportService.CostVarianceToXlsx(start, end, reports.CostTolerancePercent, rows), XlsxWorkbookWriter.ContentType,
            $"variacion-costos_{start:yyyyMMdd}-{end:yyyyMMdd}.xlsx");
    }

    [HttpGet("expenses")]
    [Authorize(Policy = AppPolicies.ExpensesRead)]
    public async Task<ActionResult<ExpensesReportResponse>> Expenses([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        CancellationToken cancellationToken)
        => Ok(await reports.ExpensesAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    [HttpGet("expenses/export")]
    [Authorize(Policy = AppPolicies.ExpensesRead)]
    public async Task<IActionResult> ExpensesExport([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId, CancellationToken cancellationToken)
    {
        var report = await reports.ExpensesAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken);
        return File(PurchasingTreasuryReportService.ExpensesToXlsx(report), XlsxWorkbookWriter.ContentType, $"gastos-por-departamento_{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.xlsx");
    }

    [HttpGet("cash-cuts")]
    [Authorize(Policy = AppPolicies.ExpensesRead)]
    public async Task<ActionResult<CashCutsReportResponse>> CashCuts([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromQuery] bool onlyDifferences = false, CancellationToken cancellationToken = default)
        => Ok(await reports.CashCutsAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), onlyDifferences, cancellationToken));

    [HttpGet("cash-cuts/export")]
    [Authorize(Policy = AppPolicies.ExpensesRead)]
    public async Task<IActionResult> CashCutsExport([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromQuery] bool onlyDifferences = false, CancellationToken cancellationToken = default)
    {
        var report = await reports.CashCutsAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), onlyDifferences, cancellationToken);
        return File(PurchasingTreasuryReportService.CashCutsToXlsx(report), XlsxWorkbookWriter.ContentType, $"cortes-de-caja_{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.xlsx");
    }

    private (DateTime Start, DateTime End) Period(DateTime? from, DateTime? to)
    {
        var end = (to ?? reports.Today).Date;
        return ((from ?? new DateTime(end.Year, end.Month, 1)).Date, end);
    }
}
