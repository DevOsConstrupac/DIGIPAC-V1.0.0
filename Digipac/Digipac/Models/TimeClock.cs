namespace Digipac.Models;

/// <summary>
/// Tabla SESIONESUSUARIO: una fila por inicio de sesión. El JWT lleva su Id (claim <c>dgp_sid</c>); renovar exige que la
/// sesión siga abierta y dentro de su límite de jornada (<see cref="MaxExpiresAtUtc"/>). Cerrar sesión la termina, así que
/// un token ya no puede renovarse después de «Salir» (el token vigente caduca solo, en minutos).
/// </summary>
public sealed class UserSession
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }

    /// <summary>Vencimiento del último token emitido (se mueve con cada renovación).</summary>
    public DateTime TokenExpiresAtUtc { get; set; }

    /// <summary>Límite absoluto de la sesión (inicio + Auth:Session:MaxSessionHours): no se renueva más allá.</summary>
    public DateTime MaxExpiresAtUtc { get; set; }

    public DateTime LastRefreshAtUtc { get; set; }
    public int RefreshCount { get; set; }
    public DateTime? EndedAtUtc { get; set; }

    /// <summary><see cref="UserSessionEndReasons"/>.</summary>
    public string? EndReason { get; set; }

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public bool IsLive(DateTime nowUtc) => EndedAtUtc is null && TokenExpiresAtUtc > nowUtc;
}

public static class UserSessionEndReasons
{
    /// <summary>El usuario pulsó «Salir».</summary>
    public const string Logout = "Logout";

    /// <summary>El cliente cerró la sesión por inactividad (aviso sin respuesta).</summary>
    public const string Idle = "Idle";

    /// <summary>Se alcanzó el límite de jornada de la sesión.</summary>
    public const string Limit = "Limit";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Logout, Idle, Limit };
}

public enum TimeClockStatus
{
    Open = 0,
    Closed = 1
}

/// <summary>
/// Tabla RELOJCHECADOR: un periodo entrada → salida de un usuario (puede haber varios por día). Un solo periodo abierto
/// por usuario aunque tenga varias pestañas o equipos. El tiempo se clasifica con el umbral de inactividad vigente al abrir
/// el periodo (<see cref="IdleThresholdMinutes"/>): cada intervalo entre dos actividades reales cuenta como ACTIVO si dura
/// hasta el umbral y como INACTIVO completo si lo supera.
/// </summary>
public sealed class TimeClockEntry
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    /// <summary>Sucursal asignada al usuario al checar entrada (NULL para roles globales sin sucursal).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Día de negocio (America/Merida) de la entrada.</summary>
    public DateTime BusinessDate { get; set; }

    public DateTime ClockInAtUtc { get; set; }
    public DateTime? ClockOutAtUtc { get; set; }

    /// <summary>Última actividad real (interacción, navegación u operación) reportada por el cliente.</summary>
    public DateTime LastActivityAtUtc { get; set; }

    /// <summary>Último latido recibido (la pestaña seguía abierta, haya o no actividad).</summary>
    public DateTime LastSeenAtUtc { get; set; }

    public int ActiveSeconds { get; set; }
    public int IdleSeconds { get; set; }
    public int IdleThresholdMinutes { get; set; }
    public int ActivityCount { get; set; }
    public int HeartbeatCount { get; set; }
    public TimeClockStatus Status { get; set; } = TimeClockStatus.Open;

    /// <summary><see cref="TimeClockCloseReasons"/>.</summary>
    public string? CloseReason { get; set; }
}

public static class TimeClockCloseReasons
{
    /// <summary>Salida explícita («Salir»): la salida es la hora del cierre y el último tramo se clasifica con el umbral.</summary>
    public const string Logout = "Logout";

    /// <summary>Sin actividad por más de TimeClock:AutoClockOutMinutes o sesión vencida: la salida es la última actividad.</summary>
    public const string Inactivity = "Inactivity";

    /// <summary>La actividad siguiente cayó en otro día de negocio: la salida es la última actividad del día anterior.</summary>
    public const string DayChange = "DayChange";
}
