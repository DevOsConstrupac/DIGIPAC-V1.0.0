using LOGAPI_CON.DTOs;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LOGAPI_CON.Controllers;

/// <summary>
/// Portal de clientes (sin sesión): consulta del estatus de un pedido con celular + número de pedido/folio.
/// Limitado por IP para impedir que se adivinen combinaciones.
/// </summary>
[ApiController]
[Route("api/public/orders")]
[AllowAnonymous]
public sealed class PublicOrdersController(CustomerPortalService portal) : ControllerBase
{
    public const string RateLimitPolicy = "public-order-lookup";

    [HttpPost("lookup")]
    [EnableRateLimiting(RateLimitPolicy)]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<PublicOrderStatusResponse>> Lookup([FromBody] PublicOrderLookupRequest request, CancellationToken cancellationToken)
        => Ok(await portal.LookupAsync(request.Phone, request.Folio, cancellationToken));
}
