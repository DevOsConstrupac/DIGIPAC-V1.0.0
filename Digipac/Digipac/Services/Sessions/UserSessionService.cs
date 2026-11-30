using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Digipac.Services.Sessions;

/// <summary>
/// Ciclo de vida de la sesión: emite el token al iniciar sesión, lo renueva en silencio mientras haya actividad (hasta el
/// límite de jornada) y la termina al salir. La revalidación de cuenta activa y rol en cada petición sigue en
/// Program.cs (OnTokenValidated), así que renovar nunca extiende un acceso que ya se retiró.
/// </summary>
public sealed class UserSessionService(
    AppDbContext db,
    IBusinessClock clock,
    SessionPolicy policy,
    TimeClockService timeClock,
    IConfiguration configuration,
    ILogger<UserSessionService> logger,
    IHttpContextAccessor? http = null)
{
    /// <summary>Claim con el Id de SESIONESUSUARIO (nombre propio para que el mapeo de claims de JWT no lo cambie).</summary>
    public const string SessionClaim = "dgp_sid";

    /// <summary>Por debajo de esto ya no vale la pena emitir un token nuevo: la jornada de sesión terminó.</summary>
    private static readonly TimeSpan MinimumRemaining = TimeSpan.FromMinutes(1);

    public async Task<LoginResponse> StartAsync(AuthUser user, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            StartedAtUtc = now,
            MaxExpiresAtUtc = now + policy.MaxSessionLifetime,
            LastRefreshAtUtc = now,
            IpAddress = Truncate(http?.HttpContext?.Connection.RemoteIpAddress?.ToString(), 64),
            UserAgent = Truncate(http?.HttpContext?.Request.Headers.UserAgent.ToString(), 256),
        };
        session.TokenExpiresAtUtc = Min(now + policy.AccessTokenLifetime, session.MaxExpiresAtUtc);
        db.UserSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await timeClock.ClockInAsync(user.Id, now, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // El reloj checador nunca impide entrar al sistema.
            logger.LogError(exception, "Reloj checador: no se pudo registrar la entrada de {UserId}.", user.Id);
        }

        return Issue(user.Id, user.Username, user.Role.Trim(), session);
    }

    public async Task<LoginResponse> RefreshAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var (session, userId) = await FindAsync(principal, cancellationToken);
        var now = clock.UtcNow;

        if (session is null || session.UserId != userId || session.EndedAtUtc is not null)
            throw new UnauthorizedAppException("Tu sesión ya no está activa. Inicia sesión de nuevo.", "auth.session_ended");

        if (session.MaxExpiresAtUtc - now < MinimumRemaining)
            throw new UnauthorizedAppException(
                $"Alcanzaste el límite de {policy.MaxSessionHours} h de la sesión. Inicia sesión de nuevo para continuar.", "auth.session_limit");

        var user = await db.AuthUsers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null || !user.IsActive)
            throw new UnauthorizedAppException("La cuenta fue desactivada.", "auth.unauthorized");

        session.TokenExpiresAtUtc = Min(now + policy.AccessTokenLifetime, session.MaxExpiresAtUtc);
        session.LastRefreshAtUtc = now;
        session.RefreshCount++;
        await db.SaveChangesAsync(cancellationToken);

        return Issue(user.Id, user.Username, user.Role.Trim(), session);
    }

    /// <summary>Termina la sesión del token y, si el usuario no tiene otra sesión viva, registra su salida en el reloj checador.</summary>
    public async Task EndAsync(ClaimsPrincipal principal, string? reason, CancellationToken cancellationToken)
    {
        var (session, userId) = await FindAsync(principal, cancellationToken);
        if (userId is null)
            return;

        var now = clock.UtcNow;
        var endReason = reason is not null && UserSessionEndReasons.All.Contains(reason) ? reason : UserSessionEndReasons.Logout;

        if (session is not null && session.UserId == userId && session.EndedAtUtc is null)
        {
            session.EndedAtUtc = now;
            session.EndReason = endReason;
            session.TokenExpiresAtUtc = Min(session.TokenExpiresAtUtc, now);
            await db.SaveChangesAsync(cancellationToken);
        }

        var otherLive = await db.UserSessions.AnyAsync(item => item.UserId == userId && item.Id != (session != null ? session.Id : Guid.Empty)
            && item.EndedAtUtc == null && item.TokenExpiresAtUtc > now, cancellationToken);
        if (otherLive)
            return;

        try
        {
            await timeClock.ClockOutAsync(userId, now, explicitLogout: endReason == UserSessionEndReasons.Logout, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Reloj checador: no se pudo registrar la salida de {UserId}.", userId);
        }
    }

    private async Task<(UserSession? Session, string? UserId)> FindAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(principal.FindFirstValue(SessionClaim), out var sessionId))
            return (null, userId);

        return (await db.UserSessions.FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken), userId);
    }

    private LoginResponse Issue(string userId, string username, string role, UserSession session)
    {
        var issuer = configuration["Auth:Jwt:Issuer"];
        var audience = configuration["Auth:Jwt:Audience"];
        var signingKey = configuration["Auth:Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience) || string.IsNullOrWhiteSpace(signingKey))
            throw new InvalidOperationException("Falta la configuracion JWT en User Secrets.");

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim(JwtRegisteredClaimNames.UniqueName, username),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(SessionClaim, session.Id.ToString("N")),
        };

        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(issuer, audience, claims, notBefore: null, expires: session.TokenExpiresAtUtc, signingCredentials: credentials);

        return new LoginResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            TokenType = "Bearer",
            ExpiresAtUtc = session.TokenExpiresAtUtc,
            Username = username,
            Role = role,
            Session = new SessionPolicyResponse(policy.AccessTokenMinutes, policy.WarningMinutes, policy.MaxSessionHours, session.MaxExpiresAtUtc),
            TimeClock = new TimeClockClientPolicy(policy.TimeClockEnabled, policy.HeartbeatSeconds, policy.IdleThresholdMinutes),
        };
    }

    private static DateTime Min(DateTime left, DateTime right) => left <= right ? left : right;

    private static string? Truncate(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length <= max ? value : value[..max];
}
