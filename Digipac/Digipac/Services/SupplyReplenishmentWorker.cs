namespace Digipac.Services;

/// <summary>
/// Revisión diaria de insumos por departamento (Etapa 4): a partir de Inventory:SupplyAlerts:Hour (hora de negocio, 8 por
/// omisión) avisa a cada encargado qué hace falta y qué está por agotarse, y deja una solicitud automática con lo que falta
/// pedir. Revisa cada 15 minutos si ya toca; corre una vez por día de negocio. Los avisos no se repiten aunque la API se
/// reinicie (DepartmentSupplyService no duplica un aviso abierto de las últimas 20 horas).
/// </summary>
public sealed class SupplyReplenishmentWorker(
    IServiceScopeFactory scopes, IConfiguration configuration, IBusinessClock clock, ILogger<SupplyReplenishmentWorker> logger) : BackgroundService
{
    private DateTime? _lastRunDate;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Inventory:SupplyAlerts:Enabled", true))
        {
            logger.LogInformation("Revisión diaria de insumos deshabilitada (Inventory:SupplyAlerts:Enabled=false).");
            return;
        }

        var hour = Math.Clamp(configuration.GetValue("Inventory:SupplyAlerts:Hour", 8), 0, 23);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));

        do
        {
            try
            {
                var now = clock.Now;
                if (now.Hour >= hour && _lastRunDate != now.Date)
                {
                    _lastRunDate = now.Date;
                    await using var scope = scopes.CreateAsyncScope();
                    var result = await scope.ServiceProvider.GetRequiredService<DepartmentSupplyService>().RunReplenishmentAsync(stoppingToken);
                    logger.LogInformation(
                        "Revisión de insumos: {Departments} departamentos, {Notified} avisos, {Requests} solicitudes nuevas, {Lines} partidas.",
                        result.DepartmentsChecked, result.Notified, result.RequestsCreated, result.RequestLinesAdded);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Falló la revisión diaria de insumos; se reintentará en la siguiente ronda.");
                _lastRunDate = null;
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
