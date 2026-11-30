using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

/// <summary>Política que el cliente necesita para renovar en silencio y avisar antes del vencimiento.</summary>
public sealed record SessionPolicyResponse(int AccessTokenMinutes, int WarningMinutes, int MaxSessionHours, DateTime SessionExpiresAtUtc);

public sealed record TimeClockClientPolicy(bool Enabled, int HeartbeatSeconds, int IdleThresholdMinutes);

public sealed class LogoutRequest
{
    /// <summary>Logout (por omisión), Idle o Limit.</summary>
    [MaxLength(20)]
    public string? Reason { get; init; }
}

public sealed class TimeClockHeartbeatRequest
{
    /// <summary>Segundos desde la última actividad real con la pestaña visible; NULL si no hubo actividad desde el latido anterior.</summary>
    [Range(0, 3600)]
    public int? SecondsSinceActivity { get; init; }
}

/// <summary>Active = con actividad dentro del umbral; Idle = periodo abierto sin actividad reciente; Out = sin entrada abierta.</summary>
public sealed record TimeClockStatusResponse(
    bool Enabled,
    string State,
    long? EntryId,
    DateTime? ClockInAtUtc,
    DateTime? LastActivityAtUtc,
    int ActiveSeconds,
    int IdleSeconds,
    int IdleThresholdMinutes,
    int TodayActiveSeconds = 0,
    int TodayIdleSeconds = 0);

public sealed record TimeClockEntryView(
    long Id,
    DateTime ClockInAtUtc,
    DateTime? ClockOutAtUtc,
    DateTime LastActivityAtUtc,
    int ActiveSeconds,
    int IdleSeconds,
    string Status,
    string? CloseReason);

public sealed record TimeClockDayRow(
    string UserId,
    string Username,
    string Role,
    int? WarehouseId,
    string? WarehouseName,
    DateTime BusinessDate,
    DateTime FirstClockInAtUtc,
    DateTime? LastClockOutAtUtc,
    bool Open,
    int Entries,
    int ActiveSeconds,
    int IdleSeconds,
    int TotalSeconds,
    decimal ActivePercent,
    IReadOnlyList<TimeClockEntryView> Detail,
    int Activities,
    int? DepartmentId,
    string? DepartmentName);

public sealed record TimeClockUserTotal(
    string UserId,
    string Username,
    string Role,
    string? WarehouseName,
    int Days,
    int ActiveSeconds,
    int IdleSeconds,
    int TotalSeconds,
    decimal ActivePercent,
    int Activities,
    string? DepartmentName);

public sealed record TimeClockSummary(int Users, int Days, int ActiveSeconds, int IdleSeconds, int TotalSeconds, decimal ActivePercent, int OpenNow);

public sealed record TimeClockReportResponse(
    DateTime From,
    DateTime To,
    int IdleThresholdMinutes,
    int AutoClockOutMinutes,
    TimeClockSummary Summary,
    IReadOnlyList<TimeClockUserTotal> ByUser,
    IReadOnlyList<TimeClockDayRow> Rows);

/// <summary>Qué partes del módulo ve el usuario. KpiScope: All (todas las sucursales), Warehouse (su sucursal), Departments (sus áreas).</summary>
public sealed record TimeClockAccess(bool Detail, bool Kpis, string? KpiScope);

public sealed record TimeClockMeResponse(TimeClockStatusResponse Current, IReadOnlyList<TimeClockDayRow> Days, TimeClockAccess? Access);

// ---------------------------------------------------------------- KPIs por área (RH y gerencia)

public sealed record TimeClockKpiSummary(
    int Users,
    int Days,
    int ActiveSeconds,
    int IdleSeconds,
    decimal ActivePercent,
    int AverageActivePerDaySeconds,
    int? AverageFirstClockInMinutes,
    int Activities,
    int OpenNow);

/// <summary>Área = departamento del usuario (DepartmentId NULL = sin departamento).</summary>
public sealed record TimeClockAreaKpi(
    int? DepartmentId,
    string Name,
    string? WarehouseName,
    int Users,
    int Days,
    int ActiveSeconds,
    int IdleSeconds,
    decimal ActivePercent,
    int AverageActivePerDaySeconds,
    int? AverageFirstClockInMinutes);

public sealed record TimeClockUserKpi(
    string UserId,
    string Username,
    string Role,
    string? DepartmentName,
    string? WarehouseName,
    int Days,
    int ActiveSeconds,
    int IdleSeconds,
    decimal ActivePercent,
    int AverageActivePerDaySeconds,
    int? AverageFirstClockInMinutes,
    int Activities);

public sealed record TimeClockDailyKpi(DateTime Date, int Users, int ActiveSeconds, int IdleSeconds, decimal ActivePercent);

public sealed record TimeClockKpiDepartmentOption(int Id, string Name, string? WarehouseName);

public sealed record TimeClockKpiResponse(
    DateTime From,
    DateTime To,
    int IdleThresholdMinutes,
    string Scope,
    string ScopeLabel,
    TimeClockKpiSummary Summary,
    IReadOnlyList<TimeClockAreaKpi> Areas,
    IReadOnlyList<TimeClockUserKpi> Users,
    IReadOnlyList<TimeClockDailyKpi> Daily,
    IReadOnlyList<TimeClockKpiDepartmentOption> Departments);

// ---------------------------------------------------------------- Sesiones (chequeo completo: IT y Administración)

public sealed record UserSessionView(
    Guid Id,
    DateTime StartedAtUtc,
    DateTime? EndedAtUtc,
    string? EndReason,
    DateTime TokenExpiresAtUtc,
    DateTime MaxExpiresAtUtc,
    int RefreshCount,
    bool Live,
    string? IpAddress,
    string? UserAgent);

public sealed record UserSessionsResponse(string UserId, string Username, string Role, DateTime From, DateTime To, IReadOnlyList<UserSessionView> Sessions);
