using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public static class WarehouseTransferActions
{
    public const string Approve = "approve";
    public const string Ship = "ship";
    public const string Receive = "receive";
    public const string Cancel = "cancel";
}

/// <summary>
/// Traspasos entre almacenes/sucursales de mercancía (kárdex) e insumos de oficina (EXISTENCIASINSUMOS):
/// Solicitado → Aprobado → Despachado (en tránsito) → Recibido, o Cancelado antes de despachar.
/// <list type="bullet">
/// <item>Al solicitar, aprobar y despachar se valida la existencia disponible del almacén origen.</item>
/// <item>Al despachar sale del origen y ya es inventario del destino «en tránsito» (no se vende).</item>
/// <item>Al confirmar la entrada se registra lo que realmente llegó; una diferencia se ajusta en el momento y levanta
/// un hallazgo ligado al traspaso para su investigación.</item>
/// </list>
/// </summary>
public sealed class WarehouseTransferService(
    AppDbContext db,
    ICurrentUser currentUser,
    InventoryPostingService posting,
    SalesReservationService reservations,
    INotificationService notifications)
{
    public const string NotificationEntity = "WarehouseTransfer";

    private static readonly string[] WarehouseRoles = [AppRoles.Inventory, AppRoles.Warehouse];

    private static readonly IReadOnlyDictionary<WarehouseTransferStatus, string> StatusLabels = new Dictionary<WarehouseTransferStatus, string>
    {
        [WarehouseTransferStatus.Requested] = "solicitado",
        [WarehouseTransferStatus.Approved] = "aprobado",
        [WarehouseTransferStatus.InTransit] = "en tránsito",
        [WarehouseTransferStatus.Received] = "recibido",
        [WarehouseTransferStatus.Cancelled] = "cancelado"
    };

    // ---- Consulta

    public async Task<IReadOnlyList<WarehouseTransferResponse>> ListAsync(
        WarehouseTransferStatus? status, CancellationToken cancellationToken, string? kind = null)
    {
        var query = db.WarehouseTransfers.AsNoTracking().Include(item => item.Lines).AsQueryable();
        if (status is { } value) query = query.Where(item => item.Status == value);
        if (!string.IsNullOrWhiteSpace(kind)) query = query.Where(item => item.Kind == kind);

        var transfers = await query
            .OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id)
            .Take(200)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var warehouses = await WarehouseNamesAsync(
            transfers.SelectMany(item => new[] { item.SourceWarehouseId, item.DestinationWarehouseId }), cancellationToken);

        return transfers.Select(item => ToResponse(item, warehouses, null)).ToList();
    }

    public async Task<WarehouseTransferResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var transfer = await db.WarehouseTransfers.AsNoTracking().Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new NotFoundException("El traspaso no existe.", "transfer.not_found");

        var warehouses = await WarehouseNamesAsync([transfer.SourceWarehouseId, transfer.DestinationWarehouseId], cancellationToken);
        var findings = await db.InventoryFindings.AsNoTracking()
            .Where(item => item.Source == InventoryFindingSources.Transfer && item.SourceId == id)
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);

        return ToResponse(transfer, warehouses, findings);
    }

    // ---- Solicitud manual

    public async Task<WarehouseTransferResponse> CreateAsync(CreateWarehouseTransferRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var kind = request.Kind == WarehouseTransferKinds.OfficeSupply ? WarehouseTransferKinds.OfficeSupply : WarehouseTransferKinds.Inventory;

        if (request.SourceWarehouseId == request.DestinationWarehouseId)
        {
            throw new BadRequestException("El almacén origen y el destino deben ser distintos.", "transfer.same_warehouse");
        }

        if (request.Lines.Count == 0)
        {
            throw new BadRequestException("Agrega al menos una partida.", "transfer.lines_required");
        }

        await EnsureWarehousesActiveAsync(request.SourceWarehouseId, request.DestinationWarehouseId, cancellationToken);

        var transfer = new WarehouseTransfer
        {
            Folio = $"TMP-{Guid.NewGuid():N}"[..30],
            Kind = kind,
            SourceWarehouseId = request.SourceWarehouseId,
            DestinationWarehouseId = request.DestinationWarehouseId,
            Status = WarehouseTransferStatus.Requested,
            RequestedByUserId = userId,
            CreatedAtUtc = DateTime.UtcNow,
            Notes = Clean(request.Notes),
        };

        if (kind == WarehouseTransferKinds.Inventory)
        {
            if (request.Lines.Any(line => line.MaterialId is null))
            {
                throw new BadRequestException("Cada partida del traspaso de mercancía debe indicar el material.", "transfer.material_required");
            }

            var grouped = request.Lines.GroupBy(line => line.MaterialId!.Value).Select(group => (Id: group.Key, Quantity: group.Sum(line => line.Quantity)));
            foreach (var (materialId, quantity) in grouped)
            {
                var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(item => item.Id == materialId && item.IsActive, cancellationToken)
                               ?? throw new BadRequestException($"El material #{materialId} no existe o está inactivo.", "transfer.material_invalid");
                if (material.IsInventoryTracked)
                {
                    await EnsureMaterialAvailableAsync(request.SourceWarehouseId, material, Math.Round(quantity, 3), cancellationToken);
                }

                transfer.Lines.Add(new WarehouseTransferLine
                {
                    MaterialId = material.Id, PartNumber = material.PartNumber, Description = material.Description, Quantity = Math.Round(quantity, 3),
                });
            }
        }
        else
        {
            if (request.Lines.Any(line => line.OfficeSupplyId is null))
            {
                throw new BadRequestException("Cada partida del traspaso de insumos debe indicar el insumo.", "transfer.supply_required");
            }

            var grouped = request.Lines.GroupBy(line => line.OfficeSupplyId!.Value).Select(group => (Id: group.Key, Quantity: group.Sum(line => line.Quantity)));
            foreach (var (supplyId, quantity) in grouped)
            {
                var supply = await db.OfficeSupplies.AsNoTracking().FirstOrDefaultAsync(item => item.Id == supplyId && item.IsActive, cancellationToken)
                             ?? throw new BadRequestException($"El insumo #{supplyId} no existe o está inactivo.", "transfer.supply_invalid");
                await EnsureSupplyAvailableAsync(request.SourceWarehouseId, supply, Math.Round(quantity, 3), cancellationToken);

                transfer.Lines.Add(new WarehouseTransferLine
                {
                    OfficeSupplyId = supply.Id, PartNumber = supply.Code, Description = supply.Name, Quantity = Math.Round(quantity, 3),
                });
            }
        }

        await using (var transaction = await BeginAsync(cancellationToken))
        {
            db.WarehouseTransfers.Add(transfer);
            await db.SaveChangesAsync(cancellationToken);

            transfer.Folio = await db.BuildFolioAsync(transfer.SourceWarehouseId,
                kind == WarehouseTransferKinds.OfficeSupply ? FolioTypes.OfficeSupplyTransfer : FolioTypes.WarehouseTransfer, transfer.Id, cancellationToken);

            await notifications.QueueWarehouseNotificationAsync(transfer.SourceWarehouseId, WarehouseRoles, "Inventory", NotificationEntity, transfer.Id,
                $"Traspaso {transfer.Folio} por aprobar",
                $"{await WarehouseNameAsync(transfer.DestinationWarehouseId, cancellationToken)} solicita {transfer.Lines.Count} partida(s). Revisa existencia, aprueba y despacha.",
                $"/inventory?tab=transfers&id={transfer.Id}", userId, cancellationToken);

            await db.SaveChangesAsync(cancellationToken);
            await CommitAsync(transaction, cancellationToken);
        }

        await notifications.PublishPendingAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return await GetAsync(transfer.Id, cancellationToken);
    }

    // ---- Aprobación (almacén origen)

    public async Task<WarehouseTransferResponse> ApproveAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using (var transaction = await BeginAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);
            var transfer = await LoadTrackedAsync(id, cancellationToken);

            if (transfer.Status != WarehouseTransferStatus.Requested)
            {
                throw new ConflictException(
                    $"El traspaso {transfer.Folio} está {StatusLabels[transfer.Status]}; solo se aprueban traspasos solicitados.",
                    "transfer.not_requested");
            }

            await EnsureWarehousesActiveAsync(transfer.SourceWarehouseId, transfer.DestinationWarehouseId, cancellationToken);
            await EnsureLinesAvailableAsync(transfer, cancellationToken);

            transfer.Status = WarehouseTransferStatus.Approved;
            transfer.ApprovedByUserId = userId;
            transfer.ApprovedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await CommitAsync(transaction, cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    // ---- Salida del origen: el material pasa a ser inventario del destino «en tránsito»

    public async Task<WarehouseTransferResponse> ShipAsync(int id, ProcurementNotesRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using (var transaction = await BeginAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);
            var transfer = await LoadTrackedAsync(id, cancellationToken);

            if (transfer.Status != WarehouseTransferStatus.Approved)
            {
                throw new ConflictException(
                    transfer.Status == WarehouseTransferStatus.Requested
                        ? $"El traspaso {transfer.Folio} debe aprobarse antes de despacharlo."
                        : $"El traspaso {transfer.Folio} está {StatusLabels[transfer.Status]}; no se puede despachar.",
                    "transfer.not_shippable");
            }

            await EnsureWarehousesActiveAsync(transfer.SourceWarehouseId, transfer.DestinationWarehouseId, cancellationToken);
            await ShipLinesAsync(transfer, userId, Clean(request.Notes), cancellationToken);

            await notifications.QueueWarehouseNotificationAsync(transfer.DestinationWarehouseId, WarehouseRoles, "Inventory", NotificationEntity, transfer.Id,
                $"Traspaso {transfer.Folio} en camino",
                $"Salió de {await WarehouseNameAsync(transfer.SourceWarehouseId, cancellationToken)} con {transfer.Lines.Count} partida(s). " +
                "Ya es inventario de tu almacén en tránsito: cuenta lo que llegue y confirma la entrada.",
                $"/inventory?tab=transfers&id={transfer.Id}", userId, cancellationToken);

            await db.SaveChangesAsync(cancellationToken);
            await CommitAsync(transaction, cancellationToken);
        }

        await notifications.PublishPendingAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    // ---- Entrada confirmada en el destino

    public Task<WarehouseTransferResponse> ReceiveAsync(int id, ProcurementNotesRequest request, CancellationToken cancellationToken) =>
        ReceiveAsync(id, new ReceiveWarehouseTransferRequest { Notes = request.Notes }, cancellationToken);

    public async Task<WarehouseTransferResponse> ReceiveAsync(int id, ReceiveWarehouseTransferRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var notes = Clean(request.Notes);
        var discrepancies = 0;

        await using (var transaction = await BeginAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);
            var transfer = await LoadTrackedAsync(id, cancellationToken);

            if (transfer.Status is not (WarehouseTransferStatus.Approved or WarehouseTransferStatus.InTransit))
            {
                throw new ConflictException(
                    transfer.Status == WarehouseTransferStatus.Requested
                        ? $"El traspaso {transfer.Folio} debe aprobarse antes de recibirlo."
                        : $"El traspaso {transfer.Folio} está {StatusLabels[transfer.Status]}; no se puede recibir.",
                    "transfer.not_receivable");
            }

            await EnsureWarehousesActiveAsync(transfer.SourceWarehouseId, transfer.DestinationWarehouseId, cancellationToken);

            var received = (request.Lines ?? []).GroupBy(line => line.LineId).ToDictionary(group => group.Key, group => group.Last());
            var unknown = received.Keys.Where(lineId => transfer.Lines.All(line => line.Id != lineId)).ToList();
            if (unknown.Count > 0)
            {
                throw new BadRequestException($"La partida {unknown[0]} no pertenece al traspaso {transfer.Folio}.", "transfer.unknown_line");
            }

            // Compatibilidad: un traspaso aprobado que nunca se despachó sale y entra en el mismo paso.
            if (transfer.Status == WarehouseTransferStatus.Approved)
            {
                await ShipLinesAsync(transfer, userId, notes, cancellationToken);
            }

            foreach (var line in transfer.Lines)
            {
                var shipped = line.ShippedQuantity ?? line.Quantity;
                var entry = received.GetValueOrDefault(line.Id);
                var arrived = entry is null ? shipped : Math.Round(entry.ReceivedQuantity, 3);
                line.ReceivedQuantity = arrived;

                if (transfer.Kind == WarehouseTransferKinds.OfficeSupply)
                {
                    await ReceiveSupplyLineAsync(transfer, line, shipped, arrived, userId, notes, cancellationToken);
                }
                else
                {
                    await ReceiveMaterialLineAsync(transfer, line, shipped, arrived, userId, notes, cancellationToken);
                }

                if (arrived != shipped)
                {
                    discrepancies++;
                    line.DiscrepancyNotes = Truncate(Clean(entry?.Notes) ?? (arrived < shipped ? "Faltante al recibir" : "Sobrante al recibir"), 500);
                    AddFinding(transfer, line, shipped, arrived, userId, Clean(entry?.Notes) ?? notes);
                }
            }

            transfer.Status = WarehouseTransferStatus.Received;
            transfer.ReceivedByUserId = userId;
            transfer.ReceivedAtUtc = DateTime.UtcNow;
            transfer.HasDiscrepancies = discrepancies > 0;

            await notifications.CompleteOpenForEntityAsync(NotificationEntity, transfer.Id, cancellationToken);

            if (discrepancies > 0)
            {
                await notifications.QueueWarehouseNotificationAsync(transfer.SourceWarehouseId, WarehouseRoles, "Inventory", NotificationEntity, transfer.Id,
                    $"Traspaso {transfer.Folio} recibido con diferencias",
                    $"{await WarehouseNameAsync(transfer.DestinationWarehouseId, cancellationToken)} confirmó la entrada con {discrepancies} partida(s) " +
                    "diferentes a lo despachado. Se levantó un hallazgo para su investigación.",
                    $"/inventory?tab=transfers&id={transfer.Id}", userId, cancellationToken);
            }

            await db.SaveChangesAsync(cancellationToken);
            await CommitAsync(transaction, cancellationToken);
        }

        await notifications.PublishPendingAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    // ---- Cancelación (antes de despachar)

    public async Task<WarehouseTransferResponse> CancelAsync(int id, CancelWarehouseTransferRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using (var transaction = await BeginAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);
            var transfer = await LoadTrackedAsync(id, cancellationToken);

            if (transfer.Status is not (WarehouseTransferStatus.Requested or WarehouseTransferStatus.Approved))
            {
                throw new ConflictException(
                    $"El traspaso {transfer.Folio} está {StatusLabels[transfer.Status]}; solo se cancela antes de despacharlo.", "transfer.not_cancellable");
            }

            if (transfer.DeliveryOrderId is not null)
            {
                throw new BusinessRuleException(
                    $"El traspaso {transfer.Folio} surte un pedido: cancela o modifica el pedido para liberar su apartado.", "transfer.linked_to_order");
            }

            transfer.Status = WarehouseTransferStatus.Cancelled;
            transfer.CancelledByUserId = userId;
            transfer.CancelledAtUtc = DateTime.UtcNow;
            transfer.CancellationReason = Truncate(request.Reason.Trim(), 500);

            await notifications.CompleteOpenForEntityAsync(NotificationEntity, transfer.Id, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await CommitAsync(transaction, cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    public static IReadOnlyList<string> ActionsFor(WarehouseTransferStatus status, bool linkedToOrder) => status switch
    {
        WarehouseTransferStatus.Requested => linkedToOrder ? [WarehouseTransferActions.Approve] : [WarehouseTransferActions.Approve, WarehouseTransferActions.Cancel],
        WarehouseTransferStatus.Approved => linkedToOrder ? [WarehouseTransferActions.Ship] : [WarehouseTransferActions.Ship, WarehouseTransferActions.Cancel],
        WarehouseTransferStatus.InTransit => [WarehouseTransferActions.Receive],
        _ => [],
    };

    // ---- Salida

    private async Task ShipLinesAsync(WarehouseTransfer transfer, string userId, string? notes, CancellationToken cancellationToken)
    {
        foreach (var line in transfer.Lines)
        {
            if (transfer.Kind == WarehouseTransferKinds.OfficeSupply)
            {
                await ShipSupplyLineAsync(transfer, line, userId, notes, cancellationToken);
            }
            else
            {
                await ShipMaterialLineAsync(transfer, line, userId, notes, cancellationToken);
            }

            line.ShippedQuantity = line.Quantity;
        }

        transfer.Status = WarehouseTransferStatus.InTransit;
        transfer.ShippedByUserId = userId;
        transfer.ShippedAtUtc = DateTime.UtcNow;
    }

    private async Task ShipMaterialLineAsync(WarehouseTransfer transfer, WarehouseTransferLine line, string userId, string? notes, CancellationToken cancellationToken)
    {
        var material = await posting.ResolveMaterialAsync(line.MaterialId, line.PartNumber, $"línea {line.Id} de {transfer.Folio}", cancellationToken);
        line.MaterialId = material.Id;

        if (!material.IsInventoryTracked)
        {
            return;
        }

        var source = await posting.FindStockAsync(transfer.SourceWarehouseId, material.Id, cancellationToken)
            ?? throw new BusinessRuleException(
                $"El almacén origen no tiene existencia registrada de \"{material.Description}\".", "transfer.source_without_stock");

        // La reserva del pedido viaja con el material: sale del origen y se vuelve a apartar al confirmar la entrada.
        if (transfer.DeliveryOrderId is { } orderId)
        {
            var pendingAtSource = (await reservations.GetPendingAsync(orderId, cancellationToken))
                .Where(item => item.WarehouseId == transfer.SourceWarehouseId && item.MaterialId == material.Id)
                .Sum(item => item.Pending);
            var moved = Math.Min(pendingAtSource, line.Quantity);

            if (moved > 0)
            {
                posting.ReleaseReservation(source, moved,
                    MovementReference.ForOrder(orderId, userId, $"Reserva trasladada por el traspaso {transfer.Folio}"));
            }
        }

        var unitCost = source.AverageUnitCost;
        posting.Issue(source, line.Quantity, InventoryMovementType.TransferOut, fromReserved: false,
            MovementReference.ForTransfer(transfer.Id, userId, notes ?? $"Salida por traspaso {transfer.Folio}"));

        var destination = await posting.GetOrCreateStockAsync(transfer.DestinationWarehouseId, material.Id, unitCost, cancellationToken);
        posting.ShipInTransit(destination, line.Quantity, unitCost,
            MovementReference.ForTransfer(transfer.Id, userId, $"En tránsito desde el origen por {transfer.Folio}"));
        line.UnitCost = unitCost;
    }

    private async Task ShipSupplyLineAsync(WarehouseTransfer transfer, WarehouseTransferLine line, string userId, string? notes, CancellationToken cancellationToken)
    {
        var supply = await db.OfficeSupplies.FirstOrDefaultAsync(item => item.Id == line.OfficeSupplyId, cancellationToken)
                     ?? throw new BusinessRuleException($"El insumo de la línea {line.Id} ya no existe.", "transfer.supply_invalid");
        var source = await FindSupplyStockAsync(supply.Id, transfer.SourceWarehouseId, cancellationToken);

        if (source is null || source.Quantity < line.Quantity)
        {
            throw new BusinessRuleException(
                $"El almacén origen solo tiene {source?.Quantity ?? 0m:0.###} {supply.UnitOfMeasure} de {supply.Name}; se requieren {line.Quantity:0.###}.",
                "transfer.insufficient_supply");
        }

        source.Quantity -= line.Quantity;
        source.UpdatedAtUtc = DateTime.UtcNow;
        AddSupplyMovement(supply, source, OfficeSupplyMovementTypes.TransferOut, -line.Quantity, transfer, userId, notes ?? $"Salida por traspaso {transfer.Folio}");

        var destination = await GetOrCreateSupplyStockAsync(supply, transfer.DestinationWarehouseId, cancellationToken);
        destination.QuantityInTransit += line.Quantity;
        destination.UpdatedAtUtc = DateTime.UtcNow;
    }

    // ---- Entrada

    private async Task ReceiveMaterialLineAsync(
        WarehouseTransfer transfer, WarehouseTransferLine line, decimal shipped, decimal arrived, string userId, string? notes, CancellationToken cancellationToken)
    {
        var material = await posting.ResolveMaterialAsync(line.MaterialId, line.PartNumber, $"línea {line.Id} de {transfer.Folio}", cancellationToken);
        if (!material.IsInventoryTracked)
        {
            return;
        }

        var unitCost = line.UnitCost ?? 0m;
        var destination = await posting.GetOrCreateStockAsync(transfer.DestinationWarehouseId, material.Id, unitCost, cancellationToken);

        if (shipped > 0)
        {
            posting.CloseInTransit(destination, shipped, MovementReference.ForTransfer(transfer.Id, userId, $"Llegó el traspaso {transfer.Folio}"));
        }

        if (arrived > 0)
        {
            posting.Receive(destination, arrived, unitCost, InventoryMovementType.TransferIn,
                MovementReference.ForTransfer(transfer.Id, userId,
                    notes ?? (arrived == shipped ? $"Entrada por traspaso {transfer.Folio}" : $"Entrada real por traspaso {transfer.Folio} (despachado {shipped:0.###})")));
        }

        if (transfer.DeliveryOrderId is { } orderId && Math.Min(arrived, shipped) > 0)
        {
            reservations.Reserve(destination, Math.Min(arrived, shipped), orderId, userId, $"Reserva recibida por el traspaso {transfer.Folio}");
        }
    }

    private async Task ReceiveSupplyLineAsync(
        WarehouseTransfer transfer, WarehouseTransferLine line, decimal shipped, decimal arrived, string userId, string? notes, CancellationToken cancellationToken)
    {
        var supply = await db.OfficeSupplies.FirstOrDefaultAsync(item => item.Id == line.OfficeSupplyId, cancellationToken)
                     ?? throw new BusinessRuleException($"El insumo de la línea {line.Id} ya no existe.", "transfer.supply_invalid");
        var destination = await GetOrCreateSupplyStockAsync(supply, transfer.DestinationWarehouseId, cancellationToken);

        destination.QuantityInTransit = Math.Max(0m, destination.QuantityInTransit - shipped);
        destination.Quantity += arrived;
        destination.UpdatedAtUtc = DateTime.UtcNow;
        AddSupplyMovement(supply, destination, OfficeSupplyMovementTypes.TransferIn, arrived, transfer, userId,
            notes ?? (arrived == shipped ? $"Entrada por traspaso {transfer.Folio}" : $"Entrada real por traspaso {transfer.Folio} (despachado {shipped:0.###})"));

        // El total del insumo incluye lo que viaja; solo la diferencia lo cambia.
        supply.Quantity += arrived - shipped;
        supply.UpdatedAtUtc = DateTime.UtcNow;
    }

    private void AddFinding(WarehouseTransfer transfer, WarehouseTransferLine line, decimal shipped, decimal arrived, string userId, string? notes)
    {
        var difference = arrived - shipped;
        var ratio = shipped == 0 ? 1m : Math.Abs(difference) / shipped;
        var kind = difference < 0 ? "Faltante" : "Sobrante";

        db.InventoryFindings.Add(new InventoryFinding
        {
            WarehouseId = transfer.DestinationWarehouseId,
            Scope = transfer.Kind == WarehouseTransferKinds.OfficeSupply ? InventoryFindingScopes.OfficeSupply : InventoryFindingScopes.Inventory,
            Source = InventoryFindingSources.Transfer,
            SourceId = transfer.Id,
            SourceFolio = transfer.Folio,
            MaterialId = line.MaterialId,
            OfficeSupplyId = line.OfficeSupplyId,
            ExpectedQuantity = shipped,
            ActualQuantity = arrived,
            Difference = difference,
            Severity = ratio >= 0.10m ? InventoryFindingSeverities.High : InventoryFindingSeverities.Medium,
            Title = Truncate($"{kind} en traspaso {transfer.Folio}: {line.PartNumber} {Math.Abs(difference):0.###}", 200),
            Description = Truncate(
                $"Despachado {shipped:0.###}, recibido {arrived:0.###} de {line.Description} (partida {line.Id}). " +
                "La entrada se registró con lo recibido; investigar el origen de la diferencia." +
                (string.IsNullOrWhiteSpace(notes) ? string.Empty : $" Notas de recepción: {notes.Trim()}"), 2000),
            Status = InventoryFindingStatuses.Open,
            CreatedByUserId = userId,
            CreatedAtUtc = DateTime.UtcNow,
        });
    }

    // ---- Validación de existencia del almacén origen

    private async Task EnsureLinesAvailableAsync(WarehouseTransfer transfer, CancellationToken cancellationToken)
    {
        // Los traspasos de venta ya tienen su material apartado en el origen.
        if (transfer.DeliveryOrderId is not null) return;

        foreach (var line in transfer.Lines)
        {
            if (transfer.Kind == WarehouseTransferKinds.OfficeSupply)
            {
                var supply = await db.OfficeSupplies.AsNoTracking().FirstAsync(item => item.Id == line.OfficeSupplyId, cancellationToken);
                await EnsureSupplyAvailableAsync(transfer.SourceWarehouseId, supply, line.Quantity, cancellationToken);
            }
            else if (line.MaterialId is { } materialId)
            {
                var material = await db.Materials.AsNoTracking().FirstAsync(item => item.Id == materialId, cancellationToken);
                if (material.IsInventoryTracked)
                {
                    await EnsureMaterialAvailableAsync(transfer.SourceWarehouseId, material, line.Quantity, cancellationToken);
                }
            }
        }
    }

    private async Task EnsureMaterialAvailableAsync(int warehouseId, Material material, decimal quantity, CancellationToken cancellationToken)
    {
        var stock = await db.WarehouseStocks.AsNoTracking()
            .FirstOrDefaultAsync(item => item.WarehouseId == warehouseId && item.MaterialId == material.Id, cancellationToken);
        var available = stock?.AvailableQuantity ?? 0m;

        if (available < quantity)
        {
            throw new BusinessRuleException(
                $"El almacén origen tiene {available:0.###} {material.UnitOfMeasure} disponibles de {material.Description} " +
                $"(existencia menos apartados); el traspaso requiere {quantity:0.###}.", "transfer.insufficient_stock");
        }
    }

    private async Task EnsureSupplyAvailableAsync(int warehouseId, OfficeSupply supply, decimal quantity, CancellationToken cancellationToken)
    {
        var stock = await db.OfficeSupplyStocks.AsNoTracking()
            .FirstOrDefaultAsync(item => item.OfficeSupplyId == supply.Id && item.WarehouseId == warehouseId && item.DepartmentId == null, cancellationToken);
        var available = stock?.Quantity ?? 0m;

        if (available < quantity)
        {
            throw new BusinessRuleException(
                $"El almacén origen tiene {available:0.###} {supply.UnitOfMeasure} de {supply.Name}; el traspaso requiere {quantity:0.###}.",
                "transfer.insufficient_supply");
        }
    }

    // ---- Insumos por almacén

    private async Task<OfficeSupplyStock?> FindSupplyStockAsync(int supplyId, int warehouseId, CancellationToken cancellationToken) =>
        db.OfficeSupplyStocks.Local.FirstOrDefault(item => item.OfficeSupplyId == supplyId && item.WarehouseId == warehouseId && item.DepartmentId == null)
        ?? await db.OfficeSupplyStocks.FirstOrDefaultAsync(
            item => item.OfficeSupplyId == supplyId && item.WarehouseId == warehouseId && item.DepartmentId == null, cancellationToken);

    private async Task<OfficeSupplyStock> GetOrCreateSupplyStockAsync(OfficeSupply supply, int warehouseId, CancellationToken cancellationToken)
    {
        var stock = await FindSupplyStockAsync(supply.Id, warehouseId, cancellationToken);
        if (stock is not null) return stock;

        stock = new OfficeSupplyStock
        {
            OfficeSupplyId = supply.Id, WarehouseId = warehouseId, MinimumQuantity = supply.MinimumQuantity, UpdatedAtUtc = DateTime.UtcNow,
        };
        db.OfficeSupplyStocks.Add(stock);
        return stock;
    }

    private void AddSupplyMovement(
        OfficeSupply supply, OfficeSupplyStock stock, string type, decimal quantity, WarehouseTransfer transfer, string userId, string notes) =>
        db.OfficeSupplyMovements.Add(new OfficeSupplyMovement
        {
            OfficeSupplyId = supply.Id, Type = type, Quantity = quantity, Balance = stock.Quantity, WarehouseId = stock.WarehouseId,
            WarehouseTransferId = transfer.Id, Notes = Truncate(notes, 500), UserId = userId, CreatedAtUtc = DateTime.UtcNow,
        });

    // ---- Infraestructura

    private async Task<WarehouseTransfer> LoadTrackedAsync(int id, CancellationToken cancellationToken) =>
        await db.WarehouseTransfers.Include(item => item.Lines).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new NotFoundException("El traspaso no existe.", "transfer.not_found");

    private async Task EnsureWarehousesActiveAsync(int sourceId, int destinationId, CancellationToken cancellationToken)
    {
        var active = await db.Warehouses.AsNoTracking()
            .CountAsync(item => item.IsActive && (item.Id == sourceId || item.Id == destinationId), cancellationToken);
        var expected = sourceId == destinationId ? 1 : 2;

        if (active < expected)
        {
            throw new BusinessRuleException("El almacén origen o destino del traspaso no existe o está inactivo.", "transfer.warehouse_inactive");
        }
    }

    /// <summary>Transacción solo en SQL Server (InMemory no las soporta en pruebas).</summary>
    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginAsync(CancellationToken cancellationToken) =>
        db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(cancellationToken) : null;

    private static Task CommitAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction, CancellationToken cancellationToken) =>
        transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask;

    /// <summary>Bloqueo de fila hasta el fin de la transacción: serializa aprobación, salida, entrada y cancelación.</summary>
    private Task LockAsync(int id, CancellationToken cancellationToken) =>
        db.Database.IsRelational()
            ? db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM dbo.WarehouseTransfers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}", cancellationToken)
            : Task.CompletedTask;

    private async Task<string> WarehouseNameAsync(int id, CancellationToken cancellationToken) =>
        await db.Warehouses.AsNoTracking().Where(item => item.Id == id).Select(item => item.Name).FirstOrDefaultAsync(cancellationToken)
        ?? $"Almacén #{id}";

    private async Task<Dictionary<int, string>> WarehouseNamesAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var list = ids.Distinct().ToList();
        return await db.Warehouses.AsNoTracking()
            .Where(item => list.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
    }

    private static WarehouseTransferResponse ToResponse(
        WarehouseTransfer transfer, IReadOnlyDictionary<int, string> warehouses, IReadOnlyList<InventoryFinding>? findings) => new(
        transfer.Id,
        transfer.Folio,
        transfer.SourceWarehouseId,
        warehouses.GetValueOrDefault(transfer.SourceWarehouseId),
        transfer.DestinationWarehouseId,
        warehouses.GetValueOrDefault(transfer.DestinationWarehouseId),
        transfer.Status.ToString(),
        transfer.DeliveryOrderId,
        transfer.RequestedByUserId,
        transfer.CreatedAtUtc,
        transfer.ApprovedByUserId,
        transfer.ApprovedAtUtc,
        transfer.ReceivedByUserId,
        transfer.ReceivedAtUtc,
        transfer.Lines
            .OrderBy(line => line.Id)
            .Select(line => new WarehouseTransferLineResponse(line.Id, line.MaterialId, line.PartNumber, line.Description, line.Quantity,
                line.OfficeSupplyId, line.ShippedQuantity, line.ReceivedQuantity, line.DiscrepancyNotes))
            .ToList(),
        transfer.Kind,
        transfer.Notes,
        transfer.ShippedByUserId,
        transfer.ShippedAtUtc,
        transfer.CancelledByUserId,
        transfer.CancelledAtUtc,
        transfer.CancellationReason,
        transfer.HasDiscrepancies,
        ActionsFor(transfer.Status, transfer.DeliveryOrderId is not null),
        findings?.Select(item => new InventoryFindingSummary(item.Id, item.Folio, item.WarehouseId, item.Scope, item.Severity, item.Status,
            item.Title, item.ExpectedQuantity, item.ActualQuantity, item.Difference, item.CreatedAtUtc)).ToList());

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
