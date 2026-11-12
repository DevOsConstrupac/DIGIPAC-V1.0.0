using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.CanPlanRoutes)]
public class RouteController : ControllerBase
{
    private readonly RoutePlanningService _routePlanningService;

    public RouteController(RoutePlanningService routePlanningService)
    {
        _routePlanningService = routePlanningService;
    }

    [HttpPost("plan")]
    public async Task<IActionResult> PlanRoute(
        [FromBody] PlanRouteRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Date == default)
        {
            throw new BadRequestException("Debes indicar una fecha válida.", "route.date_required");
        }

        var result = await _routePlanningService.CreatePlanAsync(
            request,
            cancellationToken);

        return Ok(result);
    }
}
