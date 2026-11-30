using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Reports;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Sessions;

/// <summary>
/// Reloj checador: entrada al iniciar sesión (o con la primera actividad tras un cierre por inactividad), latidos del
/// cliente con la actividad real y salida al cerrar sesión. Clasificación: cada intervalo entre dos actividades cuenta
/// como ACTIVO si dura hasta el umbral (TimeClock:IdleThresholdMinutes) y como INACTIVO completo si lo supera.
/// Sin actividad por TimeClock:AutoClockOutMinutes el periodo se cierra con salida = última actividad.
/// Solo se guardan instantes y contadores: nunca qué teclas, pantallas o datos tocó el usuario.
/// </summary>
public sealed class TimeClockService(AppDbContext db, IBusinessClock clock, SessionPolicy policy, ICurrentUser currentUser, ILogger<TimeClockService> logger)
{
    public const int MaxRangeDays = 93;

    /// <summary>Chequeo de jornada completo (detalle por usuario, periodos y sesiones): solo IT y Administración.</summary>
    public static readonly string[] DetailViewers = [AppRoles.IT, AppRoles.Administrator];

    public SessionPolicy Policy => policy;

    // ---------------------------------------------------------------- Registro

    /// <summary>Entrada al iniciar sesión: reutiliza el periodo abierto vigente o abre uno nuevo.</summary>
    public async Task ClockInAsync(string userId, DateTime atUtc, CancellationToken cancellationToken)
    {
        if (!policy.TimeClockEnabled)
            return;

        await WithRetryAsync(async () =>
        {
            var entry = await CurrentOrCloseStaleAsync(userId, atUtc, cancellationToken);
            if (entry is null)
                await OpenAsync(userId, atUtc, cancellationToken);
            else
                RegisterActivity(entry, atUtc);

            await db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    /// <summary>Latido del usuario autenticado. Sin actividad no reabre un periodo cerrado por inactividad.</summary>
    public async Task<TimeClockStatusResponse> HeartbeatAsync(int? secondsSinceActivity, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var now = clock.UtcNow;
        if (!policy.TimeClockEnabled)
            return Disabled();

        DateTime? activityAt = secondsSinceActivity is { } seconds
            ? now.AddSeconds(-Math.Clamp(seconds, 0, policy.MaxActivityLagSeconds))
            : null;

        TimeClockEntry? result = null;
        await WithRetryAsync(async () =>
        {
            var entry = await CurrentOrCloseStaleAsync(userId, activityAt ?? now, cancellationToken);

            if (entry is null)
            {
                if (activityAt is not null)
                {
                    entry = await OpenAsync(userId, activityAt.Value, cancellationToken);
                    entry.LastSeenAtUtc = now;
                    entry.HeartbeatCount = 1;
                }
            }
            else if (activityAt is null && now - entry.LastSeenAtUtc < SessionPolicy.MinHeartbeatSpacing)
            {
                // Latidos demasiado seguidos sin actividad (varias pestañas): no hace falta escribir.
                result = entry;
                return;
            }
            else
            {
                if (activityAt is not null)
                    RegisterActivity(entry, activityAt.Value);
                entry.LastSeenAtUtc = now > entry.LastSeenAtUtc ? now : entry.LastSeenAtUtc;
                entry.HeartbeatCount++;
            }

            await db.SaveChangesAsync(cancellationToken);
            result = entry;
        }, cancellationToken);

        return await WithTodayAsync(Status(result, now), userId, now, cancellationToken);
    }

    /// <summary>
    /// Salida. <paramref name="explicitLogout"/>: «Salir» (salida = ahora; el último tramo se clasifica con el umbral).
    /// Si no: cierre por inactividad o fin de jornada de sesión (salida = última actividad).
    /// </summary>
    public async Task ClockOutAsync(string userId, DateTime atUtc, bool explicitLogout, CancellationToken cancellationToken)
    {
        if (!policy.TimeClockEnabled)
            return;

        await WithRetryAsync(async () =>
        {
            var entry = await CurrentOrCloseStaleAsync(userId, atUtc, cancellationToken);
            if (entry is not null)
            {
                if (explicitLogout)
                    Close(entry, atUtc, TimeClockCloseReasons.Logout, countTail: true);
                else
                    Close(entry, entry.LastActivityAtUtc, TimeClockCloseReasons.Inactivity, countTail: false);
            }

            await db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    // ---------------------------------------------------------------- Consulta

    public async Task<TimeClockStatusResponse> CurrentAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!policy.TimeClockEnabled)
            return Disabled();

        var entry = await db.TimeClockEntries.AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == userId && item.Status == TimeClockStatus.Open, cancellationToken);
        var now = clock.UtcNow;
        return await WithTodayAsync(Status(entry, now), userId, now, cancellationToken);
    }

    /// <summary>Acumulado del día de negocio (periodos cerrados de hoy + el periodo en curso): lo muestra el contador de la barra superior.</summary>
    private async Task<TimeClockStatusResponse> WithTodayAsync(TimeClockStatusResponse status, string userId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (!status.Enabled)
            return status;

        var today = clock.ToBusinessDate(nowUtc);
        var closed = await db.TimeClockEntries.AsNoTracking()
            .Where(item => item.UserId == userId && item.BusinessDate == today && item.Status == TimeClockStatus.Closed)
            .GroupBy(_ => 1)
            .Select(group => new { Active = group.Sum(item => item.ActiveSeconds), Idle = group.Sum(item => item.IdleSeconds) })
            .FirstOrDefaultAsync(cancellationToken);

        return status with
        {
            TodayActiveSeconds = (closed?.Active ?? 0) + status.ActiveSeconds,
            TodayIdleSeconds = (closed?.Idle ?? 0) + status.IdleSeconds,
        };
    }

    /// <summary>Mis días (por omisión, los últimos 7) y mi estado actual. Cualquier usuario autenticado, solo lo propio.</summary>
    public async Task<TimeClockMeResponse> MeAsync(DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var end = (to ?? clock.Today).Date;
        var (start, finish) = Period(from ?? end.AddDays(-6), end);
        var rows = await RowsAsync(start, finish, warehouseId: null, [userId], cancellationToken);
        return new TimeClockMeResponse(await CurrentAsync(cancellationToken), rows, null);
    }

    /// <summary>Reporte por usuario y fecha. <paramref name="warehouseId"/> ya viene resuelto por el alcance del usuario.</summary>
    public async Task<TimeClockReportResponse> ReportAsync(DateTime? from, DateTime? to, int? warehouseId, string? userId, CancellationToken cancellationToken)
    {
        var end = (to ?? clock.Today).Date;
        var (start, finish) = Period(from ?? end, end);
        var rows = await RowsAsync(start, finish, warehouseId, string.IsNullOrWhiteSpace(userId) ? null : [userId.Trim()], cancellationToken);

        var byUser = rows
            .GroupBy(row => row.UserId)
            .Select(group =>
            {
                var first = group.First();
                var active = group.Sum(row => row.ActiveSeconds);
                var idle = group.Sum(row => row.IdleSeconds);
                return new TimeClockUserTotal(first.UserId, first.Username, first.Role, first.WarehouseName, group.Count(), active, idle, active + idle, Percent(active, idle),
                    group.Sum(row => row.Activities), first.DepartmentName);
            })
            .OrderByDescending(item => item.TotalSeconds)
            .ThenBy(item => item.Username, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var totalActive = rows.Sum(row => row.ActiveSeconds);
        var totalIdle = rows.Sum(row => row.IdleSeconds);
        var summary = new TimeClockSummary(byUser.Count, rows.Count, totalActive, totalIdle, totalActive + totalIdle, Percent(totalActive, totalIdle),
            rows.Count(row => row.Open));

        return new TimeClockReportResponse(start, finish, policy.IdleThresholdMinutes, policy.AutoClockOutMinutes, summary, byUser, rows);
    }

    public static byte[] ToXlsx(TimeClockReportResponse report, TimeZoneInfo zone)
    {
        string Local(DateTime? utc) => utc is null ? "En curso" : TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), zone).ToString("HH:mm");

        var summary = new XlsxSheet("Resumen por usuario", 30, 16, 22, 8, 14, 14, 14, 10) { FreezeAfterRow = 3 };
        summary.Row(XlsxCell.Text("Reloj checador · resumen por usuario", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Del {report.From:dd/MM/yyyy} al {report.To:dd/MM/yyyy} · inactivo = más de {report.IdleThresholdMinutes} min sin actividad · horas en formato decimal", XlsxStyle.Muted))
            .Row(Headers("Usuario", "Rol", "Sucursal", "Días", "Horas activas", "Horas inactivas", "Horas totales", "% activo"));
        foreach (var user in report.ByUser)
        {
            summary.Row(XlsxCell.Text(user.Username), XlsxCell.Text(user.Role), XlsxCell.Text(user.WarehouseName ?? "Sin sucursal"), XlsxCell.Int(user.Days),
                Hours(user.ActiveSeconds), Hours(user.IdleSeconds), Hours(user.TotalSeconds), XlsxCell.Money(user.ActivePercent));
        }

        summary.Row(XlsxCell.Text("Total", XlsxStyle.Bold), XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Int(report.Summary.Days),
            Hours(report.Summary.ActiveSeconds, true), Hours(report.Summary.IdleSeconds, true), Hours(report.Summary.TotalSeconds, true), XlsxCell.Money(report.Summary.ActivePercent, true));

        var detail = new XlsxSheet("Detalle por día", 12, 30, 16, 22, 10, 10, 8, 14, 14, 14, 10) { FreezeAfterRow = 3 };
        detail.Row(XlsxCell.Text("Reloj checador · detalle por usuario y fecha", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Del {report.From:dd/MM/yyyy} al {report.To:dd/MM/yyyy} · horas locales (America/Merida)", XlsxStyle.Muted))
            .Row(Headers("Fecha", "Usuario", "Rol", "Sucursal", "Entrada", "Salida", "Periodos", "Horas activas", "Horas inactivas", "Horas totales", "% activo"));
        foreach (var row in report.Rows)
        {
            detail.Row(XlsxCell.Text(row.BusinessDate.ToString("dd/MM/yyyy")), XlsxCell.Text(row.Username), XlsxCell.Text(row.Role), XlsxCell.Text(row.WarehouseName ?? "Sin sucursal"),
                XlsxCell.Text(Local(row.FirstClockInAtUtc)), XlsxCell.Text(row.Open ? "En curso" : Local(row.LastClockOutAtUtc)), XlsxCell.Int(row.Entries),
                Hours(row.ActiveSeconds), Hours(row.IdleSeconds), Hours(row.TotalSeconds), XlsxCell.Money(row.ActivePercent));
        }

        return XlsxWorkbookWriter.Build("Reloj checador", [summary, detail]);
    }

    // ---------------------------------------------------------------- Reglas (puras, probadas por separado)

    /// <summary>Suma el intervalo desde la actividad anterior: activo si cabe en el umbral, inactivo completo si lo supera.</summary>
    public static void RegisterActivity(TimeClockEntry entry, DateTime atUtc)
    {
        if (atUtc <= entry.LastActivityAtUtc)
            return;

        AddGap(entry, atUtc - entry.LastActivityAtUtc);
        entry.LastActivityAtUtc = atUtc;
        entry.ActivityCount++;
    }

    public static void Close(TimeClockEntry entry, DateTime atUtc, string reason, bool countTail)
    {
        if (entry.Status == TimeClockStatus.Closed)
            return;

        if (countTail && atUtc > entry.LastActivityAtUtc)
            AddGap(entry, atUtc - entry.LastActivityAtUtc);

        entry.ClockOutAtUtc = countTail && atUtc > entry.LastActivityAtUtc ? atUtc : entry.LastActivityAtUtc;
        entry.Status = TimeClockStatus.Closed;
        entry.CloseReason = reason;
    }

    /// <summary>Vista de un periodo al instante <paramref name="nowUtc"/>; los abiertos incluyen el tramo en curso (sin escribir).</summary>
    public static TimeClockEntryView Effective(TimeClockEntry entry, DateTime nowUtc, SessionPolicy policy)
    {
        if (entry.Status == TimeClockStatus.Closed)
        {
            return new TimeClockEntryView(entry.Id, entry.ClockInAtUtc, entry.ClockOutAtUtc, entry.LastActivityAtUtc, entry.ActiveSeconds, entry.IdleSeconds,
                nameof(TimeClockStatus.Closed), entry.CloseReason);
        }

        if (IsStale(entry, nowUtc, policy))
        {
            return new TimeClockEntryView(entry.Id, entry.ClockInAtUtc, entry.LastActivityAtUtc, entry.LastActivityAtUtc, entry.ActiveSeconds, entry.IdleSeconds,
                nameof(TimeClockStatus.Closed), TimeClockCloseReasons.Inactivity);
        }

        var tail = nowUtc > entry.LastActivityAtUtc ? Seconds(nowUtc - entry.LastActivityAtUtc) : 0;
        var withinThreshold = tail <= entry.IdleThresholdMinutes * 60;
        return new TimeClockEntryView(entry.Id, entry.ClockInAtUtc, null, entry.LastActivityAtUtc,
            entry.ActiveSeconds + (withinThreshold ? tail : 0), entry.IdleSeconds + (withinThreshold ? 0 : tail), nameof(TimeClockStatus.Open), null);
    }

    public static bool IsStale(TimeClockEntry entry, DateTime nowUtc, SessionPolicy policy) =>
        entry.Status == TimeClockStatus.Open && nowUtc - entry.LastActivityAtUtc > policy.AutoClockOutAfter;

    // ---------------------------------------------------------------- Internos

    private static void AddGap(TimeClockEntry entry, TimeSpan gap)
    {
        var seconds = Seconds(gap);
        if (seconds <= entry.IdleThresholdMinutes * 60)
            entry.ActiveSeconds += seconds;
        else
            entry.IdleSeconds += seconds;
    }

    private static int Seconds(TimeSpan span) => (int)Math.Min(int.MaxValue, Math.Round(span.TotalSeconds));

    internal static decimal Percent(int active, int idle) => active + idle == 0 ? 0m : Math.Round(active * 100m / (active + idle), 1);

    /// <summary>Periodo abierto vigente del usuario; cierra el que quedó vencido por inactividad o es de otro día de negocio.</summary>
    private async Task<TimeClockEntry?> CurrentOrCloseStaleAsync(string userId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var entry = await db.TimeClockEntries.FirstOrDefaultAsync(item => item.UserId == userId && item.Status == TimeClockStatus.Open, cancellationToken);
        if (entry is null)
            return null;

        if (IsStale(entry, atUtc, policy))
        {
            Close(entry, entry.LastActivityAtUtc, TimeClockCloseReasons.Inactivity, countTail: false);
            return null;
        }

        if (clock.ToBusinessDate(atUtc) != entry.BusinessDate.Date)
        {
            Close(entry, entry.LastActivityAtUtc, TimeClockCloseReasons.DayChange, countTail: false);
            return null;
        }

        return entry;
    }

    private async Task<TimeClockEntry> OpenAsync(string userId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var warehouseId = await db.AuthUsers.AsNoTracking().Where(user => user.Id == userId).Select(user => user.WarehouseId).FirstOrDefaultAsync(cancellationToken);
        var entry = new TimeClockEntry
        {
            UserId = userId,
            WarehouseId = warehouseId,
            BusinessDate = clock.ToBusinessDate(atUtc),
            ClockInAtUtc = atUtc,
            LastActivityAtUtc = atUtc,
            LastSeenAtUtc = atUtc,
            IdleThresholdMinutes = policy.IdleThresholdMinutes,
            ActivityCount = 1,
            Status = TimeClockStatus.Open,
        };
        db.TimeClockEntries.Add(entry);
        return entry;
    }

    /// <summary>Dos pestañas pueden abrir a la vez: el índice único filtrado rechaza la segunda y se reintenta sobre la primera.</summary>
    private async Task WithRetryAsync(Func<Task> action, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await action();
                return;
            }
            catch (DbUpdateException exception) when (attempt < 3)
            {
                logger.LogInformation(exception, "Reloj checador: conflicto al guardar (intento {Attempt}); se reintenta.", attempt);
                db.ChangeTracker.Clear();
                await Task.Delay(50 * attempt, cancellationToken);
            }
        }
    }

    internal (DateTime Start, DateTime End) Period(DateTime from, DateTime to)
    {
        var start = from.Date;
        var end = to.Date;
        if (start > end)
            throw new BadRequestException("La fecha inicial no puede ser posterior a la final.", "timeclock.invalid_range");
        if ((end - start).TotalDays >= MaxRangeDays)
            throw new BadRequestException($"El periodo no puede pasar de {MaxRangeDays} días.", "timeclock.range_too_long");
        return (start, end);
    }

    /// <summary>Días por usuario. <paramref name="userIds"/> NULL = todos; vacío = ninguno (p. ej. un departamento sin integrantes).</summary>
    internal async Task<List<TimeClockDayRow>> RowsAsync(DateTime from, DateTime to, int? warehouseId, IReadOnlyCollection<string>? userIds, CancellationToken cancellationToken)
    {
        if (userIds is { Count: 0 })
            return [];

        var query = db.TimeClockEntries.AsNoTracking().Where(item => item.BusinessDate >= from && item.BusinessDate <= to);
        if (warehouseId is not null)
            query = query.Where(item => item.WarehouseId == warehouseId);
        if (userIds is not null)
            query = query.Where(item => userIds.Contains(item.UserId));

        var entries = await query.OrderBy(item => item.ClockInAtUtc).ToListAsync(cancellationToken);
        if (entries.Count == 0)
            return [];

        var entryUserIds = entries.Select(item => item.UserId).Distinct().ToList();
        var users = await db.AuthUsers.AsNoTracking().Where(user => entryUserIds.Contains(user.Id))
            .Select(user => new { user.Id, user.Username, user.Role, user.DepartmentId }).ToDictionaryAsync(user => user.Id, cancellationToken);
        var departmentIds = users.Values.Where(user => user.DepartmentId != null).Select(user => user.DepartmentId!.Value).Distinct().ToList();
        var departments = departmentIds.Count == 0
            ? []
            : await db.Departments.AsNoTracking().Where(item => departmentIds.Contains(item.Id))
                .Select(item => new { item.Id, item.Name }).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var warehouseIds = entries.Where(item => item.WarehouseId != null).Select(item => item.WarehouseId!.Value).Distinct().ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Name }).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);

        var now = clock.UtcNow;
        return entries
            .GroupBy(item => (item.UserId, Date: item.BusinessDate.Date))
            .Select(group =>
            {
                var views = group.Select(item => Effective(item, now, policy)).ToList();
                var first = group.First();
                var user = users.GetValueOrDefault(first.UserId);
                var active = views.Sum(view => view.ActiveSeconds);
                var idle = views.Sum(view => view.IdleSeconds);
                var open = views.Any(view => view.Status == nameof(TimeClockStatus.Open));
                return new TimeClockDayRow(
                    first.UserId,
                    user?.Username ?? first.UserId,
                    user?.Role.Trim() ?? string.Empty,
                    first.WarehouseId,
                    first.WarehouseId is { } id ? warehouses.GetValueOrDefault(id) : null,
                    group.Key.Date,
                    views.Min(view => view.ClockInAtUtc),
                    open ? null : views.Max(view => view.ClockOutAtUtc),
                    open,
                    views.Count,
                    active,
                    idle,
                    active + idle,
                    Percent(active, idle),
                    views,
                    group.Sum(item => item.ActivityCount),
                    user?.DepartmentId,
                    user?.DepartmentId is { } departmentId ? departments.GetValueOrDefault(departmentId) : null);
            })
            .OrderByDescending(row => row.BusinessDate)
            .ThenBy(row => row.Username, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private TimeClockStatusResponse Status(TimeClockEntry? entry, DateTime nowUtc)
    {
        if (entry is null || entry.Status == TimeClockStatus.Closed || IsStale(entry, nowUtc, policy))
            return new TimeClockStatusResponse(true, "Out", null, null, null, 0, 0, policy.IdleThresholdMinutes);

        var view = Effective(entry, nowUtc, policy);
        var state = nowUtc - entry.LastActivityAtUtc <= TimeSpan.FromMinutes(entry.IdleThresholdMinutes) ? "Active" : "Idle";
        return new TimeClockStatusResponse(true, state, entry.Id, entry.ClockInAtUtc, entry.LastActivityAtUtc, view.ActiveSeconds, view.IdleSeconds, entry.IdleThresholdMinutes);
    }

    private TimeClockStatusResponse Disabled() => new(false, "Out", null, null, null, 0, 0, policy.IdleThresholdMinutes);

    private static XlsxCell Hours(int seconds, bool bold = false) => XlsxCell.Money(Math.Round(seconds / 3600m, 2), bold);

    private static XlsxCell[] Headers(params string[] titles) => titles.Select(title => XlsxCell.Text(title, XlsxStyle.Header)).ToArray();
}
