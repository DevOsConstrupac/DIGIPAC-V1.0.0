using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public static class AuditOrderActions
{
    public const string Start = "start";
    public const string Count = "count";
    public const string Submit = "submit";
    public const string Close = "close";
    public const string Cancel = "cancel";
}

/// <summary>
/// Auditorías y conteos de inventario (Etapa 5): Programada → En conteo (se congela la existencia del sistema; conteo
/// ciego) → En revisión → Cerrada. En la tabla de la orden se captura la cantidad contada y el texto del hallazgo de cada
/// partida. Al cerrar, cada diferencia o texto levanta un hallazgo ligado a la orden y, si se aprueban los ajustes (por
/// alguien distinto al auditor y a quien contó), se ajusta el kárdex o la existencia de insumos con la diferencia contada.
/// </summary>
public sealed class InventoryAuditOrderService(
    AppDbContext db, ICurrentUser currentUser, IBusinessClock clock, InventoryPostingService posting, INotificationService notifications)
{
    public const string NotificationEntity = "InventoryAudit";
    public const string Module = "Inventory";
    public const int MaxLines = 3000;

    private static readonly string[] WarehouseRoles = [AppRoles.Inventory, AppRoles.Warehouse];

    private static readonly IReadOnlyDictionary<string, string> StatusLabels = new Dictionary<string, string>
    {
        [AuditOrderStatuses.Scheduled] = "Programada",
        [AuditOrderStatuses.Counting] = "En conteo",
        [AuditOrderStatuses.InReview] = "En revisión",
        [AuditOrderStatuses.Closed] = "Cerrada",
        [AuditOrderStatuses.Cancelled] = "Cancelada",
    };

    private static readonly IReadOnlyDictionary<string, string> TypeLabels = new Dictionary<string, string>
    {
        [AuditOrderTypes.Cycle] = "Conteo cíclico", [AuditOrderTypes.Full] = "Inventario total", [AuditOrderTypes.OfficeSupply] = "Insumos de oficina",
    };

    // ---- Consulta

    public async Task<IReadOnlyList<AuditOrderResponse>> ListAsync(
        IReadOnlyCollection<int>? warehouseIds, int? warehouseId, string? status, bool openOnly, CancellationToken cancellationToken)
    {
        var query = db.InventoryAuditOrders.AsNoTracking().Include(item => item.Lines).AsQueryable();
        if (warehouseIds is not null) query = query.Where(item => warehouseIds.Contains(item.WarehouseId));
        if (warehouseId is { } id) query = query.Where(item => item.WarehouseId == id);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(item => item.Status == status);
        else if (openOnly) query = query.Where(item => AuditOrderStatuses.Open.Contains(item.Status));

        var orders = await query.OrderBy(item => item.ScheduledDate).ThenBy(item => item.Id).Take(200).AsSplitQuery().ToListAsync(cancellationToken);
        return await ToResponsesAsync(orders, includeLines: false, cancellationToken);
    }

    public async Task<AuditOrderResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var order = await db.InventoryAuditOrders.AsNoTracking().Include(item => item.Lines).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new NotFoundException("La orden de auditoría no existe.", "audit.not_found");
        return (await ToResponsesAsync([order], includeLines: true, cancellationToken))[0];
    }

    public async Task<int> WarehouseOfAsync(int id, CancellationToken cancellationToken) =>
        await db.InventoryAuditOrders.AsNoTracking().Where(item => item.Id == id).Select(item => (int?)item.WarehouseId).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("La orden de auditoría no existe.", "audit.not_found");

    // ---- Programación

    public async Task<AuditOrderResponse> CreateAsync(CreateAuditOrderRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!AuditOrderTypes.All.Contains(request.Type)) throw new BadRequestException("Tipo de auditoría inválido.", "audit.invalid_type");
        if (!await db.Warehouses.AnyAsync(item => item.Id == request.WarehouseId && item.IsActive, cancellationToken))
        {
            throw new BadRequestException("El almacén no existe o está inactivo.", "audit.invalid_warehouse");
        }

        var auditor = string.IsNullOrWhiteSpace(request.AuditorUserId) ? null : request.AuditorUserId.Trim();
        if (auditor is not null && !await db.AuthUsers.AnyAsync(user => user.Id == auditor && user.IsActive, cancellationToken))
        {
            throw new BadRequestException("El auditor debe ser un usuario activo.", "audit.invalid_auditor");
        }

        var scheduled = clock.ToBusinessDate(request.ScheduledDate == default ? clock.UtcNow : request.ScheduledDate);
        if (scheduled < clock.Today) throw new BadRequestException("La fecha programada no puede ser pasada.", "audit.past_date");

        var lines = await BuildLinesAsync(request, cancellationToken);
        if (lines.Count == 0)
        {
            throw new BusinessRuleException("No hay partidas que contar con ese alcance en el almacén.", "audit.no_lines");
        }

        if (lines.Count > MaxLines)
        {
            throw new BusinessRuleException($"El alcance tiene {lines.Count} partidas; divide la auditoría (máximo {MaxLines}).", "audit.too_many_lines");
        }

        var order = new InventoryAuditOrder
        {
            WarehouseId = request.WarehouseId, Type = request.Type, Title = request.Title.Trim(),
            MaterialGroup = string.IsNullOrWhiteSpace(request.MaterialGroup) ? null : request.MaterialGroup.Trim(),
            ScheduledDate = scheduled, AuditorUserId = auditor, Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedByUserId = userId, CreatedAtUtc = clock.UtcNow, Lines = lines,
        };
        db.InventoryAuditOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        await NotifyAsync(order, $"Auditoría {order.Folio} programada",
            $"{TypeLabels[order.Type]} «{order.Title}» de {lines.Count} partida(s) para el {scheduled:dd/MM/yyyy}.", userId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        return await GetAsync(order.Id, cancellationToken);
    }

    // ---- Conteo

    /// <summary>Inicia el conteo: congela la existencia del sistema de cada partida (no se muestra mientras se cuenta).</summary>
    public async Task<AuditOrderResponse> StartAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var order = await LoadAsync(id, cancellationToken);
        EnsureStatus(order, AuditOrderStatuses.Scheduled);

        foreach (var line in order.Lines)
        {
            line.SystemQuantity = await CurrentQuantityAsync(order.WarehouseId, line, cancellationToken);
        }

        order.Status = AuditOrderStatuses.Counting;
        order.StartedAtUtc = clock.UtcNow;
        order.StartedByUserId = userId;
        await SaveAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Captura de conteos y del texto de hallazgo por partida (en conteo o en revisión, para reconteos).</summary>
    public async Task<AuditOrderResponse> SaveCountsAsync(int id, SaveAuditCountsRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var order = await LoadAsync(id, cancellationToken);
        EnsureStatus(order, AuditOrderStatuses.Counting, AuditOrderStatuses.InReview);

        foreach (var entry in request.Lines)
        {
            var line = order.Lines.FirstOrDefault(item => item.Id == entry.LineId)
                       ?? throw new BadRequestException($"La partida {entry.LineId} no pertenece a {order.Folio}.", "audit.unknown_line");

            if (entry.CountedQuantity is { } counted)
            {
                line.CountedQuantity = Math.Round(counted, 3);
                line.CountedByUserId = userId;
                line.CountedAtUtc = clock.UtcNow;
            }

            if (entry.FindingText is not null)
            {
                var text = entry.FindingText.Trim();
                line.FindingText = text.Length == 0 ? null : (text.Length <= 1000 ? text : text[..1000]);
            }
        }

        await SaveAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<AuditOrderResponse> SubmitAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var order = await LoadAsync(id, cancellationToken);
        EnsureStatus(order, AuditOrderStatuses.Counting);

        var pending = order.Lines.Count(line => line.CountedQuantity is null);
        if (pending > 0)
        {
            throw new BusinessRuleException($"Faltan {pending} partida(s) por contar en {order.Folio}.", "audit.pending_counts");
        }

        order.Status = AuditOrderStatuses.InReview;
        order.SubmittedAtUtc = clock.UtcNow;
        order.SubmittedByUserId = userId;

        var differences = order.Lines.Count(line => line.Difference is { } difference && difference != 0);
        await notifications.QueueWarehouseNotificationAsync(order.WarehouseId, [AppRoles.Inventory], Module, NotificationEntity, order.Id,
            $"Auditoría {order.Folio} lista para revisión",
            $"Se contaron {order.Lines.Count} partida(s): {differences} con diferencia. Revisa y cierra (los ajustes los aprueba alguien distinto a quien contó).",
            $"/inventory?tab=audit&order={order.Id}", userId, cancellationToken);
        await SaveAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    // ---- Cierre: hallazgos y ajustes

    public async Task<AuditOrderResponse> CloseAsync(int id, CloseAuditOrderRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var order = await LoadAsync(id, cancellationToken);
        EnsureStatus(order, AuditOrderStatuses.InReview);

        var counters = order.Lines.Where(line => line.CountedByUserId != null).Select(line => line.CountedByUserId!).ToHashSet();
        if (request.ApplyAdjustments && (userId == order.AuditorUserId || counters.Contains(userId)))
        {
            throw new ForbiddenException(
                "Los ajustes de una auditoría los aprueba alguien distinto al auditor y a quien contó (cuatro ojos).", "audit.four_eyes");
        }

        var scope = order.Type == AuditOrderTypes.OfficeSupply ? InventoryFindingScopes.OfficeSupply : InventoryFindingScopes.Inventory;
        var findings = new List<(InventoryAuditLine Line, InventoryFinding Finding)>();

        foreach (var line in order.Lines)
        {
            var difference = line.Difference ?? 0m;
            if (difference == 0 && line.FindingText is null) continue;

            var system = line.SystemQuantity ?? 0m;
            var severity = difference == 0 ? InventoryFindingSeverities.Low
                : Math.Abs(difference) / Math.Max(system, 1m) >= 0.10m ? InventoryFindingSeverities.High
                : InventoryFindingSeverities.Medium;
            var title = difference == 0
                ? $"Observación en conteo {order.Folio}: {line.ItemKey}"
                : $"{(difference < 0 ? "Faltante" : "Sobrante")} en conteo {order.Folio}: {line.ItemKey} {Math.Abs(difference):0.###}";

            var finding = new InventoryFinding
            {
                WarehouseId = order.WarehouseId, Scope = scope, Source = InventoryFindingSources.Audit, SourceId = order.Id, SourceFolio = order.Folio,
                MaterialId = line.MaterialId, OfficeSupplyId = line.OfficeSupplyId,
                ExpectedQuantity = line.SystemQuantity, ActualQuantity = line.CountedQuantity, Difference = difference == 0 ? null : difference,
                Severity = severity, Title = Truncate(title, 200),
                Description = Truncate(line.FindingText ?? $"Sistema {system:0.###}, contado {line.CountedQuantity:0.###} de {line.Description}.", 2000),
                Status = InventoryFindingStatuses.Open, CreatedByUserId = userId, CreatedAtUtc = clock.UtcNow,
            };
            db.InventoryFindings.Add(finding);
            findings.Add((line, finding));
        }

        await SaveAsync(cancellationToken);
        foreach (var (line, finding) in findings) line.FindingId = finding.Id;

        if (request.ApplyAdjustments)
        {
            foreach (var line in order.Lines.Where(line => line.Difference is { } difference && difference != 0))
            {
                await AdjustAsync(order, line, userId, cancellationToken);
            }
        }

        order.Status = AuditOrderStatuses.Closed;
        order.ClosedAtUtc = clock.UtcNow;
        order.ClosedByUserId = userId;
        order.AdjustmentsApplied = request.ApplyAdjustments;
        order.ClosingNotes = string.IsNullOrWhiteSpace(request.Notes) ? null : Truncate(request.Notes.Trim(), 1000);

        await notifications.CompleteOpenForEntityAsync(NotificationEntity, order.Id, cancellationToken);
        await notifications.QueueWarehouseNotificationAsync(order.WarehouseId, WarehouseRoles, Module, NotificationEntity, order.Id,
            $"Auditoría {order.Folio} cerrada",
            $"{findings.Count} hallazgo(s) levantado(s)" + (request.ApplyAdjustments ? " y existencias ajustadas con lo contado." : "; sin ajustes de existencia."),
            $"/inventory?tab=audit&order={order.Id}", userId, cancellationToken);
        await SaveAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    public async Task<AuditOrderResponse> CancelAsync(int id, CancelAuditOrderRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var order = await LoadAsync(id, cancellationToken);
        EnsureStatus(order, AuditOrderStatuses.Scheduled, AuditOrderStatuses.Counting, AuditOrderStatuses.InReview);
        order.Status = AuditOrderStatuses.Cancelled;
        order.CancellationReason = Truncate(request.Reason.Trim(), 500);
        order.ClosedAtUtc = clock.UtcNow;
        order.ClosedByUserId = userId;
        await notifications.CompleteOpenForEntityAsync(NotificationEntity, order.Id, cancellationToken);
        await SaveAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    // ---- Recordatorios

    /// <summary>
    /// Recordatorio previo (una vez) a las auditorías que vencen dentro de <paramref name="daysBefore"/> días y aviso diario de
    /// las vencidas que siguen programadas o en conteo. Destinatario: el auditor o, sin auditor, Inventario/Almacén.
    /// </summary>
    public async Task<AuditReminderRunResult> RunRemindersAsync(int daysBefore, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var horizon = today.AddDays(Math.Max(0, daysBefore));
        var reminders = 0;
        var overdue = 0;

        var upcoming = await db.InventoryAuditOrders
            .Where(item => item.Status == AuditOrderStatuses.Scheduled && item.ReminderSentAtUtc == null &&
                           item.ScheduledDate >= today && item.ScheduledDate <= horizon)
            .ToListAsync(cancellationToken);
        foreach (var order in upcoming)
        {
            await NotifyAsync(order, $"Recordatorio: auditoría {order.Folio}",
                $"«{order.Title}» está programada para el {order.ScheduledDate:dd/MM/yyyy}. Inicia el conteo ese día.", null, cancellationToken);
            order.ReminderSentAtUtc = clock.UtcNow;
            reminders++;
        }

        var late = await db.InventoryAuditOrders
            .Where(item => (item.Status == AuditOrderStatuses.Scheduled || item.Status == AuditOrderStatuses.Counting) &&
                           item.ScheduledDate < today && (item.OverdueNotifiedDate == null || item.OverdueNotifiedDate < today))
            .ToListAsync(cancellationToken);
        foreach (var order in late)
        {
            await NotifyAsync(order, $"Auditoría vencida: {order.Folio}",
                $"«{order.Title}» estaba programada para el {order.ScheduledDate:dd/MM/yyyy} y sigue {StatusLabels[order.Status].ToLowerInvariant()}.",
                null, cancellationToken);
            order.OverdueNotifiedDate = today;
            overdue++;
        }

        await SaveAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        return new AuditReminderRunResult(reminders, overdue);
    }

    public static IReadOnlyList<string> ActionsFor(string status) => status switch
    {
        AuditOrderStatuses.Scheduled => [AuditOrderActions.Start, AuditOrderActions.Cancel],
        AuditOrderStatuses.Counting => [AuditOrderActions.Count, AuditOrderActions.Submit, AuditOrderActions.Cancel],
        AuditOrderStatuses.InReview => [AuditOrderActions.Count, AuditOrderActions.Close, AuditOrderActions.Cancel],
        _ => [],
    };

    // ---- Apoyo

    private async Task<List<InventoryAuditLine>> BuildLinesAsync(CreateAuditOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.Type == AuditOrderTypes.OfficeSupply)
        {
            var departments = await db.Departments.AsNoTracking().Where(item => item.WarehouseId == request.WarehouseId)
                .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
            return (await db.OfficeSupplyStocks.AsNoTracking().Include(item => item.OfficeSupply)
                    .Where(item => item.WarehouseId == request.WarehouseId && item.OfficeSupply.IsActive)
                    .ToListAsync(cancellationToken))
                .OrderBy(item => item.DepartmentId ?? 0).ThenBy(item => item.OfficeSupply.Name)
                .Select(item => new InventoryAuditLine
                {
                    OfficeSupplyId = item.OfficeSupplyId, DepartmentId = item.DepartmentId, ItemKey = item.OfficeSupply.Code,
                    Description = Truncate(item.DepartmentId is { } dept ? $"{item.OfficeSupply.Name} · {departments.GetValueOrDefault(dept)}" : item.OfficeSupply.Name, 300),
                    UnitOfMeasure = item.OfficeSupply.UnitOfMeasure,
                }).ToList();
        }

        IQueryable<Material> materials;
        if (request.Type == AuditOrderTypes.Full)
        {
            var stocked = db.WarehouseStocks.Where(stock => stock.WarehouseId == request.WarehouseId).Select(stock => stock.MaterialId);
            materials = db.Materials.Where(item => stocked.Contains(item.Id));
        }
        else if (request.MaterialIds is { Count: > 0 } ids)
        {
            materials = db.Materials.Where(item => ids.Contains(item.Id));
        }
        else if (!string.IsNullOrWhiteSpace(request.MaterialGroup))
        {
            var group = request.MaterialGroup.Trim();
            materials = db.Materials.Where(item => item.Group == group && item.IsActive);
        }
        else
        {
            throw new BadRequestException("Para un conteo cíclico indica el grupo o los materiales a contar.", "audit.scope_required");
        }

        return (await materials.AsNoTracking().Where(item => item.IsInventoryTracked).OrderBy(item => item.Group).ThenBy(item => item.Description)
                .Select(item => new { item.Id, item.SourceKey, item.Description, item.UnitOfMeasure }).ToListAsync(cancellationToken))
            .Select(item => new InventoryAuditLine
            {
                MaterialId = item.Id, ItemKey = Truncate(item.SourceKey, 100), Description = Truncate(item.Description, 300), UnitOfMeasure = item.UnitOfMeasure,
            }).ToList();
    }

    private async Task<decimal> CurrentQuantityAsync(int warehouseId, InventoryAuditLine line, CancellationToken cancellationToken)
    {
        if (line.MaterialId is { } materialId)
        {
            return await db.WarehouseStocks.AsNoTracking().Where(item => item.WarehouseId == warehouseId && item.MaterialId == materialId)
                .Select(item => (decimal?)item.QuantityOnHand).FirstOrDefaultAsync(cancellationToken) ?? 0m;
        }

        return await db.OfficeSupplyStocks.AsNoTracking()
            .Where(item => item.WarehouseId == warehouseId && item.OfficeSupplyId == line.OfficeSupplyId && item.DepartmentId == line.DepartmentId)
            .Select(item => (decimal?)item.Quantity).FirstOrDefaultAsync(cancellationToken) ?? 0m;
    }

    /// <summary>Aplica la diferencia contada (contado − sistema al iniciar) sobre la existencia actual.</summary>
    private async Task AdjustAsync(InventoryAuditOrder order, InventoryAuditLine line, string userId, CancellationToken cancellationToken)
    {
        var delta = line.Difference!.Value;
        var notes = $"Ajuste por auditoría {order.Folio}: contado {line.CountedQuantity:0.###}, sistema {line.SystemQuantity:0.###}";

        if (line.MaterialId is { } materialId)
        {
            var stock = await posting.GetOrCreateStockAsync(order.WarehouseId, materialId, 0m, cancellationToken);
            try
            {
                if (delta > 0) posting.Receive(stock, delta, stock.AverageUnitCost, InventoryMovementType.AdjustmentIncrease, MovementReference.ForAudit(order.Id, userId, notes));
                else posting.Issue(stock, -delta, InventoryMovementType.AdjustmentDecrease, fromReserved: false, MovementReference.ForAudit(order.Id, userId, notes));
            }
            catch (BusinessRuleException exception)
            {
                throw new BusinessRuleException(
                    $"No se pudo ajustar {line.ItemKey} ({exception.Message}). Libera sus apartados o cierra sin ajustes y corrige aparte.",
                    "audit.adjustment_blocked");
            }

            line.AdjustedQuantity = delta;
            return;
        }

        var supply = await db.OfficeSupplies.FirstAsync(item => item.Id == line.OfficeSupplyId, cancellationToken);
        var row = await db.OfficeSupplyStocks.FirstOrDefaultAsync(item => item.WarehouseId == order.WarehouseId &&
                                                                         item.OfficeSupplyId == supply.Id && item.DepartmentId == line.DepartmentId, cancellationToken);
        if (row is null)
        {
            row = new OfficeSupplyStock
            {
                OfficeSupplyId = supply.Id, WarehouseId = order.WarehouseId, DepartmentId = line.DepartmentId, UpdatedAtUtc = clock.UtcNow,
                MinimumQuantity = line.DepartmentId is null ? supply.MinimumQuantity : 0m,
            };
            db.OfficeSupplyStocks.Add(row);
        }

        var applied = Math.Max(delta, -row.Quantity);
        row.Quantity += applied;
        row.UpdatedAtUtc = clock.UtcNow;
        supply.Quantity += applied;
        supply.UpdatedAtUtc = clock.UtcNow;
        db.OfficeSupplyMovements.Add(new OfficeSupplyMovement
        {
            OfficeSupplyId = supply.Id, Type = OfficeSupplyMovementTypes.Adjustment, Quantity = applied, Balance = row.Quantity,
            WarehouseId = order.WarehouseId, DepartmentId = line.DepartmentId, Notes = Truncate(notes, 300), UserId = userId, CreatedAtUtc = clock.UtcNow,
        });
        line.AdjustedQuantity = applied;
    }

    private async Task NotifyAsync(InventoryAuditOrder order, string title, string message, string? actorUserId, CancellationToken cancellationToken)
    {
        var link = $"/inventory?tab=audit&order={order.Id}";
        if (order.AuditorUserId is { } auditor)
        {
            if (auditor != actorUserId)
            {
                await notifications.QueueUserNotificationAsync(auditor, Module, NotificationEntity, order.Id, title, message, link, null, cancellationToken);
            }

            return;
        }

        await notifications.QueueWarehouseNotificationAsync(order.WarehouseId, WarehouseRoles, Module, NotificationEntity, order.Id,
            title, message, link, actorUserId, cancellationToken);
    }

    private async Task<InventoryAuditOrder> LoadAsync(int id, CancellationToken cancellationToken) =>
        await db.InventoryAuditOrders.Include(item => item.Lines).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new NotFoundException("La orden de auditoría no existe.", "audit.not_found");

    private static void EnsureStatus(InventoryAuditOrder order, params string[] allowed)
    {
        if (!allowed.Contains(order.Status))
        {
            throw new ConflictException($"La auditoría {order.Folio} está «{StatusLabels[order.Status]}»; esta acción no aplica.", "audit.invalid_status");
        }
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Otro usuario modificó la auditoría al mismo tiempo. Recarga e intenta de nuevo.", "audit.concurrency");
        }
    }

    private async Task<IReadOnlyList<AuditOrderResponse>> ToResponsesAsync(
        IReadOnlyList<InventoryAuditOrder> orders, bool includeLines, CancellationToken cancellationToken)
    {
        if (orders.Count == 0) return [];
        var warehouseIds = orders.Select(item => item.WarehouseId).Distinct().ToList();
        var auditorIds = orders.Where(item => item.AuditorUserId != null).Select(item => item.AuditorUserId!).Distinct().ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var auditors = await db.AuthUsers.AsNoTracking().Where(item => auditorIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Username, cancellationToken);

        Dictionary<int, string> departments = [];
        Dictionary<int, string> findingFolios = [];
        if (includeLines)
        {
            var departmentIds = orders.SelectMany(item => item.Lines).Where(line => line.DepartmentId != null).Select(line => line.DepartmentId!.Value).Distinct().ToList();
            departments = await db.Departments.AsNoTracking().Where(item => departmentIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
            var findingIds = orders.SelectMany(item => item.Lines).Where(line => line.FindingId != null).Select(line => line.FindingId!.Value).Distinct().ToList();
            findingFolios = (await db.InventoryFindings.AsNoTracking().Where(item => findingIds.Contains(item.Id))
                    .Select(item => new { item.Id, item.FolioPrefix }).ToListAsync(cancellationToken))
                .ToDictionary(item => item.Id, item => Folios.Build(item.FolioPrefix, FolioTypes.Finding, item.Id));
        }

        var today = clock.Today;
        return orders.Select(order =>
        {
            var blind = order.Status == AuditOrderStatuses.Counting;
            return new AuditOrderResponse(
                order.Id, order.Folio, order.WarehouseId, warehouses.GetValueOrDefault(order.WarehouseId), order.Type, TypeLabels[order.Type], order.Title,
                order.MaterialGroup, order.ScheduledDate, order.AuditorUserId,
                order.AuditorUserId is { } auditor ? auditors.GetValueOrDefault(auditor) : null, order.Status, StatusLabels[order.Status], order.Notes,
                order.CreatedByUserId, order.CreatedAtUtc, order.StartedAtUtc, order.SubmittedAtUtc, order.ClosedAtUtc, order.ClosedByUserId,
                order.AdjustmentsApplied, order.ClosingNotes, order.CancellationReason, order.Lines.Count,
                order.Lines.Count(line => line.CountedQuantity != null),
                blind ? 0 : order.Lines.Count(line => line.Difference is { } difference && difference != 0),
                order.Lines.Count(line => line.FindingText != null),
                order.Status is AuditOrderStatuses.Scheduled or AuditOrderStatuses.Counting && order.ScheduledDate < today,
                blind, ActionsFor(order.Status),
                includeLines
                    ? order.Lines.OrderBy(line => line.Id).Select(line => new AuditLineResponse(
                        line.Id, line.MaterialId, line.OfficeSupplyId, line.DepartmentId,
                        line.DepartmentId is { } dept ? departments.GetValueOrDefault(dept) : null, line.ItemKey, line.Description, line.UnitOfMeasure,
                        blind ? null : line.SystemQuantity, line.CountedQuantity, blind ? null : line.Difference, line.FindingText, line.CountedByUserId,
                        line.CountedAtUtc, line.FindingId, line.FindingId is { } finding ? findingFolios.GetValueOrDefault(finding) : null,
                        line.AdjustedQuantity)).ToList()
                    : null);
        }).ToList();
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
