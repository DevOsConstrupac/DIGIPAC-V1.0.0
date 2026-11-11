using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Ciclo del traspaso entre almacenes: Requested → Approved → Received.
/// Al recibir se registra la salida del origen (TransferOut) y la entrada al destino (TransferIn) al
/// costo promedio del origen. Si el traspaso nació de una venta, la reserva del pedido viaja con el
/// material: se libera en el origen y se aparta en el destino. Todo en una sola transacción, con la
/// fila del traspaso bloqueada (UPDLOCK) para impedir recepciones duplicadas.
/// </summary>
public sealed class WarehouseTransferService(
    AppDbContext db,
    ICurrentUser currentUser,
    InventoryPostingService posting,
    SalesReservationService reservations)
{
    private static readonly IReadOnlyDictionary<WarehouseTransferStatus, string> StatusLabels = new Dictionary<WarehouseTransferStatus, string>
    {
        [WarehouseTransferStatus.Requested] = "solicitado",
        [WarehouseTransferStatus.Approved] = "aprobado",
        [WarehouseTransferStatus.InTransit] = "en tránsito",
        [WarehouseTransferStatus.Received] = "recibido",
        [WarehouseTransferStatus.Cancelled] = "cancelado"
    };

    public async Task<IReadOnlyList<WarehouseTransferResponse>> ListAsync(WarehouseTransferStatus? status, CancellationToken cancellationToken)
    {
        var query = db.WarehouseTransfers.AsNoTracking().Include(item => item.Lines).AsQueryable();

        if (status is { } value)
        {
            query = query.Where(item => item.Status == value);
        }

        var transfers = await query
            .OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id)
            .Take(200)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var warehouses = await WarehouseNamesAsync(
            transfers.SelectMany(item => new[] { item.SourceWarehouseId, item.DestinationWarehouseId }), cancellationToken);

        return transfers.Select(item => ToResponse(item, warehouses)).ToList();
    }

    public async Task<WarehouseTransferResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var transfer = await db.WarehouseTransfers.AsNoTracking().Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new NotFoundException("El traspaso no existe.", "transfer.not_found");

        var warehouses = await WarehouseNamesAsync([transfer.SourceWarehouseId, transfer.DestinationWarehouseId], cancellationToken);
        return ToResponse(transfer, warehouses);
    }

    public async Task<WarehouseTransferResponse> ApproveAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);

            var transfer = await db.WarehouseTransfers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                ?? throw new NotFoundException("El traspaso no existe.", "transfer.not_found");

            if (transfer.Status != WarehouseTransferStatus.Requested)
            {
                throw new ConflictException(
                    $"El traspaso {transfer.Folio} está {StatusLabels[transfer.Status]}; solo se aprueban traspasos solicitados.",
                    "transfer.not_requested");
            }

            await EnsureWarehousesActiveAsync(transfer, cancellationToken);

            transfer.Status = WarehouseTransferStatus.Approved;
            transfer.ApprovedByUserId = userId;
            transfer.ApprovedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    public async Task<WarehouseTransferResponse> ReceiveAsync(int id, ProcurementNotesRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);

            var transfer = await db.WarehouseTransfers.Include(item => item.Lines)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                ?? throw new NotFoundException("El traspaso no existe.", "transfer.not_found");

            if (transfer.Status is not (WarehouseTransferStatus.Approved or WarehouseTransferStatus.InTransit))
            {
                throw new ConflictException(
                    transfer.Status == WarehouseTransferStatus.Requested
                        ? $"El traspaso {transfer.Folio} debe aprobarse antes de recibirlo."
                        : $"El traspaso {transfer.Folio} está {StatusLabels[transfer.Status]}; no se puede recibir.",
                    "transfer.not_receivable");
            }

            await EnsureWarehousesActiveAsync(transfer, cancellationToken);

            var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

            foreach (var line in transfer.Lines)
            {
                var material = await posting.ResolveMaterialAsync(line.MaterialId, line.PartNumber, $"línea {line.Id} de {transfer.Folio}", cancellationToken);
                line.MaterialId = material.Id;

                if (!material.IsInventoryTracked)
                {
                    continue;
                }

                var source = await posting.FindStockAsync(transfer.SourceWarehouseId, material.Id, cancellationToken)
                    ?? throw new BusinessRuleException(
                        $"El almacén origen no tiene existencia registrada de \"{material.Description}\".",
                        "transfer.source_without_stock");

                // Parte de lo reservado para el pedido que viaja con este traspaso.
                var movedReservation = 0m;

                if (transfer.DeliveryOrderId is { } orderId)
                {
                    var pendingAtSource = (await reservations.GetPendingAsync(orderId, cancellationToken))
                        .Where(item => item.WarehouseId == transfer.SourceWarehouseId && item.MaterialId == material.Id)
                        .Sum(item => item.Pending);

                    movedReservation = Math.Min(pendingAtSource, line.Quantity);

                    if (movedReservation > 0)
                    {
                        posting.ReleaseReservation(source, movedReservation,
                            MovementReference.ForOrder(orderId, userId, $"Reserva trasladada por el traspaso {transfer.Folio}"));
                    }
                }

                var unitCost = source.AverageUnitCost;

                posting.Issue(source, line.Quantity, InventoryMovementType.TransferOut, fromReserved: false,
                    MovementReference.ForTransfer(transfer.Id, userId, notes ?? $"Salida por traspaso {transfer.Folio}"));

                var destination = await posting.GetOrCreateStockAsync(transfer.DestinationWarehouseId, material.Id, unitCost, cancellationToken);

                posting.Receive(destination, line.Quantity, unitCost, InventoryMovementType.TransferIn,
                    MovementReference.ForTransfer(transfer.Id, userId, notes ?? $"Entrada por traspaso {transfer.Folio}"));

                if (movedReservation > 0 && transfer.DeliveryOrderId is { } salesOrderId)
                {
                    reservations.Reserve(destination, movedReservation, salesOrderId, userId,
                        $"Reserva recibida por el traspaso {transfer.Folio}");
                }
            }

            transfer.Status = WarehouseTransferStatus.Received;
            transfer.ReceivedByUserId = userId;
            transfer.ReceivedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    private async Task EnsureWarehousesActiveAsync(WarehouseTransfer transfer, CancellationToken cancellationToken)
    {
        var active = await db.Warehouses.AsNoTracking()
            .CountAsync(item => item.IsActive &&
                                (item.Id == transfer.SourceWarehouseId || item.Id == transfer.DestinationWarehouseId), cancellationToken);

        var expected = transfer.SourceWarehouseId == transfer.DestinationWarehouseId ? 1 : 2;

        if (active < expected)
        {
            throw new BusinessRuleException("El almacén origen o destino del traspaso no existe o está inactivo.", "transfer.warehouse_inactive");
        }
    }

    /// <summary>Bloqueo de fila hasta el fin de la transacción: serializa aprobaciones y recepciones.</summary>
    private Task LockAsync(int id, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT Id FROM dbo.WarehouseTransfers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}", cancellationToken);

    private async Task<Dictionary<int, string>> WarehouseNamesAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var list = ids.Distinct().ToList();
        return await db.Warehouses.AsNoTracking()
            .Where(item => list.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
    }

    private static WarehouseTransferResponse ToResponse(WarehouseTransfer transfer, IReadOnlyDictionary<int, string> warehouses) => new(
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
            .Select(line => new WarehouseTransferLineResponse(line.Id, line.MaterialId, line.PartNumber, line.Description, line.Quantity))
            .ToList());
}
