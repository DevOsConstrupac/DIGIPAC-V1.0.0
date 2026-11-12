using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/system/health")]
[Authorize(Policy = AppPolicies.ItSupport)]
public sealed class SystemHealthController(SystemHealthService health) : ControllerBase
{
    /// <summary>Siempre 200 con el detalle por componente, para que el panel muestre qué falla en lugar de un error genérico.</summary>
    [HttpGet]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<SystemHealthResponse>> Get(CancellationToken cancellationToken)
        => Ok(await health.CheckAsync(cancellationToken));
}
