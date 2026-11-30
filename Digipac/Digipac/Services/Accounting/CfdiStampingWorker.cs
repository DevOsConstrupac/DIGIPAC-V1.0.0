using Digipac.Data;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

/// <summary>
/// Cola de timbrado: cada minuto (Cfdi:RetryIntervalSeconds) timbra las facturas que quedaron Pendientes o con error
/// del PAC, con espera creciente entre intentos (intento² minutos) y hasta MaxAutomaticAttempts. Los errores de
/// datos fiscales no se reintentan solos: esperan la corrección en el monitor fiscal.
/// </summary>
public sealed class CfdiStampingWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<CfdiStampingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Cfdi:BackgroundStamping", true))
        {
            logger.LogInformation("Timbrado en segundo plano deshabilitado (Cfdi:BackgroundStamping=false).");
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Max(10, configuration.GetValue("Cfdi:RetryIntervalSeconds", 60)));
        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Falló la ronda de timbrado automático; se reintentará en {Interval}.", interval);
            }
        }
    }

    public async Task<int> RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cfdi = scope.ServiceProvider.GetRequiredService<CfdiService>();
        var now = DateTime.UtcNow;

        var candidates = await db.CfdiInvoices.AsNoTracking()
            .Where(item => item.StampAttempts < CfdiService.MaxAutomaticAttempts &&
                           (item.Status == CfdiStatus.Pending ||
                            (item.Status == CfdiStatus.Error && item.ErrorKind == CfdiErrorKind.Pac)))
            .OrderBy(item => item.Type).ThenBy(item => item.Id)
            .Select(item => new { item.Id, item.StampAttempts, item.LastAttemptAtUtc, item.CreatedAtUtc })
            .Take(50)
            .ToListAsync(cancellationToken);

        var stamped = 0;
        foreach (var candidate in candidates)
        {
            var wait = TimeSpan.FromMinutes(candidate.StampAttempts * candidate.StampAttempts);
            var last = candidate.LastAttemptAtUtc ?? candidate.CreatedAtUtc;
            if (candidate.StampAttempts > 0 && now - last < wait) continue;
            if (candidate.StampAttempts == 0 && now - candidate.CreatedAtUtc < TimeSpan.FromSeconds(30)) continue;

            var invoice = await cfdi.StampAsync(candidate.Id, cancellationToken);
            if (invoice.Status == CfdiStatus.Stamped) stamped++;
        }

        if (stamped > 0) logger.LogInformation("Timbrado automático: {Count} CFDI timbrados.", stamped);
        return stamped;
    }
}
