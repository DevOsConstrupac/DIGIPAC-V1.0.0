using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LOGAPI_CON.Controllers;

/// <summary>Telemetría GPS de las unidades (equipos instalados o teléfono del chofer).</summary>
[ApiController]
[Route("api/telemetry")]
[Authorize(Roles = Viewers)]
public sealed class TelemetryController(TelemetryService telemetry) : ControllerBase
{
    private const string Viewers = LoadsController.Planners + "," + AppRoles.Driver;

    /// <summary>
    /// Recibe un lote de lecturas. Equipos GPS: encabezado <c>X-Telemetry-Key</c> + <c>deviceId</c>.
    /// Usuarios autenticados (chofer o planeación): <c>vehicleId</c>.
    /// </summary>
    [HttpPost("positions")]
    [AllowAnonymous]
    [RequestSizeLimit(1_000_000)]
    public async Task<ActionResult<TelemetryIngestResult>> Ingest([FromBody] VehiclePositionBatch batch, CancellationToken cancellationToken)
    {
        var deviceKey = Request.Headers[TelemetryService.DeviceKeyHeader].ToString();
        bool deviceMode;

        if (!string.IsNullOrEmpty(deviceKey))
        {
            if (!telemetry.IsValidDeviceKey(deviceKey))
            {
                throw new UnauthorizedAppException("La llave del equipo GPS no es válida o la integración no está configurada.", "telemetry.invalid_device_key");
            }

            deviceMode = true;
        }
        else if (User.Identity?.IsAuthenticated == true)
        {
            deviceMode = false;
        }
        else
        {
            throw new UnauthorizedAppException("Inicia sesión o envía la llave del equipo GPS.", "telemetry.unauthorized");
        }

        return Ok(await telemetry.IngestAsync(batch, deviceMode, cancellationToken));
    }

    /// <summary>Última posición de cada unidad en las últimas <paramref name="sinceHours"/> horas.</summary>
    [HttpGet("latest")]
    public async Task<ActionResult<IReadOnlyList<VehiclePositionResponse>>> GetLatest(
        [FromQuery] int sinceHours = 24, CancellationToken cancellationToken = default)
        => Ok(await telemetry.GetLatestAsync(sinceHours, cancellationToken));

    [HttpGet("vehicles/{vehicleId:int}/track")]
    public async Task<ActionResult<IReadOnlyList<VehiclePositionResponse>>> GetTrack(
        int vehicleId, [FromQuery] int hours = 12, CancellationToken cancellationToken = default)
        => Ok(await telemetry.GetTrackAsync(vehicleId, hours, cancellationToken));

    [HttpGet("status")]
    public async Task<ActionResult<TelemetryStatusResponse>> GetStatus(CancellationToken cancellationToken)
        => Ok(await telemetry.GetStatusAsync(cancellationToken));
}
