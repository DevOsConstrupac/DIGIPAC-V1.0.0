using System.Text.Json;
using Digipac.Data;
using Digipac.Errors;
using Digipac.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

public sealed record AuditActor(DateTime AtUtc, string? Username, string? Role);

/// <summary>Solo nombres de campos, nunca valores.</summary>
public sealed record AuditTrailEvent(DateTime AtUtc, string? Username, string? Role, string Action, IReadOnlyList<string> Fields);

public sealed record AuditTrailResponse(
    string EntityType,
    string EntityKey,
    AuditActor? Created,
    AuditActor? LastChange,
    int TotalChanges,
    IReadOnlyList<AuditTrailEvent> Recent);

[ApiController]
[Route("api/audit")]
[Authorize]
public sealed class AuditTrailController(AppDbContext db) : ControllerBase
{
    private const int RecentLimit = 8;

    private static readonly string[] Supervisory = [AppRoles.Administrator, AppRoles.Direction, AppRoles.IT];

    private static readonly Dictionary<string, string[]> ReadersByEntity = new(StringComparer.Ordinal)
    {
        ["Warehouse"] = [AppRoles.Inventory, AppRoles.Logistics, AppRoles.Warehouse],
        ["Material"] = [AppRoles.Inventory, AppRoles.Purchasing, AppRoles.Warehouse],
        ["PriceList"] = [AppRoles.Sales, AppRoles.Purchasing, AppRoles.Inventory],
        ["Customer"] = [AppRoles.Sales],
        ["Supplier"] = [AppRoles.Purchasing],
        ["Vehicle"] = [AppRoles.Logistics, AppRoles.Supervisor],
        ["DeliveryOrder"] = [AppRoles.Sales, AppRoles.Logistics, AppRoles.Supervisor, AppRoles.Warehouse, AppRoles.Inventory],
        ["Load"] = [AppRoles.Logistics, AppRoles.Supervisor],
        ["PurchaseOrder"] = [AppRoles.Purchasing, AppRoles.Inventory],
    };

    [HttpGet("trail")]
    [ResponseCache(NoStore = true)]
    public async Task<ActionResult<AuditTrailResponse>> GetTrail(
        [FromQuery] string? entityType, [FromQuery] string? entityKey, CancellationToken cancellationToken)
    {
        var type = entityType?.Trim() ?? string.Empty;
        var key = entityKey?.Trim() ?? string.Empty;

        if (type.Length == 0 || key.Length is 0 or > 100)
        {
            throw new BadRequestException("Indica la entidad y la clave del registro.", "audit.invalid_target");
        }

        if (!ReadersByEntity.TryGetValue(type, out var readers))
        {
            throw new BadRequestException("Esta entidad no tiene trazabilidad disponible.", "audit.unsupported_entity");
        }

        if (!Supervisory.Concat(readers).Any(User.IsInRole))
        {
            throw new ForbiddenException("No tienes permiso para consultar la trazabilidad de este registro.", "audit.forbidden");
        }

        var query = db.AuditEntries.AsNoTracking().Where(item => item.EntityType == type && item.EntityKey == key);

        var total = await query.CountAsync(cancellationToken);

        // Proyectar al final: EF no traduce a SQL un orden sobre el DTO.
        var created = await query
            .Where(item => item.Action == "Create")
            .OrderBy(item => item.AtUtc).ThenBy(item => item.Id)
            .Select(item => new AuditActor(item.AtUtc, item.Username, item.Role))
            .FirstOrDefaultAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(item => item.AtUtc).ThenByDescending(item => item.Id)
            .Take(RecentLimit)
            .Select(item => new { item.AtUtc, item.Username, item.Role, item.Action, item.Changes })
            .ToListAsync(cancellationToken);

        var recent = rows
            .Select(row => new AuditTrailEvent(row.AtUtc, row.Username, row.Role, row.Action, FieldNames(row.Changes)))
            .ToList();

        var lastChange = rows.Count > 0 ? new AuditActor(rows[0].AtUtc, rows[0].Username, rows[0].Role) : null;

        return Ok(new AuditTrailResponse(type, key, created, lastChange, total, recent));
    }

    private static readonly HashSet<string> TechnicalFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "UpdatedAtUtc", "CreatedAtUtc", "RowVersion", "StageEnteredAtUtc",
    };

    private static IReadOnlyList<string> FieldNames(string? changes)
    {
        if (string.IsNullOrWhiteSpace(changes))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(changes);
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? document.RootElement.EnumerateObject().Select(property => property.Name)
                    .Where(name => !TechnicalFields.Contains(name)).Take(20).ToList()
                : [];
        }
        catch (JsonException)
        {
            // Changes se trunca a 8000 caracteres; un JSON cortado no debe romper la consulta.
            return [];
        }
    }
}
