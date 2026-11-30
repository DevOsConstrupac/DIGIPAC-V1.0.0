using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Digipac.Data;
using Digipac.Errors;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

public sealed class ClientErrorRequest
{
    [Required, StringLength(20)] public string Source { get; set; } = ErrorSources.Ui;
    [Required, StringLength(300)] public string Location { get; set; } = string.Empty;
    [Required, StringLength(2000)] public string Message { get; set; } = string.Empty;
    [StringLength(200)] public string? ExceptionType { get; set; }
    [StringLength(8000)] public string? StackTrace { get; set; }
    [StringLength(64)] public string? CorrelationId { get; set; }
    [Required, StringLength(40)] public string AppVersion { get; set; } = string.Empty;
    [StringLength(500)] public string? Url { get; set; }
    public int? StatusCode { get; set; }
}

public sealed record AuditItem(long Id, DateTime AtUtc, string? Username, string? Role, string Action, string EntityType,
    string EntityKey, string? Changes, string? Origin, string? CorrelationId, string? IpAddress);

public sealed record AuditPage(IReadOnlyList<AuditItem> Items, int Total, int Page, int PageSize);

[ApiController]
[Route("api/diagnostics")]
[Authorize(Policy = AppPolicies.ItSupport)]
public sealed class DiagnosticsController(ErrorLogService errors, AppDbContext db) : ControllerBase
{
    public const string ClientErrorRateLimit = "client-errors";

    /// <summary>Anónimo a propósito (también cuentan las fallas del login) y limitado por IP para que no se pueda inundar la bitácora.</summary>
    [HttpPost("errors")]
    [AllowAnonymous]
    [EnableRateLimiting(ClientErrorRateLimit)]
    public async Task<IActionResult> ReportClientError([FromBody] ClientErrorRequest request, CancellationToken cancellationToken)
    {
        if (request.Source.Equals(ErrorSources.Api, StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException("Los errores de la API los registra el servidor.", "diagnostics.invalid_source");

        await errors.RecordAsync(new ErrorLogInput(
            request.Source, request.Location, request.Message, request.ExceptionType, request.StackTrace, request.CorrelationId,
            request.AppVersion, User.FindFirstValue(ClaimTypes.NameIdentifier), User.FindFirstValue("unique_name") ?? User.Identity?.Name,
            Request.Headers.UserAgent.ToString(), request.Url, request.StatusCode), cancellationToken);
        return Accepted();
    }

    [HttpGet("errors")]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<ErrorLogPage>> GetErrors(
        [FromQuery] string? source, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
        => Ok(await errors.ListAsync(source, search, page, pageSize, cancellationToken));

    [HttpGet("audit")]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<AuditPage>> GetAudit(
        [FromQuery] string? user, [FromQuery] string? entityType, [FromQuery] string? entityKey, [FromQuery] string? action,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 200);
        var query = db.AuditEntries.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(user)) query = query.Where(item => item.Username != null && item.Username.Contains(user.Trim()));
        if (!string.IsNullOrWhiteSpace(entityType)) query = query.Where(item => item.EntityType == entityType.Trim());
        if (!string.IsNullOrWhiteSpace(entityKey)) query = query.Where(item => item.EntityKey == entityKey.Trim());
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(item => item.Action == action.Trim());
        if (from is not null) query = query.Where(item => item.AtUtc >= from.Value.ToUniversalTime());
        if (to is not null) query = query.Where(item => item.AtUtc <= to.Value.ToUniversalTime());

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(item => item.AtUtc).ThenByDescending(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new AuditItem(item.Id, item.AtUtc, item.Username, item.Role, item.Action, item.EntityType, item.EntityKey,
                item.Changes, item.Origin, item.CorrelationId, item.IpAddress))
            .ToListAsync(cancellationToken);

        return Ok(new AuditPage(items, total, page, pageSize));
    }

    [HttpGet("audit/entity-types")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetAuditEntityTypes(CancellationToken cancellationToken)
        => Ok(await db.AuditEntries.AsNoTracking().Select(item => item.EntityType).Distinct().OrderBy(item => item).ToListAsync(cancellationToken));
}

public sealed class SendTestEmailRequest
{
    /// <summary>Destinatario; vacío = el correo del usuario de IT que hace la prueba.</summary>
    [EmailAddress(ErrorMessage = "Indica un correo válido."), StringLength(256)]
    public string? To { get; set; }
}

/// <summary>Configuración SMTP efectiva (sin la contraseña) y problemas detectados.</summary>
public sealed record EmailDiagnosticsResponse(
    string Mode, string DeliveryMode, string? Host, int Port, bool EnableSsl, string? User, bool HasPassword, string? From,
    string? PickupDirectory, bool CanSendReal, IReadOnlyList<string> Problems, IReadOnlyList<string> Hints);

/// <summary>Diagnóstico del correo de recuperación de contraseña: solo IT.</summary>
[ApiController]
[Route("api/diagnostics/email")]
[Authorize(Roles = AppRoles.IT)]
public sealed class EmailDiagnosticsController(IPasswordResetSender sender, AppDbContext db, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public ActionResult<EmailDiagnosticsResponse> Get()
    {
        var mailer = Mailer();
        var settings = mailer.Settings;
        var mode = settings.HasHost ? "smtp" : mailer.PickupDirectory is not null ? "pickup" : "none";
        return Ok(new EmailDiagnosticsResponse(mode, mailer.DeliveryMode, settings.Host, settings.Port, settings.EnableSsl,
            SmtpSettings.Mask(settings.User), settings.Password is not null, SmtpSettings.Mask(settings.EffectiveFrom),
            mailer.PickupDirectory, settings.CanSendReal, settings.Problems, settings.Hints));
    }

    /// <summary>Envía un correo de prueba. Limitado por IP como el restablecimiento de contraseña.</summary>
    [HttpPost("test")]
    [EnableRateLimiting(AuthController.PasswordResetRateLimit)]
    public async Task<ActionResult<MailTestResult>> SendTest([FromBody] SendTestEmailRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var to = string.IsNullOrWhiteSpace(request.To)
            ? await db.AuthUsers.AsNoTracking().Where(user => user.Id == userId).Select(user => user.Email).FirstOrDefaultAsync(cancellationToken)
            : request.To.Trim();
        if (string.IsNullOrWhiteSpace(to))
        {
            throw new BadRequestException("Tu usuario no tiene correo registrado: indica a quién enviar la prueba.", "email.test_recipient_required");
        }

        return Ok(await Mailer().SendTestAsync(to, cancellationToken));
    }

    private SmtpPasswordResetSender Mailer() => sender as SmtpPasswordResetSender
        ?? throw new ConflictException("El envío de correo no usa SMTP en esta instalación.", "email.not_smtp");
}
