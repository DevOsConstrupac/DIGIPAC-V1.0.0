namespace Digipac.Services;

/// <summary>
/// Recordatorios de auditorías y conteos (Etapa 5): a partir de Inventory:AuditReminders:Hour (hora de negocio, 7 por
/// omisión) avisa al auditor de las auditorías que vencen dentro de Inventory:AuditReminders:DaysBefore días (1 por
/// omisión) y, una vez por día, de las vencidas. Revisa cada 15 minutos si ya toca; corre una vez por día de negocio y los
/// avisos no se repiten aunque la API se reinicie (la orden guarda cuándo avisó).
/// </summary>
public sealed class AuditReminderWorker(
    IServiceScopeFactory scopes, IConfiguration configuration, IBusinessClock clock, ILogger<AuditReminderWorker> logger) : BackgroundService
{
    private DateTime? _lastRunDate;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Inventory:AuditReminders:Enabled", true))
        {
            logger.LogInformation("Recordatorios de auditoría deshabilitados (Inventory:AuditReminders:Enabled=false).");
            return;
        }

        var hour = Math.Clamp(configuration.GetValue("Inventory:AuditReminders:Hour", 7), 0, 23);
        var daysBefore = Math.Clamp(configuration.GetValue("Inventory:AuditReminders:DaysBefore", 1), 0, 30);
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
                    var result = await scope.ServiceProvider.GetRequiredService<InventoryAuditOrderService>().RunRemindersAsync(daysBefore, stoppingToken);
                    logger.LogInformation("Recordatorios de auditoría: {Reminders} previos y {Overdue} de vencidas.", result.Reminders, result.OverdueNotices);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Fallaron los recordatorios de auditoría; se reintentará en la siguiente ronda.");
                _lastRunDate = null;
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
