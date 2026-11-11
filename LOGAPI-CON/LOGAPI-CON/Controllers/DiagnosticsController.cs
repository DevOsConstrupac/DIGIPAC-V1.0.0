using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

/// <summary>Errores que reporta el navegador (excepciones de la interfaz, desconexiones, fallas de red).</summary>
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

/// <summary>Health Dashboard ampliado (bitácora técnica de errores) y auditoría de acciones de usuario.</summary>
[ApiController]
[Route("api/diagnostics")]
[Authorize(Policy = AppPolicies.ItSupport)]
public sealed class DiagnosticsController(ErrorLogService errors, AppDbContext db) : ControllerBase
{
    public const string ClientErrorRateLimit = "client-errors";

    /// <summary>
    /// El navegador reporta un error. Anónimo a propósito (las fallas del login también cuentan) y con
    /// límite por IP para que nadie pueda inundar la bitácora.
    /// </summary>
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

    /// <summary>Bitácora de auditoría con filtros por usuario, entidad, acción y periodo.</summary>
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

    /// <summary>Entidades presentes en la bitácora (para el filtro).</summary>
    [HttpGet("audit/entity-types")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetAuditEntityTypes(CancellationToken cancellationToken)
        => Ok(await db.AuditEntries.AsNoTracking().Select(item => item.EntityType).Distinct().OrderBy(item => item).ToListAsync(cancellationToken));
}
