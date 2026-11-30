namespace Digipac.Services.Sessions;

/// <summary>
/// Política de sesión y reloj checador (configurable; valores fuera de rango se ajustan al límite más cercano).
/// <list type="bullet">
/// <item><c>Auth:Session:AccessTokenMinutes</c> (60, 5–240): vida de cada token. Con actividad el cliente lo renueva en
/// silencio; sin actividad vence y la sesión se cierra (ese es el cierre por inactividad).</item>
/// <item><c>Auth:Session:MaxSessionHours</c> (10, 1–16): límite de jornada; después hay que volver a iniciar sesión.</item>
/// <item><c>Auth:Session:WarningMinutes</c> (5, 1–30): aviso previo al vencimiento, con botón «Seguir conectado».</item>
/// <item><c>TimeClock:Enabled</c> (true), <c>TimeClock:IdleThresholdMinutes</c> (5, 1–60),
/// <c>TimeClock:HeartbeatSeconds</c> (60, 30–300), <c>TimeClock:AutoClockOutMinutes</c> (120, umbral–720).</item>
/// </list>
/// </summary>
public sealed record SessionPolicy(
    int AccessTokenMinutes,
    int MaxSessionHours,
    int WarningMinutes,
    bool TimeClockEnabled,
    int IdleThresholdMinutes,
    int HeartbeatSeconds,
    int AutoClockOutMinutes)
{
    public static readonly SessionPolicy Default = new(60, 10, 5, true, 5, 60, 120);

    public static SessionPolicy From(IConfiguration configuration)
    {
        var access = Math.Clamp(configuration.GetValue("Auth:Session:AccessTokenMinutes", Default.AccessTokenMinutes), 5, 240);
        var maxHours = Math.Clamp(configuration.GetValue("Auth:Session:MaxSessionHours", Default.MaxSessionHours), 1, 16);
        // El aviso debe caber dentro de la vida del token.
        var warning = Math.Clamp(configuration.GetValue("Auth:Session:WarningMinutes", Default.WarningMinutes), 1, Math.Min(30, Math.Max(1, access - 1)));
        var idle = Math.Clamp(configuration.GetValue("TimeClock:IdleThresholdMinutes", Default.IdleThresholdMinutes), 1, 60);
        var heartbeat = Math.Clamp(configuration.GetValue("TimeClock:HeartbeatSeconds", Default.HeartbeatSeconds), 30, 300);
        var autoClose = Math.Clamp(configuration.GetValue("TimeClock:AutoClockOutMinutes", Default.AutoClockOutMinutes), idle, 720);

        return new SessionPolicy(access, maxHours, warning, configuration.GetValue("TimeClock:Enabled", true), idle, heartbeat, autoClose);
    }

    public TimeSpan AccessTokenLifetime => TimeSpan.FromMinutes(AccessTokenMinutes);
    public TimeSpan MaxSessionLifetime => TimeSpan.FromHours(MaxSessionHours);
    public TimeSpan AutoClockOutAfter => TimeSpan.FromMinutes(AutoClockOutMinutes);

    /// <summary>Máximo retraso aceptado para «hace cuántos segundos hubo actividad» (dos latidos y medio).</summary>
    public int MaxActivityLagSeconds => HeartbeatSeconds * 5 / 2;

    /// <summary>Latidos más seguidos que esto (y sin actividad nueva) no se escriben en la base.</summary>
    public static readonly TimeSpan MinHeartbeatSpacing = TimeSpan.FromSeconds(20);
}
