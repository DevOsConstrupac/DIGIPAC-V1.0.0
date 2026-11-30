using System.Reflection;
using Digipac.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>
/// Sonda pública de vida (balanceadores, scripts de despliegue y monitoreo). Solo dice si la API y la base responden:
/// sin datos de negocio, configuración ni versiones de dependencias. El detalle por componente sigue en
/// <c>api/system/health</c> (solo IT).
/// </summary>
[ApiController]
[Route("api/health")]
[AllowAnonymous]
public sealed class HealthController(AppDbContext db, ILogger<HealthController> logger) : ControllerBase
{
    private static readonly string Version =
        typeof(HealthController).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? typeof(HealthController).Assembly.GetName().Version?.ToString()
        ?? "desconocida";

    [HttpGet]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        bool databaseUp;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            databaseUp = await db.Database.CanConnectAsync(timeout.Token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "La sonda /api/health no pudo conectar con la base de datos.");
            databaseUp = false;
        }

        var body = new
        {
            status = databaseUp ? "Healthy" : "Unhealthy",
            database = databaseUp ? "Up" : "Down",
            version = Version,
            timeUtc = DateTime.UtcNow,
        };

        return databaseUp ? Ok(body) : StatusCode(StatusCodes.Status503ServiceUnavailable, body);
    }
}
