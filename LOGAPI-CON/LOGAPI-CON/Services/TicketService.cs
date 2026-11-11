using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Mesa de ayuda de IT. Cualquier usuario autenticado puede levantar tickets y consultar los suyos;
/// Administración e IT ven todos, los asignan y mueven su estatus.
/// </summary>
public sealed class TicketService(
    AppDbContext db,
    ICurrentUser currentUser,
    IBusinessClock clock,
    ILogger<TicketService> logger)
{
    /// <summary>Roles que atienden la mesa de ayuda (y únicos que pueden recibir tickets).</summary>
    public static readonly string[] SupportRoles = [AppRoles.Administrator, AppRoles.IT];

    private const int MaxResults = 500;

    /// <summary>Quién atiende la mesa (Administración, Dirección e IT: política ItSupport). Asignables siguen siendo SupportRoles.</summary>
    private bool IsSupport => currentUser.IsInAnyRole([.. AppPolicies.Roles[AppPolicies.ItSupport]]);

    public async Task<TicketListResponse> ListAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? category,
        string? assignedTo,
        string? search,
        CancellationToken cancellationToken)
    {
        var visible = VisibleTickets();

        var summary = await BuildSummaryAsync(visible, cancellationToken);

        var query = visible;
        if (status is { } statusFilter)
        {
            var value = EnsureDefined(statusFilter, "estatus");
            query = query.Where(ticket => ticket.Status == value);
        }

        if (priority is { } priorityFilter)
        {
            var value = EnsureDefined(priorityFilter, "prioridad");
            query = query.Where(ticket => ticket.Priority == value);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var value = Normalize(category, TicketCategories.All, "categoría");
            query = query.Where(ticket => ticket.Category == value);
        }

        switch (assignedTo?.Trim().ToLowerInvariant())
        {
            case null or "":
                break;
            case "me":
                var me = currentUser.RequireId();
                query = query.Where(ticket => ticket.AssignedToUserId == me);
                break;
            case "unassigned":
                query = query.Where(ticket => ticket.AssignedToUserId == null);
                break;
            default:
                var userId = assignedTo.Trim();
                query = query.Where(ticket => ticket.AssignedToUserId == userId);
                break;
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            // También por folio de error (correlationId) para encontrar el incidente automático que vio el usuario.
            query = query.Where(ticket => ticket.TicketCode.Contains(term) || ticket.Title.Contains(term) ||
                                          (ticket.CorrelationId != null && ticket.CorrelationId == term));
        }

        var tickets = await query
            .OrderByDescending(ticket => ticket.CreatedAtUtc)
            .Take(MaxResults)
            .ToListAsync(cancellationToken);

        return new TicketListResponse(await ToResponsesAsync(tickets, cancellationToken), summary);
    }

    public async Task<TicketResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var ticket = await VisibleTickets().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                     ?? throw new NotFoundException($"No existe el ticket #{id}.", "ticket.not_found");
        return (await ToResponsesAsync([ticket], cancellationToken))[0];
    }

    public async Task<TicketResponse> CreateAsync(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var reporterId = currentUser.RequireId();
        var title = request.Title?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;

        if (title.Length < 5)
        {
            throw new BadRequestException("El título debe tener al menos 5 caracteres.", "ticket.title_required");
        }

        if (description.Length < 10)
        {
            throw new BadRequestException("Describe el problema con al menos 10 caracteres.", "ticket.description_required");
        }

        var priority = EnsureDefined(request.Priority ?? TicketPriority.Medium, "prioridad");
        var category = string.IsNullOrWhiteSpace(request.Category)
            ? TicketCategories.Other
            : Normalize(request.Category, TicketCategories.All, "categoría");

        if (request.WarehouseId is { } warehouseId &&
            !await db.Warehouses.AnyAsync(warehouse => warehouse.Id == warehouseId, cancellationToken))
        {
            throw new BadRequestException($"No existe la sucursal o almacén #{warehouseId}.", "ticket.warehouse_not_found");
        }

        var now = clock.UtcNow;
        var ticket = new Ticket
        {
            // Folio temporal único: el definitivo (TK-000042) se deriva del Id ya generado.
            TicketCode = $"TMP-{Guid.NewGuid():N}"[..20],
            Title = title,
            Description = description,
            Priority = priority,
            Category = category,
            Status = TicketStatus.New,
            WarehouseId = request.WarehouseId,
            ReportedByUserId = reporterId,
            Source = TicketSource.Manual,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);
        ticket.TicketCode = FormatCode(ticket.Id);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Ticket {TicketCode} creado por {UserId} ({Priority}/{Category})",
            ticket.TicketCode, reporterId, priority, category);

        return (await ToResponsesAsync([ticket], cancellationToken))[0];
    }

    public async Task<TicketResponse> AssignAsync(int id, AssignTicketRequest request, CancellationToken cancellationToken)
    {
        EnsureSupport();
        var ticket = await FindTrackedAsync(id, cancellationToken);
        var assigneeId = string.IsNullOrWhiteSpace(request.AssignedToUserId) ? null : request.AssignedToUserId.Trim();

        if (TicketWorkflow.IsFinished(ticket.Status))
        {
            throw new BusinessRuleException(
                $"El ticket {ticket.TicketCode} ya está {(ticket.Status == TicketStatus.Closed ? "cerrado y archivado" : "en validación")}; ya no se reasigna.",
                "ticket.finished");
        }

        if (assigneeId is not null)
        {
            var assignee = await db.AuthUsers.AsNoTracking()
                .Where(user => user.Id == assigneeId)
                .Select(user => new { user.IsActive, user.Role })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new BadRequestException("El usuario a asignar no existe.", "ticket.assignee_not_found");

            if (!assignee.IsActive)
            {
                throw new BusinessRuleException("No se puede asignar a un usuario desactivado.", "ticket.assignee_inactive");
            }

            if (!SupportRoles.Contains(assignee.Role.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                throw new BusinessRuleException("Solo se puede asignar a personal de IT o Administración.", "ticket.assignee_not_support");
            }
        }

        ticket.AssignedToUserId = assigneeId;
        ticket.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Ticket {TicketCode} asignado a {AssigneeId} por {UserId}",
            ticket.TicketCode, assigneeId ?? "(nadie)", currentUser.Id);

        return (await ToResponsesAsync([ticket], cancellationToken))[0];
    }

    /// <summary>Cierra la etapa actual y pasa el ticket a la siguiente (la última lo archiva).</summary>
    public async Task<TicketResponse> AdvanceAsync(int id, string? notes, CancellationToken cancellationToken)
    {
        EnsureSupport();
        var ticket = await FindTrackedAsync(id, cancellationToken);
        var next = TicketWorkflow.Next(ticket.Status)
            ?? throw new BusinessRuleException($"El ticket {ticket.TicketCode} ya está cerrado y archivado.", "ticket.archived");
        return await UpdateStatusAsync(id, new UpdateTicketStatusRequest { Status = next, Notes = notes }, cancellationToken);
    }

    public async Task<TicketResponse> UpdateStatusAsync(int id, UpdateTicketStatusRequest request, CancellationToken cancellationToken)
    {
        EnsureSupport();
        var ticket = await FindTrackedAsync(id, cancellationToken);
        var target = request.Status is { } requested
            ? EnsureDefined(requested, "estatus")
            : throw new BadRequestException("Indica el nuevo estatus.", "ticket.status_required");
        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        if (target == ticket.Status)
        {
            return (await ToResponsesAsync([ticket], cancellationToken))[0];
        }

        if (!TicketWorkflow.CanMove(ticket.Status, target))
        {
            throw new BusinessRuleException(
                $"El ticket {ticket.TicketCode} avanza por etapas: de {ticket.Status} solo puede pasar a " +
                $"{TicketWorkflow.Next(ticket.Status)?.ToString() ?? "ninguna (ya está archivado)"}.", "ticket.invalid_transition");
        }

        if (target == TicketStatus.Resolved && notes is null)
        {
            throw new BadRequestException("Describe la solución aplicada antes de pasar el ticket a validación.", "ticket.notes_required");
        }

        var now = clock.UtcNow;
        var previous = ticket.Status;

        // Quien toma un ticket sin responsable (al iniciar el diagnóstico) se vuelve su responsable.
        if (target is TicketStatus.Diagnosis or TicketStatus.InProgress && ticket.AssignedToUserId is null)
        {
            ticket.AssignedToUserId = currentUser.RequireId();
        }

        if (TicketWorkflow.IsFinished(target))
        {
            // Resolved → Closed conserva la fecha de solución original.
            ticket.ResolvedAtUtc ??= now;
        }
        else
        {
            ticket.ResolvedAtUtc = null;
        }

        ticket.Status = target;
        ticket.ResolutionNotes = notes ?? ticket.ResolutionNotes;
        ticket.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Ticket {TicketCode}: {From} → {To} por {UserId}",
            ticket.TicketCode, previous, target, currentUser.Id);

        return (await ToResponsesAsync([ticket], cancellationToken))[0];
    }

    /// <summary>Personal activo que puede recibir tickets.</summary>
    public async Task<IReadOnlyList<TicketAssignee>> GetAssigneesAsync(CancellationToken cancellationToken)
    {
        EnsureSupport();
        var users = await db.AuthUsers.AsNoTracking()
            .Where(user => user.IsActive)
            .Select(user => new { user.Id, user.Username, user.Role })
            .ToListAsync(cancellationToken);

        return users
            .Where(user => SupportRoles.Contains(user.Role.Trim(), StringComparer.OrdinalIgnoreCase))
            .OrderBy(user => user.Username, StringComparer.OrdinalIgnoreCase)
            .Select(user => new TicketAssignee(user.Id, user.Username, user.Role.Trim()))
            .ToList();
    }

    public static string FormatCode(int id) => $"TK-{id:D6}";

    /// <summary>Acepta el valor sin importar mayúsculas y devuelve su forma canónica.</summary>
    public static string Normalize(string? value, IReadOnlyList<string> allowed, string label)
    {
        var match = allowed.FirstOrDefault(item => string.Equals(item, value?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? throw new BadRequestException(
            $"Valor de {label} inválido: '{value}'. Usa {string.Join(", ", allowed)}.", "ticket.invalid_value");
    }

    /// <summary>
    /// El JSON y el query string aceptan números: rechaza los que no corresponden a un valor del enum (p. ej. 9).
    /// </summary>
    public static TEnum EnsureDefined<TEnum>(TEnum value, string label) where TEnum : struct, Enum =>
        Enum.IsDefined(value)
            ? value
            : throw new BadRequestException(
                $"Valor de {label} inválido: '{value}'. Usa {string.Join(", ", Enum.GetNames<TEnum>())}.", "ticket.invalid_value");

    private IQueryable<Ticket> VisibleTickets()
    {
        if (IsSupport)
        {
            return db.Tickets.AsNoTracking();
        }

        var userId = currentUser.RequireId();
        return db.Tickets.AsNoTracking().Where(ticket => ticket.ReportedByUserId == userId);
    }

    private void EnsureSupport()
    {
        if (!IsSupport)
        {
            throw new ForbiddenException("Solo IT o Administración pueden atender tickets.", "ticket.forbidden");
        }
    }

    private async Task<Ticket> FindTrackedAsync(int id, CancellationToken cancellationToken) =>
        await db.Tickets.FirstOrDefaultAsync(ticket => ticket.Id == id, cancellationToken)
        ?? throw new NotFoundException($"No existe el ticket #{id}.", "ticket.not_found");

    private static async Task<TicketBoardSummary> BuildSummaryAsync(IQueryable<Ticket> tickets, CancellationToken cancellationToken)
    {
        var byStatus = await tickets
            .GroupBy(ticket => ticket.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Status, item => item.Count, cancellationToken);

        var openCritical = await tickets.CountAsync(ticket =>
            ticket.Priority == TicketPriority.Critical &&
            ticket.Status != TicketStatus.Resolved && ticket.Status != TicketStatus.Closed, cancellationToken);

        var unassigned = await tickets.CountAsync(ticket =>
            ticket.AssignedToUserId == null &&
            ticket.Status != TicketStatus.Resolved && ticket.Status != TicketStatus.Closed, cancellationToken);

        int Count(TicketStatus status) => byStatus.GetValueOrDefault(status);

        return new TicketBoardSummary(
            Count(TicketStatus.New), Count(TicketStatus.InProgress), Count(TicketStatus.Resolved),
            Count(TicketStatus.Closed), openCritical, unassigned, Count(TicketStatus.Diagnosis));
    }

    private async Task<IReadOnlyList<TicketResponse>> ToResponsesAsync(IReadOnlyList<Ticket> tickets, CancellationToken cancellationToken)
    {
        var userIds = tickets
            .SelectMany(ticket => new[] { ticket.ReportedByUserId, ticket.AssignedToUserId })
            .OfType<string>()
            .Distinct()
            .ToList();
        var warehouseIds = tickets.Where(ticket => ticket.WarehouseId is not null).Select(ticket => ticket.WarehouseId!.Value).Distinct().ToList();

        var usernames = await db.AuthUsers.AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.Username, cancellationToken);
        var warehouses = await db.Warehouses.AsNoTracking()
            .Where(warehouse => warehouseIds.Contains(warehouse.Id))
            .ToDictionaryAsync(warehouse => warehouse.Id, warehouse => warehouse.Name, cancellationToken);

        return tickets.Select(ticket => new TicketResponse(
            ticket.Id,
            ticket.TicketCode,
            ticket.Title,
            ticket.Description,
            ticket.Priority,
            ticket.Status,
            ticket.Category,
            ticket.WarehouseId,
            ticket.WarehouseId is { } warehouseId ? warehouses.GetValueOrDefault(warehouseId) : null,
            ticket.ReportedByUserId,
            ticket.ReportedByUserId is { } reporterId ? usernames.GetValueOrDefault(reporterId) : null,
            ticket.AssignedToUserId,
            ticket.AssignedToUserId is { } assigneeId ? usernames.GetValueOrDefault(assigneeId) : null,
            ticket.CreatedAtUtc,
            ticket.UpdatedAtUtc,
            ticket.ResolvedAtUtc,
            ticket.ResolutionNotes,
            ticket.Source,
            ticket.CorrelationId,
            ticket.TraceId,
            ticket.ErrorPath,
            ticket.ExceptionType,
            ticket.OccurrenceCount,
            ticket.LastOccurredAtUtc)).ToList();
    }
}
