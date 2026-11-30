using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Sessions;
using Digipac.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

/// <summary>Sesión (renovación silenciosa, límite de jornada, cierre limpio) y reloj checador (activo vs inactivo). Script 021.</summary>
public sealed class TimeClockTests : IDisposable
{
    private static readonly DateTime T0 = TestHarness.NowUtc; // 12:00 en Mérida

    private readonly TestHarness _harness = new(AppRoles.Sales, "vend-1");
    private readonly SessionPolicy _policy = SessionPolicy.Default; // token 60 min, jornada 10 h, umbral 5 min, auto-salida 120 min
    private readonly TimeClockService _clock;
    private readonly UserSessionService _sessions;

    public TimeClockTests()
    {
        _clock = NewClock(_policy);
        _sessions = NewSessions(_policy, _clock);
    }

    public void Dispose() => _harness.Dispose();

    // ---------------------------------------------------------------- Clasificación activo / inactivo

    [Fact]
    public async Task Gaps_up_to_the_threshold_are_active_and_longer_gaps_are_idle_in_full()
    {
        var login = await LoginAsync("vend-1", warehouseId: 1);
        var entry = await OpenEntryAsync("vend-1");
        Assert.Equal(1, entry.WarehouseId);
        Assert.Equal(T0, entry.ClockInAtUtc);
        Assert.Equal(new DateTime(2026, 11, 8), entry.BusinessDate);

        _harness.Time.Advance(TimeSpan.FromMinutes(3));
        await _clock.HeartbeatAsync(0, TestHarness.Ct);                 // 3 min → activo
        _harness.Time.Advance(TimeSpan.FromMinutes(17));
        var idle = await _clock.HeartbeatAsync(0, TestHarness.Ct);      // 17 min sin actividad → inactivo completo
        Assert.Equal("Active", idle.State);
        Assert.Equal(180, idle.ActiveSeconds);
        Assert.Equal(17 * 60, idle.IdleSeconds);

        _harness.Time.Advance(TimeSpan.FromMinutes(2));
        await _sessions.EndAsync(Principal(login), null, TestHarness.Ct); // «Salir»: el último tramo (2 min) es activo

        entry = await _harness.Db.TimeClockEntries.SingleAsync(TestHarness.Ct);
        Assert.Equal(TimeClockStatus.Closed, entry.Status);
        Assert.Equal(TimeClockCloseReasons.Logout, entry.CloseReason);
        Assert.Equal(T0.AddMinutes(22), entry.ClockOutAtUtc);
        Assert.Equal(300, entry.ActiveSeconds);
        Assert.Equal(17 * 60, entry.IdleSeconds);
    }

    [Fact]
    public async Task Heartbeats_without_activity_add_no_time_and_report_the_user_as_idle()
    {
        await LoginAsync("vend-1");
        _harness.Time.Advance(TimeSpan.FromMinutes(1));
        var first = await _clock.HeartbeatAsync(null, TestHarness.Ct);
        Assert.Equal("Active", first.State);
        Assert.Equal(60, first.ActiveSeconds); // provisional: el tramo en curso aún cabe en el umbral

        _harness.Time.Advance(TimeSpan.FromSeconds(5));
        await _clock.HeartbeatAsync(null, TestHarness.Ct); // demasiado seguido: no se escribe
        Assert.Equal(1, (await OpenEntryAsync("vend-1")).HeartbeatCount);

        _harness.Time.Advance(TimeSpan.FromMinutes(9));
        var later = await _clock.HeartbeatAsync(null, TestHarness.Ct);
        Assert.Equal("Idle", later.State);
        Assert.Equal(0, later.ActiveSeconds);
        Assert.Equal(605, later.IdleSeconds); // 10 min 5 s sin actividad: inactivo completo

        var stored = await OpenEntryAsync("vend-1");
        Assert.Equal(0, stored.ActiveSeconds + stored.IdleSeconds); // nada consolidado sin actividad nueva
        Assert.Equal(T0, stored.LastActivityAtUtc);
    }

    [Fact]
    public async Task Reported_activity_lag_is_clamped_to_two_and_a_half_heartbeats()
    {
        await LoginAsync("vend-1");
        _harness.Time.Advance(TimeSpan.FromMinutes(30));
        await _clock.HeartbeatAsync(3600, TestHarness.Ct); // «hace una hora»: se acota a 150 s atrás

        var entry = await OpenEntryAsync("vend-1");
        Assert.Equal(T0.AddMinutes(30).AddSeconds(-150), entry.LastActivityAtUtc);
        Assert.Equal(30 * 60 - 150, entry.IdleSeconds);
    }

    [Fact]
    public async Task Long_inactivity_closes_the_period_at_the_last_activity_and_only_new_activity_reopens()
    {
        await LoginAsync("vend-1");
        _harness.Time.Advance(TimeSpan.FromMinutes(4));
        await _clock.HeartbeatAsync(0, TestHarness.Ct);

        _harness.Time.Advance(TimeSpan.FromHours(3));
        var quiet = await _clock.HeartbeatAsync(null, TestHarness.Ct);
        Assert.Equal("Out", quiet.State);
        var closed = await _harness.Db.TimeClockEntries.SingleAsync(TestHarness.Ct);
        Assert.Equal(TimeClockCloseReasons.Inactivity, closed.CloseReason);
        Assert.Equal(T0.AddMinutes(4), closed.ClockOutAtUtc);
        Assert.Equal(240, closed.ActiveSeconds);
        Assert.Equal(0, closed.IdleSeconds);

        var back = await _clock.HeartbeatAsync(10, TestHarness.Ct);
        Assert.Equal("Active", back.State);
        var entries = await _harness.Db.TimeClockEntries.OrderBy(item => item.Id).ToListAsync(TestHarness.Ct);
        Assert.Equal(2, entries.Count);
        Assert.Equal(TimeClockStatus.Open, entries[1].Status);
        Assert.Equal(T0.AddMinutes(4).AddHours(3).AddSeconds(-10), entries[1].ClockInAtUtc);
    }

    [Fact]
    public async Task Activity_on_the_next_business_day_closes_yesterday_and_opens_a_new_period()
    {
        await LoginAsync("vend-1");
        _harness.Time.Advance(TimeSpan.FromHours(11).Add(TimeSpan.FromMinutes(55))); // 23:55 en Mérida
        await _clock.HeartbeatAsync(0, TestHarness.Ct);  // 11 h 55 min sin actividad → ya se había vencido
        _harness.Time.Advance(TimeSpan.FromMinutes(4));
        await _clock.HeartbeatAsync(0, TestHarness.Ct);  // 23:59
        _harness.Time.Advance(TimeSpan.FromMinutes(3));
        await _clock.HeartbeatAsync(0, TestHarness.Ct);  // 00:02 del día siguiente

        var entries = await _harness.Db.TimeClockEntries.OrderBy(item => item.Id).ToListAsync(TestHarness.Ct);
        Assert.Equal(3, entries.Count);
        Assert.Equal(TimeClockCloseReasons.Inactivity, entries[0].CloseReason);
        Assert.Equal(TimeClockCloseReasons.DayChange, entries[1].CloseReason);
        Assert.Equal(240, entries[1].ActiveSeconds);
        Assert.Equal(new DateTime(2026, 11, 9), entries[2].BusinessDate);
        Assert.Equal(TimeClockStatus.Open, entries[2].Status);
    }

    [Fact]
    public async Task Several_sessions_share_one_period_and_only_the_last_logout_clocks_out()
    {
        var laptop = await LoginAsync("vend-1");
        _harness.Time.Advance(TimeSpan.FromMinutes(2));
        var tablet = await LoginAsync("vend-1");
        Assert.Single(await _harness.Db.TimeClockEntries.ToListAsync(TestHarness.Ct));

        await _sessions.EndAsync(Principal(laptop), null, TestHarness.Ct);
        Assert.Equal(TimeClockStatus.Open, (await _harness.Db.TimeClockEntries.SingleAsync(TestHarness.Ct)).Status);

        _harness.Time.Advance(TimeSpan.FromMinutes(1));
        await _sessions.EndAsync(Principal(tablet), null, TestHarness.Ct);
        var entry = await _harness.Db.TimeClockEntries.SingleAsync(TestHarness.Ct);
        Assert.Equal(TimeClockStatus.Closed, entry.Status);
        Assert.Equal(180, entry.ActiveSeconds);
    }

    [Fact]
    public async Task Idle_timeout_logout_clocks_out_at_the_last_activity()
    {
        var login = await LoginAsync("vend-1");
        _harness.Time.Advance(TimeSpan.FromMinutes(2));
        await _clock.HeartbeatAsync(0, TestHarness.Ct);
        _harness.Time.Advance(TimeSpan.FromMinutes(58));
        await _sessions.EndAsync(Principal(login), UserSessionEndReasons.Idle, TestHarness.Ct);

        var entry = await _harness.Db.TimeClockEntries.SingleAsync(TestHarness.Ct);
        Assert.Equal(TimeClockCloseReasons.Inactivity, entry.CloseReason);
        Assert.Equal(T0.AddMinutes(2), entry.ClockOutAtUtc);
        Assert.Equal((120, 0), (entry.ActiveSeconds, entry.IdleSeconds));
        Assert.Equal(UserSessionEndReasons.Idle, (await _harness.Db.UserSessions.SingleAsync(TestHarness.Ct)).EndReason);
    }

    [Fact]
    public async Task Disabled_time_clock_records_nothing()
    {
        var policy = SessionPolicy.Default with { TimeClockEnabled = false };
        var clock = NewClock(policy);
        await NewSessions(policy, clock).StartAsync(await UserAsync("vend-1"), TestHarness.Ct);
        var status = await clock.HeartbeatAsync(0, TestHarness.Ct);

        Assert.False(status.Enabled);
        Assert.Empty(await _harness.Db.TimeClockEntries.ToListAsync(TestHarness.Ct));
    }

    // ---------------------------------------------------------------- Sesión

    [Fact]
    public async Task Login_issues_a_one_hour_token_inside_a_ten_hour_session_with_the_client_policy()
    {
        var login = await LoginAsync("vend-1");

        Assert.Equal(T0.AddMinutes(60), login.ExpiresAtUtc);
        Assert.NotNull(login.Session);
        Assert.Equal(T0.AddHours(10), login.Session!.SessionExpiresAtUtc);
        Assert.Equal((60, 5, 10), (login.Session.AccessTokenMinutes, login.Session.WarningMinutes, login.Session.MaxSessionHours));
        Assert.Equal((true, 60, 5), (login.TimeClock!.Enabled, login.TimeClock.HeartbeatSeconds, login.TimeClock.IdleThresholdMinutes));

        var token = new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken);
        var sid = Guid.Parse(token.Claims.Single(claim => claim.Type == UserSessionService.SessionClaim).Value);
        var session = await _harness.Db.UserSessions.SingleAsync(TestHarness.Ct);
        Assert.Equal(session.Id, sid);
        Assert.Equal(login.ExpiresAtUtc, token.ValidTo);
    }

    [Fact]
    public async Task Refresh_extends_the_token_but_never_past_the_session_limit()
    {
        var login = await LoginAsync("vend-1");
        _harness.Time.Advance(TimeSpan.FromMinutes(40));
        var renewed = await _sessions.RefreshAsync(Principal(login), TestHarness.Ct);
        Assert.Equal(T0.AddMinutes(100), renewed.ExpiresAtUtc);
        Assert.Equal(1, (await _harness.Db.UserSessions.SingleAsync(TestHarness.Ct)).RefreshCount);

        _harness.Time.Advance(TimeSpan.FromHours(9).Add(TimeSpan.FromMinutes(-20))); // 9 h 20 min desde el inicio
        var capped = await _sessions.RefreshAsync(Principal(renewed), TestHarness.Ct);
        Assert.Equal(T0.AddHours(10), capped.ExpiresAtUtc);

        _harness.Time.Advance(TimeSpan.FromMinutes(40)); // 30 s antes del límite
        _harness.Time.Advance(TimeSpan.FromSeconds(-30));
        var limit = await Assert.ThrowsAsync<UnauthorizedAppException>(() => _sessions.RefreshAsync(Principal(capped), TestHarness.Ct));
        Assert.Equal("auth.session_limit", limit.ErrorCode);
    }

    [Fact]
    public async Task A_logged_out_or_legacy_token_cannot_be_renewed()
    {
        var login = await LoginAsync("vend-1");
        await _sessions.EndAsync(Principal(login), null, TestHarness.Ct);

        var ended = await Assert.ThrowsAsync<UnauthorizedAppException>(() => _sessions.RefreshAsync(Principal(login), TestHarness.Ct));
        Assert.Equal("auth.session_ended", ended.ErrorCode);

        var legacy = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "vend-1")], "test"));
        var noSession = await Assert.ThrowsAsync<UnauthorizedAppException>(() => _sessions.RefreshAsync(legacy, TestHarness.Ct));
        Assert.Equal("auth.session_ended", noSession.ErrorCode);
    }

    [Fact]
    public async Task Refresh_rejects_another_users_session_and_deactivated_accounts()
    {
        var login = await LoginAsync("vend-1");
        var sid = new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken).Claims.Single(claim => claim.Type == UserSessionService.SessionClaim).Value;
        var stolen = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "otro"), new Claim(UserSessionService.SessionClaim, sid)], "test"));
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => _sessions.RefreshAsync(stolen, TestHarness.Ct));

        var user = await _harness.Db.AuthUsers.SingleAsync(item => item.Id == "vend-1", TestHarness.Ct);
        user.IsActive = false;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => _sessions.RefreshAsync(Principal(login), TestHarness.Ct));
    }

    [Theory]
    [InlineData("1", "0", "0", "0", "10", "0", 5, 1, 1, 1, 30, 1)]
    [InlineData("999", "99", "99", "999", "9999", "9999", 240, 16, 30, 60, 300, 720)]
    [InlineData(null, null, null, null, null, null, 60, 10, 5, 5, 60, 120)]
    public void Policy_values_are_clamped_to_safe_ranges(string? access, string? hours, string? warning, string? idle, string? heartbeat,
        string? autoClose, int expAccess, int expHours, int expWarning, int expIdle, int expHeartbeat, int expAutoClose)
    {
        var values = new Dictionary<string, string?>
        {
            ["Auth:Session:AccessTokenMinutes"] = access,
            ["Auth:Session:MaxSessionHours"] = hours,
            ["Auth:Session:WarningMinutes"] = warning,
            ["TimeClock:IdleThresholdMinutes"] = idle,
            ["TimeClock:HeartbeatSeconds"] = heartbeat,
            ["TimeClock:AutoClockOutMinutes"] = autoClose,
        };
        var policy = SessionPolicy.From(new ConfigurationBuilder().AddInMemoryCollection(values.Where(pair => pair.Value is not null)).Build());

        Assert.Equal((expAccess, expHours, expWarning, expIdle, expHeartbeat, expAutoClose),
            (policy.AccessTokenMinutes, policy.MaxSessionHours, policy.WarningMinutes, policy.IdleThresholdMinutes, policy.HeartbeatSeconds, policy.AutoClockOutMinutes));
    }

    // ---------------------------------------------------------------- Reporte

    [Fact]
    public async Task Report_groups_by_user_and_day_filters_by_branch_and_includes_the_running_tail()
    {
        await _harness.EnsureWarehouseAsync(1);
        await _harness.EnsureWarehouseAsync(2);
        var a = await LoginAsync("vend-1", warehouseId: 1);
        _harness.Time.Advance(TimeSpan.FromMinutes(4));
        await _clock.HeartbeatAsync(0, TestHarness.Ct);
        _harness.Time.Advance(TimeSpan.FromMinutes(10));
        await _clock.HeartbeatAsync(0, TestHarness.Ct);
        await _sessions.EndAsync(Principal(a), null, TestHarness.Ct);  // vend-1: 4 min activo, 10 min inactivo

        await LoginAsync("alm-2", warehouseId: 2);
        _harness.ActAs(AppRoles.Warehouse, "alm-2");
        _harness.Time.Advance(TimeSpan.FromMinutes(3));                 // alm-2: abierto, 3 min en curso

        var all = await _clock.ReportAsync(null, null, warehouseId: null, userId: null, TestHarness.Ct);
        Assert.Equal(2, all.Summary.Users);
        Assert.Equal(1, all.Summary.OpenNow);
        var seller = all.Rows.Single(row => row.UserId == "vend-1");
        Assert.Equal((240, 600, 840), (seller.ActiveSeconds, seller.IdleSeconds, seller.TotalSeconds));
        Assert.Equal(28.6m, seller.ActivePercent);
        Assert.Equal("Almacén 1", seller.WarehouseName);
        Assert.False(seller.Open);
        var warehouse = all.Rows.Single(row => row.UserId == "alm-2");
        Assert.True(warehouse.Open);
        Assert.Null(warehouse.LastClockOutAtUtc);
        Assert.Equal(180, warehouse.ActiveSeconds);

        var branch2 = await _clock.ReportAsync(null, null, warehouseId: 2, userId: null, TestHarness.Ct);
        Assert.Equal(["alm-2"], branch2.Rows.Select(row => row.UserId));

        var invalid = await Assert.ThrowsAsync<BadRequestException>(() => _clock.ReportAsync(T0.Date, T0.Date.AddDays(-1), null, null, TestHarness.Ct));
        Assert.Equal("timeclock.invalid_range", invalid.ErrorCode);
        var tooLong = await Assert.ThrowsAsync<BadRequestException>(() => _clock.ReportAsync(T0.Date.AddDays(-100), T0.Date, null, null, TestHarness.Ct));
        Assert.Equal("timeclock.range_too_long", tooLong.ErrorCode);

        var xlsx = TimeClockService.ToXlsx(all, _harness.Clock.TimeZone);
        Assert.True(xlsx.Length > 500);
    }

    [Fact]
    public async Task Me_returns_only_the_callers_own_days()
    {
        await LoginAsync("vend-1");
        await LoginAsync("otro");
        _harness.ActAs(AppRoles.Sales, "vend-1");

        var me = await _clock.MeAsync(null, null, TestHarness.Ct);
        Assert.Equal(["vend-1"], me.Days.Select(day => day.UserId));
        Assert.Equal("Active", me.Current.State);
    }

    [Fact]
    public void Stale_open_entries_are_shown_closed_at_their_last_activity()
    {
        var entry = new TimeClockEntry
        {
            UserId = "x", ClockInAtUtc = T0, LastActivityAtUtc = T0.AddMinutes(30), LastSeenAtUtc = T0.AddHours(5), ActiveSeconds = 1_800,
            IdleThresholdMinutes = 5, Status = TimeClockStatus.Open,
        };

        var view = TimeClockService.Effective(entry, T0.AddHours(5), _policy);
        Assert.Equal(nameof(TimeClockStatus.Closed), view.Status);
        Assert.Equal(TimeClockCloseReasons.Inactivity, view.CloseReason);
        Assert.Equal(T0.AddMinutes(30), view.ClockOutAtUtc);
        Assert.Equal((1_800, 0), (view.ActiveSeconds, view.IdleSeconds));
    }

    // ---------------------------------------------------------------- Apoyo

    private TimeClockService NewClock(SessionPolicy policy) =>
        new(_harness.Db, _harness.Clock, policy, _harness.User, NullLogger<TimeClockService>.Instance);

    private UserSessionService NewSessions(SessionPolicy policy, TimeClockService clock)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:Jwt:Issuer"] = "tests",
            ["Auth:Jwt:Audience"] = "tests",
            ["Auth:Jwt:SigningKey"] = "clave-de-pruebas-de-al-menos-32-bytes-0123456789",
        }).Build();
        return new UserSessionService(_harness.Db, _harness.Clock, policy, clock, configuration, NullLogger<UserSessionService>.Instance);
    }

    private async Task<AuthUser> UserAsync(string id, int? warehouseId = null)
    {
        var user = await _harness.Db.AuthUsers.FirstOrDefaultAsync(item => item.Id == id, TestHarness.Ct);
        if (user is not null)
            return user;

        user = new AuthUser { Id = id, Username = $"{id}@digipac.test", PasswordHash = "x", Role = AppRoles.Sales, WarehouseId = warehouseId, IsActive = true };
        _harness.Db.AuthUsers.Add(user);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return user;
    }

    private async Task<Digipac.DTOs.LoginResponse> LoginAsync(string userId, int? warehouseId = null)
    {
        var response = await _sessions.StartAsync(await UserAsync(userId, warehouseId), TestHarness.Ct);
        _harness.ActAs(AppRoles.Sales, userId);
        return response;
    }

    private async Task<TimeClockEntry> OpenEntryAsync(string userId) =>
        await _harness.Db.TimeClockEntries.AsNoTracking().SingleAsync(item => item.UserId == userId && item.Status == TimeClockStatus.Open, TestHarness.Ct);

    private static ClaimsPrincipal Principal(Digipac.DTOs.LoginResponse login)
    {
        var token = new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken);
        var claims = token.Claims.Select(claim => claim.Type == JwtRegisteredClaimNames.Sub ? new Claim(ClaimTypes.NameIdentifier, claim.Value) : claim);
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }
}
