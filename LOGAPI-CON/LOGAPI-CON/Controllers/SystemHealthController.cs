using LOGAPI_CON.DTOs;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LOGAPI_CON.Controllers;

/// <summary>Panel de diagnóstico de IT (solo lectura): base de datos, SignalR, Google y unidades GPS.</summary>
[ApiController]
[Route("api/system/health")]
[Authorize(Policy = AppPolicies.ItSupport)]
public sealed class SystemHealthController(SystemHealthService health) : ControllerBase
{
    /// <summary>
    /// Estado actual. Siempre responde 200 con el detalle de cada componente (aunque alguno esté caído),
    /// para que el panel muestre qué falla en lugar de un error genérico.
    /// </summary>
    [HttpGet]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<SystemHealthResponse>> Get(CancellationToken cancellationToken)
        => Ok(await health.CheckAsync(cancellationToken));
}
