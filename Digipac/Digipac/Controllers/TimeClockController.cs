using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services;
using Digipac.Services.Reports;
using Digipac.Services.Sessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>
/// Reloj checador. Cualquier usuario autenticado manda sus latidos y consulta lo propio (incluido el contador de la barra
/// superior). El chequeo completo (detalle por usuario, periodos, sesiones y Excel) exige TimeClockReports: IT y Administración.
/// Los KPIs por área: IT, Administración y Dirección (todas), Supervisión (su sucursal) y encargados de departamento (sus áreas).
/// </summary>
[ApiController]
[Route("api/time-clock")]
[Authorize]
public sealed class TimeClockController(TimeClockService timeClock, TimeClockInsightsService insights, IUserScope scope, IBusinessClock clock) : ControllerBase
{
    [HttpPost("heartbeat")]
    [AllowReadOnlyRoles("El latido del reloj checador registra la actividad propia; no modifica registros operativos.")]
    public async Task<ActionResult<TimeClockStatusResponse>> Heartbeat([FromBody] TimeClockHeartbeatRequest request, CancellationToken cancellationToken)
        => Ok(await timeClock.HeartbeatAsync(request.SecondsSinceActivity, cancellationToken));

    [HttpGet("me")]
    public async Task<ActionResult<TimeClockMeResponse>> Me([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        => Ok(await insights.MeAsync(from, to, cancellationToken));

    /// <summary>Estado actual propio (contador de la barra superior): ligero, sin el historial.</summary>
    [HttpGet("current")]
    public async Task<ActionResult<TimeClockStatusResponse>> Current(CancellationToken cancellationToken)
        => Ok(await timeClock.CurrentAsync(cancellationToken));

    /// <summary>KPIs por área para RH y gerencia; el alcance lo decide el rol (ver la clase).</summary>
    [HttpGet("kpis")]
    public async Task<ActionResult<TimeClockKpiResponse>> Kpis([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromQuery] int? departmentId, CancellationToken cancellationToken)
        => Ok(await insights.KpisAsync(from, to, warehouseId, departmentId, cancellationToken));

    /// <summary>Sesiones de un usuario (chequeo completo).</summary>
    [HttpGet("sessions")]
    [Authorize(Policy = AppPolicies.TimeClockReports)]
    public async Task<ActionResult<UserSessionsResponse>> Sessions([FromQuery] string userId, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
        => Ok(await insights.SessionsAsync(userId, from, to, cancellationToken));

    [HttpGet("report")]
    [Authorize(Policy = AppPolicies.TimeClockReports)]
    public async Task<ActionResult<TimeClockReportResponse>> Report([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromQuery] string? userId, CancellationToken cancellationToken)
        => Ok(await timeClock.ReportAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), userId, cancellationToken));

    [HttpGet("report/export")]
    [Authorize(Policy = AppPolicies.TimeClockReports)]
    public async Task<IActionResult> Export([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId, [FromQuery] string? userId,
        CancellationToken cancellationToken)
    {
        var report = await timeClock.ReportAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), userId, cancellationToken);
        return File(TimeClockService.ToXlsx(report, clock.TimeZone), XlsxWorkbookWriter.ContentType,
            $"reloj-checador_{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.xlsx");
    }
}
