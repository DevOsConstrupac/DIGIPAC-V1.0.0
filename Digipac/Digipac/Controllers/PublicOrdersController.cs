using Digipac.DTOs;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Digipac.Controllers;

/// <summary>Portal sin sesión: celular + folio, limitado por IP para que no se adivinen pedidos.</summary>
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
