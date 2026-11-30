using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Sessions;
using Digipac.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

/// <summary>
/// Chequeo de jornada y KPIs por área (1.2.0, script 022): quién ve qué, alcance por sucursal o departamento,
/// agregados por área/persona/día y acumulado del día del contador de la barra superior.
/// </summary>
public sealed class TimeClockInsightsTests : IDisposable
{
    private static readonly DateTime T0 = TestHarness.NowUtc; // 12:00 en Mérida, 08/11/2026
    private static readonly DateTime Today = new(2026, 11, 8);

    private readonly TestHarness _harness = new(AppRoles.IT, "it-1");
    private readonly SessionPolicy _policy = SessionPolicy.Default;

    public void Dispose() => _harness.Dispose();

    // ---------------------------------------------------------------- Acceso

    [Theory]
    [InlineData(AppRoles.IT, true, true, TimeClockInsightsService.ScopeAll)]
    [InlineData(AppRoles.Administrator, true, true, TimeClockInsightsService.ScopeAll)]
    [InlineData(AppRoles.Direction, false, true, TimeClockInsightsService.ScopeAll)]
    [InlineData(AppRoles.Supervisor, false, true, TimeClockInsightsService.ScopeWarehouse)]
    [InlineData(AppRoles.Sales, false, false, null)]
    [InlineData(AppRoles.Accounting, false, false, null)]
    public async Task Full_check_is_only_for_IT_and_Administration_and_KPIs_follow_the_role(string role, bool detail, bool kpis, string? scope)
    {
        _harness.ActAs(role, "someone");
        var access = await Insights().AccessAsync(TestHarness.Ct);
        Assert.Equal(new TimeClockAccess(detail, kpis, scope), access);
        Assert.Equal(detail, TimeClockService.DetailViewers.Contains(role));
        Assert.Equal(detail, AppPolicies.Roles[AppPolicies.TimeClockReports].Contains(role));
    }

    [Fact]
    public async Task A_department_manager_of_any_role_sees_the_KPIs_of_their_areas_only()
    {
        await SeedAsync();
        _harness.ActAs(AppRoles.Sales, "jefe-rec");

        var access = await Insights().AccessAsync(TestHarness.Ct);
        Assert.Equal(new TimeClockAccess(false, true, TimeClockInsightsService.ScopeDepartments), access);

        var kpis = await Insights().KpisAsync(Today, Today, warehouseId: null, departmentId: null, TestHarness.Ct);
        Assert.Equal(TimeClockInsightsService.ScopeDepartments, kpis.Scope);
        Assert.Equal(["rec-1", "rec-2"], kpis.Users.Select(user => user.UserId).Order().ToArray()); // nunca alm-1 ni sin-1
        Assert.All(kpis.Users, user => Assert.Equal("Recepción", user.DepartmentName));
        Assert.Equal([10], kpis.Departments.Select(item => item.Id).ToArray());

        var foreign = await Assert.ThrowsAsync<ForbiddenException>(() => Insights().KpisAsync(Today, Today, null, departmentId: 20, TestHarness.Ct));
        Assert.Equal("timeclock.foreign_department", foreign.ErrorCode);
    }

    [Fact]
    public async Task Users_without_KPI_access_and_non_detail_roles_get_403()
    {
        await SeedAsync();
        _harness.ActAs(AppRoles.Sales, "rec-1");
        var kpis = await Assert.ThrowsAsync<ForbiddenException>(() => Insights().KpisAsync(null, null, null, null, TestHarness.Ct));
        Assert.Equal("timeclock.kpis_forbidden", kpis.ErrorCode);

        _harness.ActAs(AppRoles.Direction, "dir-1");
        var sessions = await Assert.ThrowsAsync<ForbiddenException>(() => Insights().SessionsAsync("rec-1", null, null, TestHarness.Ct));
        Assert.Equal("timeclock.detail_forbidden", sessions.ErrorCode);
    }

    // ---------------------------------------------------------------- Alcance y agregados

    [Fact]
    public async Task Global_KPIs_group_by_area_person_and_day_and_supervision_is_limited_to_its_branch()
    {
        await SeedAsync();
        _harness.ActAs(AppRoles.Direction, "dir-1");

        var all = await Insights().KpisAsync(Today.AddDays(-1), Today, null, null, TestHarness.Ct);
        Assert.Equal("Todas las sucursales", all.ScopeLabel);
        Assert.Equal(4, all.Summary.Users);
        Assert.Equal(["Recepción", "Almacén", TimeClockInsightsService.NoDepartment], all.Areas.Select(area => area.Name).ToArray());
        var reception = all.Areas[0];
        Assert.Equal((2, 2, 7_200, 1_800), (reception.Users, reception.Days, reception.ActiveSeconds, reception.IdleSeconds));
        Assert.Equal(80m, reception.ActivePercent);
        Assert.Equal(3_600, reception.AverageActivePerDaySeconds);
        Assert.Equal(8 * 60 + 30, reception.AverageFirstClockInMinutes); // 08:00 y 09:00 hora de Mérida
        Assert.Equal(2, all.Daily.Count);
        Assert.Equal(0, all.Daily[0].Users);
        Assert.Equal(4, all.Daily[1].Users);
        Assert.Equal(all.Users.Sum(user => user.Activities), all.Summary.Activities);

        var byDepartment = await Insights().KpisAsync(Today, Today, null, departmentId: 20, TestHarness.Ct);
        Assert.Equal(["alm-1"], byDepartment.Users.Select(user => user.UserId).ToArray());

        _harness.ActAs(AppRoles.Supervisor, "sup-2");
        _harness.Scope.Set(new WarehouseScope(false, 2));
        var branch = await Insights().KpisAsync(Today, Today, null, null, TestHarness.Ct);
        Assert.Equal(TimeClockInsightsService.ScopeWarehouse, branch.Scope);
        Assert.Equal(["alm-1"], branch.Users.Select(user => user.UserId).ToArray());
    }

    [Fact]
    public async Task The_detail_report_adds_activities_and_department_and_sessions_are_listed_for_IT_and_Administration()
    {
        await SeedAsync();
        _harness.Db.UserSessions.Add(new UserSession
        {
            Id = Guid.NewGuid(), UserId = "rec-1", StartedAtUtc = T0.AddHours(-4), TokenExpiresAtUtc = T0.AddHours(-3), MaxExpiresAtUtc = T0.AddHours(6),
            LastRefreshAtUtc = T0.AddHours(-4), RefreshCount = 2, EndedAtUtc = T0.AddHours(-3), EndReason = UserSessionEndReasons.Logout, IpAddress = "10.0.0.8",
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        _harness.ActAs(AppRoles.Administrator, "adm-1");
        var report = await Clock().ReportAsync(Today, Today, null, "rec-1", TestHarness.Ct);
        var row = Assert.Single(report.Rows);
        Assert.Equal(("Recepción", 12), (row.DepartmentName, row.Activities));
        Assert.Equal(("Recepción", 12), (report.ByUser[0].DepartmentName, report.ByUser[0].Activities));

        var sessions = await Insights().SessionsAsync("rec-1", Today, Today, TestHarness.Ct);
        var session = Assert.Single(sessions.Sessions);
        Assert.Equal((2, "Logout", false, "10.0.0.8"), (session.RefreshCount, session.EndReason, session.Live, session.IpAddress));

        await Assert.ThrowsAsync<NotFoundException>(() => Insights().SessionsAsync("nadie", null, null, TestHarness.Ct));
    }

    // ---------------------------------------------------------------- Contador de la barra superior

    [Fact]
    public async Task The_top_bar_counter_adds_today_closed_periods_to_the_current_one()
    {
        await SeedAsync();
        _harness.ActAs(AppRoles.Sales, "rec-1");
        // Periodo abierto con última actividad hace 3 min (dentro del umbral de 5): ese tramo cuenta como activo.
        _harness.Db.TimeClockEntries.Add(Entry("rec-1", 1, T0.AddMinutes(-3), active: 300, idle: 0, open: true));
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var status = await Clock().CurrentAsync(TestHarness.Ct);
        Assert.Equal("Active", status.State);
        Assert.Equal((300 + 180, 0), (status.ActiveSeconds, status.IdleSeconds));
        Assert.Equal(3_600 + 480, status.TodayActiveSeconds);           // + periodo cerrado de la mañana
        Assert.Equal(900, status.TodayIdleSeconds);
    }

    // ---------------------------------------------------------------- Apoyo

    private TimeClockService Clock() => new(_harness.Db, _harness.Clock, _policy, _harness.User, NullLogger<TimeClockService>.Instance);

    private TimeClockInsightsService Insights() => new(_harness.Db, _harness.Clock, _policy, _harness.User, _harness.Scope, Clock());

    /// <summary>
    /// Sucursal 1: Recepción (10, encargado jefe-rec) con rec-1 y rec-2; sin-1 sin departamento.
    /// Sucursal 2: Almacén (20, encargado jefe-alm) con alm-1. Una jornada hoy por persona.
    /// </summary>
    private async Task SeedAsync()
    {
        await _harness.EnsureWarehouseAsync(1);
        await _harness.EnsureWarehouseAsync(2);
        _harness.Db.Departments.AddRange(
            new Department { Id = 10, Code = "REC", Name = "Recepción", WarehouseId = 1, ManagerUserId = "jefe-rec", IsActive = true },
            new Department { Id = 20, Code = "ALM", Name = "Almacén", WarehouseId = 2, ManagerUserId = "jefe-alm", IsActive = true });
        foreach (var (id, warehouse, department) in new[] { ("rec-1", 1, (int?)10), ("rec-2", 1, 10), ("sin-1", 1, null), ("alm-1", 2, 20), ("jefe-rec", 1, null) })
        {
            _harness.Db.AuthUsers.Add(new AuthUser
            {
                Id = id, Username = $"{id}@digipac.test", PasswordHash = "x", Role = AppRoles.Sales, WarehouseId = warehouse, DepartmentId = department, IsActive = true,
            });
        }

        // Mérida = UTC-6: 14:00 UTC = 08:00 local.
        _harness.Db.TimeClockEntries.AddRange(
            Entry("rec-1", 1, new DateTime(2026, 11, 8, 14, 0, 0, DateTimeKind.Utc), active: 3_600, idle: 900, open: false),
            Entry("rec-2", 1, new DateTime(2026, 11, 8, 15, 0, 0, DateTimeKind.Utc), active: 3_600, idle: 900, open: false),
            Entry("sin-1", 1, new DateTime(2026, 11, 8, 15, 0, 0, DateTimeKind.Utc), active: 1_800, idle: 0, open: false),
            Entry("alm-1", 2, new DateTime(2026, 11, 8, 13, 0, 0, DateTimeKind.Utc), active: 5_400, idle: 600, open: false));
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
    }

    private static TimeClockEntry Entry(string userId, int warehouseId, DateTime clockIn, int active, int idle, bool open) => new()
    {
        UserId = userId,
        WarehouseId = warehouseId,
        BusinessDate = Today,
        ClockInAtUtc = clockIn,
        ClockOutAtUtc = open ? null : clockIn.AddSeconds(active + idle),
        LastActivityAtUtc = open ? clockIn : clockIn.AddSeconds(active + idle),
        LastSeenAtUtc = open ? clockIn : clockIn.AddSeconds(active + idle),
        ActiveSeconds = active,
        IdleSeconds = idle,
        IdleThresholdMinutes = 5,
        ActivityCount = 12,
        Status = open ? TimeClockStatus.Open : TimeClockStatus.Closed,
        CloseReason = open ? null : TimeClockCloseReasons.Logout,
    };
}
