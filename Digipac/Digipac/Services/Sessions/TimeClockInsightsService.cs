using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Sessions;

/// <summary>
/// Módulo de chequeo de jornada y KPIs por área (1.2.0).
/// - Chequeo completo (detalle por usuario y día, periodos, sesiones y exportación): IT y Administración (TimeClockService.DetailViewers).
/// - KPIs por área (RH y gerencia): IT, Administración y Dirección ven todas las sucursales (o la sucursal de trabajo elegida);
///   Supervisión, solo su sucursal; el encargado de un departamento (cualquier rol), solo a los integrantes de sus departamentos.
/// Todo es de consulta: no cambia nada, así que respeta el modo de solo lectura de Administración y Dirección.
/// Área = departamento asignado al usuario (AUTHUSERS.DepartmentId); sin departamento se agrupa como «Sin departamento».
/// </summary>
public sealed class TimeClockInsightsService(
    AppDbContext db,
    IBusinessClock clock,
    SessionPolicy policy,
    ICurrentUser currentUser,
    IUserScope scope,
    TimeClockService timeClock)
{
    public const string ScopeAll = "All";
    public const string ScopeWarehouse = "Warehouse";
    public const string ScopeDepartments = "Departments";
    public const string NoDepartment = "Sin departamento";

    public static readonly string[] GlobalKpiViewers = [.. AppRoles.Oversight];

    public async Task<TimeClockAccess> AccessAsync(CancellationToken cancellationToken)
    {
        var detail = currentUser.IsInAnyRole(TimeClockService.DetailViewers);
        if (currentUser.IsInAnyRole(GlobalKpiViewers))
            return new TimeClockAccess(detail, true, ScopeAll);
        if (currentUser.IsInRole(AppRoles.Supervisor))
            return new TimeClockAccess(false, true, ScopeWarehouse);

        var managed = await ManagedDepartmentIdsAsync(cancellationToken);
        return managed.Count > 0 ? new TimeClockAccess(false, true, ScopeDepartments) : new TimeClockAccess(false, false, null);
    }

    /// <summary>Mi jornada más lo que puedo ver del módulo (para mostrar u ocultar pestañas).</summary>
    public async Task<TimeClockMeResponse> MeAsync(DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        var me = await timeClock.MeAsync(from, to, cancellationToken);
        return me with { Access = await AccessAsync(cancellationToken) };
    }

    public async Task<TimeClockKpiResponse> KpisAsync(DateTime? from, DateTime? to, int? warehouseId, int? departmentId, CancellationToken cancellationToken)
    {
        var access = await AccessAsync(cancellationToken);
        if (!access.Kpis)
            throw new ForbiddenException("Los KPIs de jornada son para RH, la gerencia de cada área y la supervisión de la sucursal.", "timeclock.kpis_forbidden");

        var end = (to ?? clock.Today).Date;
        var (start, finish) = timeClock.Period(from ?? end.AddDays(-6), end);

        int? warehouse = null;
        IReadOnlyCollection<int>? departmentFilter = null;
        IReadOnlyCollection<int>? managedIds = null;
        string label;
        if (access.KpiScope == ScopeDepartments)
        {
            managedIds = await ManagedDepartmentIdsAsync(cancellationToken);
            if (departmentId is not null && !managedIds.Contains(departmentId.Value))
                throw new ForbiddenException("Solo puedes consultar los departamentos a tu cargo.", "timeclock.foreign_department");
            departmentFilter = departmentId is { } only ? [only] : managedIds;
            label = "Departamentos a tu cargo";
        }
        else
        {
            // Global: la sucursal pedida o la de trabajo; Supervisión: siempre la suya (scope.foreign_warehouse si pide otra).
            warehouse = await scope.ResolveWarehouseAsync(warehouseId, cancellationToken);
            if (departmentId is not null)
                departmentFilter = [departmentId.Value];
            label = access.KpiScope == ScopeWarehouse ? "Tu sucursal" : warehouse is null ? "Todas las sucursales" : "Sucursal seleccionada";
        }

        IReadOnlyCollection<string>? userIds = null;
        if (departmentFilter is not null)
        {
            userIds = await db.AuthUsers.AsNoTracking()
                .Where(user => user.DepartmentId != null && departmentFilter.Contains(user.DepartmentId.Value))
                .Select(user => user.Id).ToListAsync(cancellationToken);
        }

        // Para los encargados de departamento el alcance lo define el departamento, no la sucursal.
        var rows = await timeClock.RowsAsync(start, finish, warehouse, userIds, cancellationToken);
        var options = await DepartmentOptionsAsync(managedIds, warehouse, cancellationToken);
        return Build(start, finish, policy.IdleThresholdMinutes, access.KpiScope!, label, rows, options, clock.TimeZone);
    }

    /// <summary>Sesiones de un usuario (inicio, fin, motivo, renovaciones, IP y navegador): chequeo completo de IT y Administración.</summary>
    public async Task<UserSessionsResponse> SessionsAsync(string userId, DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInAnyRole(TimeClockService.DetailViewers))
            throw new ForbiddenException("El detalle de sesiones es solo para IT y Administración.", "timeclock.detail_forbidden");

        var user = await db.AuthUsers.AsNoTracking().Where(item => item.Id == userId)
            .Select(item => new { item.Id, item.Username, item.Role, item.WarehouseId }).FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.", "users.not_found");

        // Con sucursal de trabajo elegida, solo los usuarios de esa sucursal.
        var warehouse = await scope.ResolveWarehouseAsync(null, cancellationToken);
        if (warehouse is not null && user.WarehouseId != warehouse)
            throw new ForbiddenException("El usuario es de otra sucursal que la seleccionada.", "scope.foreign_warehouse");

        var end = (to ?? clock.Today).Date;
        var (start, finish) = timeClock.Period(from ?? end, end);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(start, DateTimeKind.Unspecified), clock.TimeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(finish.AddDays(1), DateTimeKind.Unspecified), clock.TimeZone);

        var now = clock.UtcNow;
        var sessions = await db.UserSessions.AsNoTracking()
            .Where(item => item.UserId == userId && item.StartedAtUtc >= startUtc && item.StartedAtUtc < endUtc)
            .OrderByDescending(item => item.StartedAtUtc)
            .Take(500)
            .ToListAsync(cancellationToken);

        return new UserSessionsResponse(user.Id, user.Username, user.Role.Trim(), start, finish, sessions
            .Select(item => new UserSessionView(item.Id, item.StartedAtUtc, item.EndedAtUtc, item.EndReason, item.TokenExpiresAtUtc, item.MaxExpiresAtUtc,
                item.RefreshCount, item.IsLive(now), item.IpAddress, item.UserAgent))
            .ToList());
    }

    // ---------------------------------------------------------------- Cálculo (puro, probado por separado)

    public static TimeClockKpiResponse Build(DateTime from, DateTime to, int idleThresholdMinutes, string scopeKind, string label,
        IReadOnlyList<TimeClockDayRow> rows, IReadOnlyList<TimeClockKpiDepartmentOption> departments, TimeZoneInfo zone)
    {
        int? FirstClockIn(IEnumerable<TimeClockDayRow> days)
        {
            var minutes = days.Select(day => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(day.FirstClockInAtUtc, DateTimeKind.Utc), zone).TimeOfDay.TotalMinutes).ToList();
            return minutes.Count == 0 ? null : (int)Math.Round(minutes.Average());
        }

        static int PerDay(int seconds, int days) => days == 0 ? 0 : seconds / days;

        var users = rows.GroupBy(row => row.UserId).Select(group =>
        {
            var first = group.First();
            var active = group.Sum(row => row.ActiveSeconds);
            var idle = group.Sum(row => row.IdleSeconds);
            var days = group.Count();
            return new TimeClockUserKpi(first.UserId, first.Username, first.Role, first.DepartmentName, first.WarehouseName, days, active, idle,
                TimeClockService.Percent(active, idle), PerDay(active, days), FirstClockIn(group), group.Sum(row => row.Activities));
        })
        .OrderByDescending(user => user.ActiveSeconds).ThenBy(user => user.Username, StringComparer.OrdinalIgnoreCase)
        .ToList();

        var areas = rows.GroupBy(row => row.DepartmentId).Select(group =>
        {
            var first = group.First();
            var active = group.Sum(row => row.ActiveSeconds);
            var idle = group.Sum(row => row.IdleSeconds);
            var days = group.Count();
            var warehouseName = first.DepartmentId is { } id ? departments.FirstOrDefault(item => item.Id == id)?.WarehouseName ?? first.WarehouseName : null;
            return new TimeClockAreaKpi(first.DepartmentId, first.DepartmentName ?? NoDepartment, warehouseName, group.Select(row => row.UserId).Distinct().Count(),
                days, active, idle, TimeClockService.Percent(active, idle), PerDay(active, days), FirstClockIn(group));
        })
        .OrderBy(area => area.DepartmentId is null).ThenByDescending(area => area.ActiveSeconds)
        .ToList();

        var daily = new List<TimeClockDailyKpi>();
        for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
        {
            var dayRows = rows.Where(row => row.BusinessDate.Date == day).ToList();
            var active = dayRows.Sum(row => row.ActiveSeconds);
            var idle = dayRows.Sum(row => row.IdleSeconds);
            daily.Add(new TimeClockDailyKpi(day, dayRows.Select(row => row.UserId).Distinct().Count(), active, idle, TimeClockService.Percent(active, idle)));
        }

        var totalActive = rows.Sum(row => row.ActiveSeconds);
        var totalIdle = rows.Sum(row => row.IdleSeconds);
        var summary = new TimeClockKpiSummary(users.Count, rows.Count, totalActive, totalIdle, TimeClockService.Percent(totalActive, totalIdle),
            PerDay(totalActive, rows.Count), FirstClockIn(rows), rows.Sum(row => row.Activities), rows.Count(row => row.Open));

        return new TimeClockKpiResponse(from, to, idleThresholdMinutes, scopeKind, label, summary, areas, users, daily, departments);
    }

    // ---------------------------------------------------------------- Internos

    private async Task<List<int>> ManagedDepartmentIdsAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (userId is null)
            return [];

        return await db.Departments.AsNoTracking()
            .Where(item => item.IsActive && item.ManagerUserId == userId)
            .Select(item => item.Id).ToListAsync(cancellationToken);
    }

    private async Task<List<TimeClockKpiDepartmentOption>> DepartmentOptionsAsync(IReadOnlyCollection<int>? onlyIds, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.Departments.AsNoTracking().Where(item => item.IsActive);
        if (onlyIds is not null)
            query = query.Where(item => onlyIds.Contains(item.Id));
        if (warehouseId is not null)
            query = query.Where(item => item.WarehouseId == warehouseId);

        var departments = await query.OrderBy(item => item.Name).Select(item => new { item.Id, item.Name, item.WarehouseId }).ToListAsync(cancellationToken);
        var warehouseIds = departments.Select(item => item.WarehouseId).Distinct().ToList();
        var names = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        return departments.Select(item => new TimeClockKpiDepartmentOption(item.Id, item.Name, names.GetValueOrDefault(item.WarehouseId))).ToList();
    }
}
