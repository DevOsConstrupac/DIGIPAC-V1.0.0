using Digipac.Data;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public sealed record LogisticsIncidentResponse(
    int Id,
    string Folio,
    string Type,
    string TypeLabel,
    string Status,
    string StatusLabel,
    int? OrderId,
    string? OrderFolio,
    int? LoadId,
    string? LoadFolio,
    int? WarehouseId,
    string Title,
    string Description,
    string RaisedByUserId,
    string? RaisedByName,
    DateTime RaisedAtUtc,
    string? ResolvedByName,
    DateTime? ResolvedAtUtc,
    string? ResolutionNotes,
    bool CanResolve);

/// <summary>
/// Incidencias de logística (INCIDENCIASLOGISTICA): las levantan las excepciones autorizadas (entrega sin foto en la
/// Etapa 3; retorno fuera de rango en la Etapa 4). Supervisión o Logística las revisan y resuelven con notas; quien
/// levantó la incidencia no la resuelve (cuatro ojos).
/// </summary>
public sealed class LogisticsIncidentService(AppDbContext db, ICurrentUser currentUser, IBusinessClock clock, IUserScope? scope = null)
{
    public static readonly string[] Resolvers = [AppRoles.Supervisor, AppRoles.Logistics];

    public async Task<IReadOnlyList<LogisticsIncidentResponse>> ListAsync(string? status, int? orderId, CancellationToken cancellationToken)
    {
        var query = db.LogisticsIncidents.AsNoTracking().AsQueryable();
        var current = scope is null ? WarehouseScope.Global : await scope.RequireAsync(cancellationToken);
        if (!current.IsGlobal) query = query.Where(item => item.WarehouseId == null || item.WarehouseId == current.WarehouseId);
        if (status is { Length: > 0 }) query = query.Where(item => item.Status == status);
        if (orderId is { } id) query = query.Where(item => item.OrderId == id);
        var items = await query.OrderByDescending(item => item.RaisedAtUtc).Take(300).ToListAsync(cancellationToken);
        return await ToResponsesAsync(items, cancellationToken);
    }

    public async Task<LogisticsIncidentResponse> ResolveAsync(int id, string? notes, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!currentUser.IsInAnyRole(Resolvers))
        {
            throw new ForbiddenException("Solo Supervisión o Logística resuelven incidencias de logística.", "incident.resolver_role");
        }

        var text = (notes ?? string.Empty).Trim();
        if (text.Length < 5) throw new BadRequestException("Describe la revisión o la acción tomada (mínimo 5 caracteres).", "incident.notes_required");

        var incident = await db.LogisticsIncidents.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                       ?? throw new NotFoundException("La incidencia no existe.", "incident.not_found");
        var current = scope is null ? WarehouseScope.Global : await scope.RequireAsync(cancellationToken);
        if (!current.Allows(incident.WarehouseId)) throw new ForbiddenException("La incidencia es de otra sucursal.", "scope.foreign_warehouse");
        if (incident.Status == LogisticsIncidentStatus.Resolved) throw new ConflictException($"La incidencia {incident.Folio} ya está resuelta.", "incident.already_resolved");
        if (incident.RaisedByUserId == userId)
        {
            throw new ForbiddenException("Cuatro ojos: quien levantó la incidencia no puede resolverla.", "incident.four_eyes");
        }

        incident.Status = LogisticsIncidentStatus.Resolved;
        incident.ResolvedByUserId = userId;
        incident.ResolvedAtUtc = clock.UtcNow;
        incident.ResolutionNotes = text.Length <= 1000 ? text : text[..1000];
        await db.SaveChangesAsync(cancellationToken);
        return (await ToResponsesAsync([incident], cancellationToken))[0];
    }

    private async Task<List<LogisticsIncidentResponse>> ToResponsesAsync(IReadOnlyList<LogisticsIncident> items, CancellationToken cancellationToken)
    {
        var orderIds = items.Where(item => item.OrderId is not null).Select(item => item.OrderId!.Value).Distinct().ToList();
        var orders = await db.DeliveryOrders.AsNoTracking().Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, order => order.ExternalFolio, cancellationToken);
        var loadIds = items.Where(item => item.LoadId is not null).Select(item => item.LoadId!.Value).Distinct().ToList();
        var loads = await db.Loads.AsNoTracking().Where(load => loadIds.Contains(load.Id))
            .ToDictionaryAsync(load => load.Id, load => Folios.Build(load.FolioPrefix, FolioTypes.Load, load.Id), cancellationToken);
        var userIds = items.SelectMany(item => new[] { item.RaisedByUserId, item.ResolvedByUserId }).Where(id => id is not null).Select(id => id!).Distinct().ToList();
        var users = await db.AuthUsers.AsNoTracking().Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.Username, cancellationToken);
        var resolver = currentUser.IsInAnyRole(Resolvers);

        return items.Select(item => new LogisticsIncidentResponse(item.Id, item.Folio, item.Type, LogisticsIncidentTypes.Label(item.Type),
            item.Status, LogisticsIncidentStatus.Label(item.Status), item.OrderId,
            item.OrderId is { } order ? orders.GetValueOrDefault(order) ?? $"#{order}" : null,
            item.LoadId, item.LoadId is { } load ? loads.GetValueOrDefault(load) : null, item.WarehouseId, item.Title, item.Description,
            item.RaisedByUserId, users.GetValueOrDefault(item.RaisedByUserId), item.RaisedAtUtc,
            item.ResolvedByUserId is { } by ? users.GetValueOrDefault(by, by) : null, item.ResolvedAtUtc, item.ResolutionNotes,
            resolver && item.Status == LogisticsIncidentStatus.Open && item.RaisedByUserId != currentUser.Id)).ToList();
    }
}
