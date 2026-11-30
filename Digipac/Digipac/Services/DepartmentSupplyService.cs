using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public static class OfficeSupplyRequestActions
{
    public const string Approve = "approve";
    public const string Reject = "reject";
    public const string Fulfill = "fulfill";
    public const string Cancel = "cancel";
}

/// <summary>
/// Insumos de oficina por departamento (Etapa 4): cada departamento tiene su existencia con mínimo («hace falta»), punto de
/// reorden («por agotarse») y nivel objetivo; consume lo suyo y se resurte desde la existencia general de su sucursal con
/// solicitudes (manuales o generadas por la revisión diaria). El encargado recibe los avisos.
/// </summary>
public sealed class DepartmentSupplyService(AppDbContext db, ICurrentUser currentUser, INotificationService notifications)
{
    public const string NotificationEntity = "Department";
    public const string RequestEntity = "OfficeSupplyRequest";
    public const string Module = "OfficeSupplies";

    private static readonly IReadOnlyDictionary<string, string> StatusLabels = new Dictionary<string, string>
    {
        ["Out"] = "Agotado", ["Missing"] = "Hace falta", ["Low"] = "Por agotarse", ["Ok"] = "Suficiente",
    };

    private static readonly IReadOnlyDictionary<string, string> RequestLabels = new Dictionary<string, string>
    {
        [OfficeSupplyRequestStatuses.Requested] = "Solicitada",
        [OfficeSupplyRequestStatuses.Approved] = "Aprobada",
        [OfficeSupplyRequestStatuses.PartiallyFulfilled] = "Surtida parcial",
        [OfficeSupplyRequestStatuses.Fulfilled] = "Surtida",
        [OfficeSupplyRequestStatuses.Rejected] = "Rechazada",
        [OfficeSupplyRequestStatuses.Cancelled] = "Cancelada",
    };

    // ---- Departamentos

    public async Task<IReadOnlyList<DepartmentResponse>> ListAsync(IReadOnlyCollection<int>? warehouseIds, bool includeInactive, CancellationToken cancellationToken)
    {
        var query = db.Departments.AsNoTracking().AsQueryable();
        if (warehouseIds is not null) query = query.Where(item => warehouseIds.Contains(item.WarehouseId));
        if (!includeInactive) query = query.Where(item => item.IsActive);
        var departments = await query.OrderBy(item => item.WarehouseId).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        return await ToResponsesAsync(departments, cancellationToken);
    }

    public async Task<IReadOnlyList<DepartmentResponse>> ManagedByAsync(string userId, CancellationToken cancellationToken)
    {
        var departments = await db.Departments.AsNoTracking().Where(item => item.ManagerUserId == userId && item.IsActive)
            .OrderBy(item => item.Name).ToListAsync(cancellationToken);
        return await ToResponsesAsync(departments, cancellationToken);
    }

    public async Task<Department> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Departments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new NotFoundException($"No existe el departamento #{id}.", "department.not_found");

    public async Task<DepartmentResponse> SaveAsync(int? id, SaveDepartmentRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (!await db.Warehouses.AnyAsync(item => item.Id == request.WarehouseId && item.IsActive, cancellationToken))
        {
            throw new BadRequestException("La sucursal no existe o está inactiva.", "department.invalid_warehouse");
        }

        if (await db.Departments.AnyAsync(item => item.WarehouseId == request.WarehouseId && item.Code == code && item.Id != (id ?? 0), cancellationToken))
        {
            throw new ConflictException($"La sucursal ya tiene un departamento con la clave {code}.", "department.duplicate_code");
        }

        var manager = string.IsNullOrWhiteSpace(request.ManagerUserId) ? null : request.ManagerUserId.Trim();
        if (manager is not null && !await db.AuthUsers.AnyAsync(user => user.Id == manager && user.IsActive, cancellationToken))
        {
            throw new BadRequestException("El encargado debe ser un usuario activo.", "department.invalid_manager");
        }

        Department department;
        if (id is { } existing)
        {
            department = await db.Departments.FirstOrDefaultAsync(item => item.Id == existing, cancellationToken)
                         ?? throw new NotFoundException($"No existe el departamento #{existing}.", "department.not_found");
            if (department.WarehouseId != request.WarehouseId &&
                await db.OfficeSupplyStocks.AnyAsync(item => item.DepartmentId == existing && item.Quantity != 0, cancellationToken))
            {
                throw new BusinessRuleException("El departamento tiene insumos: no se puede cambiar de sucursal.", "department.has_stock");
            }
        }
        else
        {
            department = new Department { CreatedAtUtc = DateTime.UtcNow };
            db.Departments.Add(department);
        }

        department.Code = code;
        department.Name = request.Name.Trim();
        department.WarehouseId = request.WarehouseId;
        department.ManagerUserId = manager;
        department.IsActive = request.IsActive;
        department.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return (await ToResponsesAsync([department], cancellationToken))[0];
    }

    /// <summary>Usuarios activos que pueden ser encargados (de la sucursal o globales).</summary>
    public async Task<IReadOnlyList<DepartmentManagerCandidate>> CandidatesAsync(int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.AuthUsers.AsNoTracking().Where(user => user.IsActive);
        if (warehouseId is { } id) query = query.Where(user => user.WarehouseId == id || user.WarehouseId == null);
        return await query.OrderBy(user => user.Username)
            .Select(user => new DepartmentManagerCandidate(user.Id, user.Username, user.Role, user.WarehouseId))
            .ToListAsync(cancellationToken);
    }

    // ---- Existencia del departamento

    public async Task<DepartmentSupplyResponse> StockAsync(int departmentId, CancellationToken cancellationToken)
    {
        var department = await FindAsync(departmentId, cancellationToken);
        var rows = await RowsAsync(department, cancellationToken);
        return new DepartmentSupplyResponse((await ToResponsesAsync([department], cancellationToken))[0], rows);
    }

    public async Task<DepartmentSupplyResponse> SaveLevelsAsync(int departmentId, SaveDepartmentSupplyLevelsRequest request, CancellationToken cancellationToken)
    {
        var department = await FindAsync(departmentId, cancellationToken);
        var supply = await db.OfficeSupplies.FirstOrDefaultAsync(item => item.Id == request.OfficeSupplyId && item.IsActive, cancellationToken)
                     ?? throw new BadRequestException("El insumo no existe o está inactivo.", "office_supply.not_found");

        if (request.ReorderPoint > 0 && request.ReorderPoint < request.MinimumQuantity)
        {
            throw new BadRequestException("El punto de reorden debe ser mayor o igual al mínimo.", "department.invalid_levels");
        }

        var stock = await GetOrCreateDepartmentStockAsync(department, supply, cancellationToken);
        stock.MinimumQuantity = request.MinimumQuantity;
        stock.ReorderPoint = request.ReorderPoint;
        stock.TargetQuantity = request.TargetQuantity;
        stock.Location = string.IsNullOrWhiteSpace(request.Location) ? null : request.Location.Trim();
        stock.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await StockAsync(departmentId, cancellationToken);
    }

    /// <summary>Consumo del departamento (salida por uso).</summary>
    public async Task<DepartmentSupplyResponse> ConsumeAsync(int departmentId, ConsumeDepartmentSupplyRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var department = await FindAsync(departmentId, cancellationToken);
        var supply = await db.OfficeSupplies.FirstOrDefaultAsync(item => item.Id == request.OfficeSupplyId, cancellationToken)
                     ?? throw new NotFoundException("El insumo no existe.", "office_supply.not_found");
        var stock = await db.OfficeSupplyStocks.FirstOrDefaultAsync(
            item => item.OfficeSupplyId == supply.Id && item.DepartmentId == departmentId, cancellationToken);
        var quantity = Math.Round(request.Quantity, 3);

        if (stock is null || stock.Quantity < quantity)
        {
            throw new BusinessRuleException(
                $"{department.Name} solo tiene {stock?.Quantity ?? 0m:0.###} {supply.UnitOfMeasure} de {supply.Name}.", "office_supply.insufficient");
        }

        stock.Quantity -= quantity;
        stock.UpdatedAtUtc = DateTime.UtcNow;
        supply.Quantity -= quantity;
        supply.UpdatedAtUtc = DateTime.UtcNow;
        AddMovement(supply.Id, OfficeSupplyMovementTypes.Issue, quantity, stock, department, null, userId,
            string.IsNullOrWhiteSpace(request.Notes) ? "Consumo del departamento" : request.Notes.Trim());
        await db.SaveChangesAsync(cancellationToken);
        return await StockAsync(departmentId, cancellationToken);
    }

    // ---- Solicitudes de resurtimiento

    public async Task<IReadOnlyList<OfficeSupplyRequestResponse>> ListRequestsAsync(
        IReadOnlyCollection<int>? warehouseIds, int? departmentId, bool openOnly, CancellationToken cancellationToken)
    {
        var query = db.OfficeSupplyRequests.AsNoTracking().Include(item => item.Lines).AsQueryable();
        if (warehouseIds is not null) query = query.Where(item => warehouseIds.Contains(item.WarehouseId));
        if (departmentId is { } id) query = query.Where(item => item.DepartmentId == id);
        if (openOnly) query = query.Where(item => OfficeSupplyRequestStatuses.Open.Contains(item.Status));
        var requests = await query.OrderByDescending(item => item.CreatedAtUtc).Take(200).ToListAsync(cancellationToken);
        return await ToRequestResponsesAsync(requests, cancellationToken);
    }

    public async Task<OfficeSupplyRequestResponse> GetRequestAsync(int id, CancellationToken cancellationToken)
    {
        var request = await db.OfficeSupplyRequests.AsNoTracking().Include(item => item.Lines).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException("La solicitud de insumos no existe.", "supply_request.not_found");
        return (await ToRequestResponsesAsync([request], cancellationToken))[0];
    }

    public async Task<OfficeSupplyRequestResponse> CreateRequestAsync(CreateOfficeSupplyRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var department = await FindAsync(request.DepartmentId, cancellationToken);
        if (!department.IsActive) throw new BusinessRuleException("El departamento está inactivo.", "department.inactive");
        if (request.Lines.Count == 0) throw new BadRequestException("Agrega al menos un insumo.", "supply_request.lines_required");

        var lines = request.Lines.GroupBy(line => line.OfficeSupplyId)
            .Select(group => new OfficeSupplyRequestLine { OfficeSupplyId = group.Key, Quantity = Math.Round(group.Sum(line => line.Quantity), 3) })
            .ToList();
        var ids = lines.Select(line => line.OfficeSupplyId).ToList();
        if (await db.OfficeSupplies.CountAsync(item => ids.Contains(item.Id) && item.IsActive, cancellationToken) != ids.Count)
        {
            throw new BadRequestException("Alguno de los insumos no existe o está inactivo.", "office_supply.not_found");
        }

        var entity = new OfficeSupplyRequest
        {
            DepartmentId = department.Id, WarehouseId = department.WarehouseId, Source = OfficeSupplyRequestSources.Manual,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(), RequestedByUserId = userId,
            CreatedAtUtc = DateTime.UtcNow, Lines = lines,
        };
        db.OfficeSupplyRequests.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        await notifications.QueueWarehouseNotificationAsync(department.WarehouseId, [AppRoles.Inventory, AppRoles.Warehouse], Module, RequestEntity, entity.Id,
            $"Solicitud de insumos {entity.Folio}", $"{department.Name} pide {lines.Count} insumo(s). Revisa y surte desde la existencia general.",
            $"/inventory?tab=supplies&request={entity.Id}", userId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        return await GetRequestAsync(entity.Id, cancellationToken);
    }

    public Task<OfficeSupplyRequestResponse> ApproveRequestAsync(int id, OfficeSupplyRequestDecision decision, CancellationToken cancellationToken) =>
        DecideAsync(id, [OfficeSupplyRequestStatuses.Requested], OfficeSupplyRequestStatuses.Approved, decision.Notes, cancellationToken);

    public Task<OfficeSupplyRequestResponse> RejectRequestAsync(int id, OfficeSupplyRequestDecision decision, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(decision.Notes) || decision.Notes.Trim().Length < 5)
        {
            throw new BadRequestException("Indica el motivo del rechazo (mínimo 5 caracteres).", "supply_request.reason_required");
        }

        return DecideAsync(id, [OfficeSupplyRequestStatuses.Requested, OfficeSupplyRequestStatuses.Approved],
            OfficeSupplyRequestStatuses.Rejected, decision.Notes, cancellationToken);
    }

    public Task<OfficeSupplyRequestResponse> CancelRequestAsync(int id, OfficeSupplyRequestDecision decision, CancellationToken cancellationToken) =>
        DecideAsync(id, [OfficeSupplyRequestStatuses.Requested, OfficeSupplyRequestStatuses.Approved],
            OfficeSupplyRequestStatuses.Cancelled, decision.Notes, cancellationToken);

    /// <summary>Surte desde la existencia general de la sucursal hacia el departamento (lo que alcance; el resto queda pendiente).</summary>
    public async Task<OfficeSupplyRequestResponse> FulfillRequestAsync(int id, FulfillOfficeSupplyRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var entity = await db.OfficeSupplyRequests.Include(item => item.Lines).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                     ?? throw new NotFoundException("La solicitud de insumos no existe.", "supply_request.not_found");

        if (!OfficeSupplyRequestStatuses.Open.Contains(entity.Status))
        {
            throw new ConflictException($"La solicitud {entity.Folio} está «{RequestLabels[entity.Status]}»; no se puede surtir.", "supply_request.not_open");
        }

        var department = await FindAsync(entity.DepartmentId, cancellationToken);
        var requested = (request.Lines ?? []).ToDictionary(line => line.LineId, line => Math.Round(line.Quantity, 3));
        var moved = 0m;
        var shortages = new List<string>();

        foreach (var line in entity.Lines)
        {
            var pending = line.Quantity - line.FulfilledQuantity;
            if (pending <= 0) continue;

            var wanted = requested.TryGetValue(line.Id, out var amount) ? Math.Min(amount, pending) : pending;
            if (wanted <= 0) continue;

            var supply = await db.OfficeSupplies.FirstAsync(item => item.Id == line.OfficeSupplyId, cancellationToken);
            var general = await db.OfficeSupplyStocks.FirstOrDefaultAsync(
                item => item.OfficeSupplyId == supply.Id && item.WarehouseId == entity.WarehouseId && item.DepartmentId == null, cancellationToken);
            var available = general?.Quantity ?? 0m;
            var quantity = Math.Min(wanted, available);

            if (quantity < wanted) shortages.Add($"{supply.Name} ({available:0.###} de {wanted:0.###})");
            if (quantity <= 0) continue;

            var target = await GetOrCreateDepartmentStockAsync(department, supply, cancellationToken);
            general!.Quantity -= quantity;
            general.UpdatedAtUtc = DateTime.UtcNow;
            target.Quantity += quantity;
            target.UpdatedAtUtc = DateTime.UtcNow;

            AddMovement(supply.Id, OfficeSupplyMovementTypes.SupplyToDepartment, -quantity, general, null, entity, userId, $"Resurtido a {department.Name} ({entity.Folio})");
            AddMovement(supply.Id, OfficeSupplyMovementTypes.FromWarehouse, quantity, target, department, entity, userId, $"Resurtido desde la sucursal ({entity.Folio})");
            line.FulfilledQuantity += quantity;
            moved += quantity;
        }

        if (moved <= 0)
        {
            throw new BusinessRuleException(
                "No hay existencia general en la sucursal para surtir: " + (shortages.Count > 0 ? string.Join(", ", shortages) : "nada pendiente") +
                ". Recíbela por traspaso o entrada.", "supply_request.no_general_stock");
        }

        var complete = entity.Lines.All(line => line.FulfilledQuantity >= line.Quantity);
        entity.Status = complete ? OfficeSupplyRequestStatuses.Fulfilled : OfficeSupplyRequestStatuses.PartiallyFulfilled;
        entity.FulfilledAtUtc = complete ? DateTime.UtcNow : null;
        entity.DecidedByUserId ??= userId;
        entity.DecidedAtUtc ??= DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(request.Notes)) entity.DecisionNotes = request.Notes.Trim();

        if (department.ManagerUserId is { } manager && manager != userId)
        {
            await notifications.QueueUserNotificationAsync(manager, Module, RequestEntity, entity.Id,
                complete ? $"Insumos surtidos: {entity.Folio}" : $"Insumos surtidos en parte: {entity.Folio}",
                complete ? $"Se surtió completa la solicitud de {department.Name}."
                         : $"Se surtió una parte; falta existencia de {string.Join(", ", shortages)}.",
                $"/my-supplies?department={department.Id}", department.Code, cancellationToken);
        }

        if (complete) await notifications.CompleteOpenForEntityAsync(RequestEntity, entity.Id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return await GetRequestAsync(id, cancellationToken);
    }

    // ---- Revisión diaria: avisos al encargado y solicitudes automáticas

    /// <summary>
    /// Revisa cada departamento activo: avisa al encargado (o, sin encargado, a Inventario/Almacén de la sucursal) qué insumos
    /// hacen falta y cuáles están por agotarse, y agrega a una solicitud automática abierta lo que aún no esté pedido.
    /// No repite un aviso si el anterior del mismo departamento sigue abierto y tiene menos de 20 horas.
    /// </summary>
    public async Task<SupplyReplenishmentRunResult> RunReplenishmentAsync(CancellationToken cancellationToken)
    {
        var departments = await db.Departments.AsNoTracking().Where(item => item.IsActive).ToListAsync(cancellationToken);
        var notified = 0;
        var created = 0;
        var linesAdded = 0;
        var since = DateTime.UtcNow.AddHours(-20);

        foreach (var department in departments)
        {
            var alerts = (await RowsAsync(department, cancellationToken)).Where(row => row.Status != "Ok").ToList();
            if (alerts.Count == 0) continue;

            // Solicitud automática: solo lo que no esté ya pedido en una solicitud abierta.
            var toRequest = alerts.Where(row => row.SuggestedQuantity - row.PendingInRequests > 0).ToList();
            if (toRequest.Count > 0)
            {
                var open = await db.OfficeSupplyRequests.Include(item => item.Lines)
                    .FirstOrDefaultAsync(item => item.DepartmentId == department.Id && item.Source == OfficeSupplyRequestSources.Automatic &&
                                                 item.Status == OfficeSupplyRequestStatuses.Requested, cancellationToken);
                if (open is null)
                {
                    open = new OfficeSupplyRequest
                    {
                        DepartmentId = department.Id, WarehouseId = department.WarehouseId, Source = OfficeSupplyRequestSources.Automatic,
                        Notes = "Generada por la revisión diaria de insumos", RequestedByUserId = "sistema", CreatedAtUtc = DateTime.UtcNow,
                    };
                    db.OfficeSupplyRequests.Add(open);
                    created++;
                }

                foreach (var row in toRequest)
                {
                    var quantity = row.SuggestedQuantity - row.PendingInRequests;
                    var line = open.Lines.FirstOrDefault(item => item.OfficeSupplyId == row.OfficeSupplyId);
                    if (line is null) open.Lines.Add(new OfficeSupplyRequestLine { OfficeSupplyId = row.OfficeSupplyId, Quantity = quantity });
                    else line.Quantity += quantity;
                    linesAdded++;
                }
            }

            var recent = await db.Notifications.AsNoTracking().AnyAsync(item =>
                item.EntityType == NotificationEntity && item.EntityId == department.Id && !item.IsCompleted && item.CreatedAtUtc >= since, cancellationToken);
            if (!recent)
            {
                var missing = alerts.Where(row => row.Status is "Out" or "Missing").ToList();
                var low = alerts.Where(row => row.Status == "Low").ToList();
                var title = $"Insumos de {department.Name}: " +
                            string.Join(" · ", new[] { missing.Count > 0 ? $"{missing.Count} hacen falta" : null, low.Count > 0 ? $"{low.Count} por agotarse" : null }
                                .Where(text => text is not null));
                var message = string.Join("; ", missing.Concat(low).Take(8).Select(row =>
                    $"{row.Name}: {row.Quantity:0.###} {row.UnitOfMeasure} ({row.StatusLabel.ToLowerInvariant()}, mínimo {row.MinimumQuantity:0.###})"));
                if (alerts.Count > 8) message += $"; y {alerts.Count - 8} más";

                if (department.ManagerUserId is { } manager)
                {
                    await notifications.QueueUserNotificationAsync(manager, Module, NotificationEntity, department.Id, title, message,
                        $"/my-supplies?department={department.Id}", department.Code, cancellationToken);
                }
                else
                {
                    await notifications.QueueWarehouseNotificationAsync(department.WarehouseId, [AppRoles.Inventory, AppRoles.Warehouse], Module,
                        NotificationEntity, department.Id, title + " (sin encargado)", message, $"/my-supplies?department={department.Id}",
                        null, cancellationToken);
                }

                notified++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        return new SupplyReplenishmentRunResult(departments.Count, notified, created, linesAdded);
    }

    public static (string Status, decimal Suggested) Evaluate(decimal quantity, decimal minimum, decimal reorderPoint, decimal target)
    {
        var status = quantity <= 0 && (minimum > 0 || reorderPoint > 0) ? "Out"
            : minimum > 0 && quantity <= minimum ? "Missing"
            : reorderPoint > 0 && quantity <= reorderPoint ? "Low"
            : "Ok";
        if (status == "Ok") return (status, 0m);

        var level = target > 0 ? target : Math.Max(minimum, reorderPoint) * 2;
        return (status, Math.Max(0m, Math.Round(level - quantity, 3)));
    }

    // ---- Apoyo

    private async Task<IReadOnlyList<DepartmentSupplyRow>> RowsAsync(Department department, CancellationToken cancellationToken)
    {
        var stocks = await db.OfficeSupplyStocks.AsNoTracking().Include(item => item.OfficeSupply)
            .Where(item => item.DepartmentId == department.Id).ToListAsync(cancellationToken);
        var ids = stocks.Select(item => item.OfficeSupplyId).ToList();
        var general = await db.OfficeSupplyStocks.AsNoTracking()
            .Where(item => item.WarehouseId == department.WarehouseId && item.DepartmentId == null && ids.Contains(item.OfficeSupplyId))
            .ToDictionaryAsync(item => item.OfficeSupplyId, item => item.Quantity, cancellationToken);
        var pending = (await db.OfficeSupplyRequests.AsNoTracking()
                .Where(item => item.DepartmentId == department.Id && OfficeSupplyRequestStatuses.Open.Contains(item.Status))
                .SelectMany(item => item.Lines)
                .Select(line => new { line.OfficeSupplyId, Pending = line.Quantity - line.FulfilledQuantity })
                .ToListAsync(cancellationToken))
            .GroupBy(line => line.OfficeSupplyId)
            .ToDictionary(group => group.Key, group => group.Sum(line => line.Pending));

        return stocks.Where(item => item.OfficeSupply.IsActive).OrderBy(item => item.OfficeSupply.Category).ThenBy(item => item.OfficeSupply.Name).Select(item =>
        {
            var (status, suggested) = Evaluate(item.Quantity, item.MinimumQuantity, item.ReorderPoint, item.TargetQuantity);
            return new DepartmentSupplyRow(item.OfficeSupplyId, item.OfficeSupply.Code, item.OfficeSupply.Name, item.OfficeSupply.Category,
                item.OfficeSupply.UnitOfMeasure, item.Quantity, item.MinimumQuantity, item.ReorderPoint, item.TargetQuantity, item.Location,
                status, StatusLabels[status], suggested, general.GetValueOrDefault(item.OfficeSupplyId), Math.Max(0m, pending.GetValueOrDefault(item.OfficeSupplyId)));
        }).ToList();
    }

    private async Task<OfficeSupplyStock> GetOrCreateDepartmentStockAsync(Department department, OfficeSupply supply, CancellationToken cancellationToken)
    {
        var stock = db.OfficeSupplyStocks.Local.FirstOrDefault(item => item.OfficeSupplyId == supply.Id && item.DepartmentId == department.Id)
                    ?? await db.OfficeSupplyStocks.FirstOrDefaultAsync(item => item.OfficeSupplyId == supply.Id && item.DepartmentId == department.Id, cancellationToken);
        if (stock is not null) return stock;

        stock = new OfficeSupplyStock
        {
            OfficeSupplyId = supply.Id, WarehouseId = department.WarehouseId, DepartmentId = department.Id, UpdatedAtUtc = DateTime.UtcNow,
        };
        db.OfficeSupplyStocks.Add(stock);
        return stock;
    }

    private void AddMovement(int supplyId, string type, decimal quantity, OfficeSupplyStock stock, Department? department, OfficeSupplyRequest? request, string userId, string notes) =>
        db.OfficeSupplyMovements.Add(new OfficeSupplyMovement
        {
            OfficeSupplyId = supplyId, Type = type, Quantity = quantity, Balance = stock.Quantity, WarehouseId = stock.WarehouseId,
            DepartmentId = department?.Id ?? stock.DepartmentId, OfficeSupplyRequestId = request?.Id, Area = department?.Name,
            Notes = notes.Length <= 300 ? notes : notes[..300], UserId = userId, CreatedAtUtc = DateTime.UtcNow,
        });

    private async Task<OfficeSupplyRequestResponse> DecideAsync(
        int id, string[] allowed, string to, string? notes, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var entity = await db.OfficeSupplyRequests.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                     ?? throw new NotFoundException("La solicitud de insumos no existe.", "supply_request.not_found");
        if (!allowed.Contains(entity.Status))
        {
            throw new ConflictException($"La solicitud {entity.Folio} está «{RequestLabels[entity.Status]}»; esta acción no aplica.", "supply_request.invalid_status");
        }

        entity.Status = to;
        entity.DecidedByUserId = userId;
        entity.DecidedAtUtc = DateTime.UtcNow;
        entity.DecisionNotes = string.IsNullOrWhiteSpace(notes) ? entity.DecisionNotes : notes.Trim();
        if (to is OfficeSupplyRequestStatuses.Rejected or OfficeSupplyRequestStatuses.Cancelled)
        {
            await notifications.CompleteOpenForEntityAsync(RequestEntity, entity.Id, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetRequestAsync(id, cancellationToken);
    }

    public static IReadOnlyList<string> RequestActionsFor(string status) => status switch
    {
        OfficeSupplyRequestStatuses.Requested => [OfficeSupplyRequestActions.Approve, OfficeSupplyRequestActions.Fulfill, OfficeSupplyRequestActions.Reject, OfficeSupplyRequestActions.Cancel],
        OfficeSupplyRequestStatuses.Approved => [OfficeSupplyRequestActions.Fulfill, OfficeSupplyRequestActions.Reject, OfficeSupplyRequestActions.Cancel],
        OfficeSupplyRequestStatuses.PartiallyFulfilled => [OfficeSupplyRequestActions.Fulfill],
        _ => [],
    };

    private async Task<IReadOnlyList<DepartmentResponse>> ToResponsesAsync(IReadOnlyList<Department> departments, CancellationToken cancellationToken)
    {
        if (departments.Count == 0) return [];
        var ids = departments.Select(item => item.Id).ToList();
        var warehouseIds = departments.Select(item => item.WarehouseId).Distinct().ToList();
        var managerIds = departments.Where(item => item.ManagerUserId != null).Select(item => item.ManagerUserId!).Distinct().ToList();

        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var managers = await db.AuthUsers.AsNoTracking().Where(item => managerIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Username, cancellationToken);
        var stocks = await db.OfficeSupplyStocks.AsNoTracking().Where(item => item.DepartmentId != null && ids.Contains(item.DepartmentId.Value))
            .Select(item => new { item.DepartmentId, item.Quantity, item.MinimumQuantity, item.ReorderPoint, item.TargetQuantity }).ToListAsync(cancellationToken);
        var openRequests = (await db.OfficeSupplyRequests.AsNoTracking()
                .Where(item => ids.Contains(item.DepartmentId) && OfficeSupplyRequestStatuses.Open.Contains(item.Status))
                .Select(item => item.DepartmentId).ToListAsync(cancellationToken))
            .GroupBy(id => id).ToDictionary(group => group.Key, group => group.Count());

        return departments.Select(item =>
        {
            var statuses = stocks.Where(stock => stock.DepartmentId == item.Id)
                .Select(stock => Evaluate(stock.Quantity, stock.MinimumQuantity, stock.ReorderPoint, stock.TargetQuantity).Status).ToList();
            return new DepartmentResponse(item.Id, item.Code, item.Name, item.WarehouseId, warehouses.GetValueOrDefault(item.WarehouseId),
                item.ManagerUserId, item.ManagerUserId is { } manager ? managers.GetValueOrDefault(manager) : null, item.IsActive,
                statuses.Count, statuses.Count(status => status is "Out" or "Missing"), statuses.Count(status => status == "Low"),
                openRequests.GetValueOrDefault(item.Id));
        }).ToList();
    }

    private async Task<IReadOnlyList<OfficeSupplyRequestResponse>> ToRequestResponsesAsync(IReadOnlyList<OfficeSupplyRequest> requests, CancellationToken cancellationToken)
    {
        if (requests.Count == 0) return [];
        var departmentIds = requests.Select(item => item.DepartmentId).Distinct().ToList();
        var warehouseIds = requests.Select(item => item.WarehouseId).Distinct().ToList();
        var supplyIds = requests.SelectMany(item => item.Lines).Select(line => line.OfficeSupplyId).Distinct().ToList();

        var departments = await db.Departments.AsNoTracking().Where(item => departmentIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var supplies = await db.OfficeSupplies.AsNoTracking().Where(item => supplyIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Code, item.Name, item.UnitOfMeasure }).ToDictionaryAsync(item => item.Id, cancellationToken);
        var general = await db.OfficeSupplyStocks.AsNoTracking()
            .Where(item => item.DepartmentId == null && warehouseIds.Contains(item.WarehouseId) && supplyIds.Contains(item.OfficeSupplyId))
            .Select(item => new { item.WarehouseId, item.OfficeSupplyId, item.Quantity }).ToListAsync(cancellationToken);

        return requests.Select(item => new OfficeSupplyRequestResponse(
            item.Id, item.Folio, item.DepartmentId, departments.GetValueOrDefault(item.DepartmentId), item.WarehouseId, warehouses.GetValueOrDefault(item.WarehouseId),
            item.Status, RequestLabels[item.Status], item.Source, item.Notes, item.RequestedByUserId, item.CreatedAtUtc, item.DecidedByUserId,
            item.DecidedAtUtc, item.DecisionNotes, item.FulfilledAtUtc,
            item.Lines.OrderBy(line => line.Id).Select(line =>
            {
                var supply = supplies.GetValueOrDefault(line.OfficeSupplyId);
                var available = general.FirstOrDefault(stock => stock.WarehouseId == item.WarehouseId && stock.OfficeSupplyId == line.OfficeSupplyId)?.Quantity ?? 0m;
                return new OfficeSupplyRequestLineResponse(line.Id, line.OfficeSupplyId, supply?.Code, supply?.Name, supply?.UnitOfMeasure,
                    line.Quantity, line.FulfilledQuantity, Math.Max(0m, line.Quantity - line.FulfilledQuantity), available);
            }).ToList(),
            RequestActionsFor(item.Status))).ToList();
    }
}
