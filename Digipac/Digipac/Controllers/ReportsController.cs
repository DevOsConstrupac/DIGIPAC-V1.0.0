using System.Security.Claims;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Security;
using Digipac.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportsController(ExecutiveReportService reports, IAuthorizationService authorization, IUserScope scope) : ControllerBase
{
    private static readonly IReadOnlyDictionary<string, string> PolicyByArea = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [ReportAreas.It] = AppPolicies.ItSupport,
        [ReportAreas.Sales] = AppPolicies.SalesModule,
        [ReportAreas.Logistics] = AppPolicies.LogisticsBoard,
        [ReportAreas.Purchasing] = AppPolicies.PurchasingModule,
    };

    [HttpGet("{area}")]
    public async Task<ActionResult<ExecutiveReport>> Get(string area, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
    {
        if (!PolicyByArea.TryGetValue(area, out var policy))
        {
            throw new NotFoundException($"No existe el reporte «{area}».", "report.unknown_area");
        }

        var allowed = await authorization.AuthorizeAsync(User, policy);
        // El reporte de compras trae montos; Almacén no lo descarga.
        var hidesCosts = area.Equals(ReportAreas.Purchasing, StringComparison.OrdinalIgnoreCase)
                         && RoleDataVisibility.HidesPurchaseCosts(User.FindFirstValue(System.Security.Claims.ClaimTypes.Role));
        if (!allowed.Succeeded || hidesCosts)
        {
            return Forbid();
        }

        // Reportes locales: fuera de los roles globales (o con contexto de sucursal) solo cubren la sucursal propia.
        return Ok(await reports.BuildAsync(area.ToLowerInvariant(), from, to, await scope.ResolveWarehouseAsync(null, cancellationToken), cancellationToken));
    }
}
