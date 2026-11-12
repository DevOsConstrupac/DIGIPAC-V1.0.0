using Digipac.Security;
using System.ComponentModel.DataAnnotations;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

public sealed class ZoneQuoteRequest
{
    /// <summary>Coordenadas "lat,lng" o una dirección (se geocodifica en Mérida).</summary>
    [Required, StringLength(500, MinimumLength = 3)]
    public string Location { get; set; } = string.Empty;
}

public sealed record ZoneQuoteResponse(ZoneClassification Classification, double Latitude, double Longitude);

public sealed record ZonesResponse(IReadOnlyList<LogisticsZone> Zones, IReadOnlyList<GeoPoint> Periferico, GeoPoint Center, OutsideMeridaFee OutsideFee);

[ApiController]
[Route("api/zones")]
[Authorize]
public sealed class ZonesController(MeridaZoning zoning, IMapsService maps) : ControllerBase
{
    [HttpGet]
    public ActionResult<ZonesResponse> Get() =>
        Ok(new ZonesResponse(zoning.Zones, zoning.Ring, MeridaZoning.Center, zoning.Fee));

    [HttpPost("quote")]
    [AllowReadOnlyRoles("Cotización de zona: viaja por POST pero no modifica nada.")]
    public async Task<ActionResult<ZoneQuoteResponse>> Quote([FromBody] ZoneQuoteRequest request, CancellationToken cancellationToken)
    {
        var point = MeridaZoning.ParsePoint(request.Location) ?? await maps.GeocodeAsync(request.Location, cancellationToken);
        if (point is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Ubicación no encontrada",
                Detail = "No se pudo ubicar la dirección; verifica calle, número y colonia.",
                Extensions = { ["errorCode"] = "zones.not_found", ["message"] = "No se pudo ubicar la dirección; verifica calle, número y colonia." },
            });
        }

        return Ok(new ZoneQuoteResponse(zoning.Classify(point.Value), point.Value.Latitude, point.Value.Longitude));
    }
}
