using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Ciclo de la orden de compra: PendingApproval/Draft → Approved → PartiallyReceived → Received.
/// La recepción da entrada al almacén destino con costo promedio ponderado y, si la compra nació de
/// una venta, reserva lo recibido para ese pedido. Cada operación es una sola transacción y bloquea
/// la orden (UPDLOCK) para que dos recepciones simultáneas no dupliquen existencias.
/// </summary>
public sealed class PurchaseOrderService(
    AppDbContext db,
    ICurrentUser currentUser,
    InventoryPostingService posting,
    SalesReservationService reservations)
{
    /// <summary>Pedidos a los que ya no se les reserva material recibido.</summary>
    private static readonly OrderStatus[] OrdersNotNeedingStock = [OrderStatus.Cancelled, OrderStatus.Delivered, OrderStatus.Finished];

    private static readonly IReadOnlyDictionary<PurchaseOrderStatus, string> StatusLabels = new Dictionary<PurchaseOrderStatus, string>
    {
        [PurchaseOrderStatus.Draft] = "en borrador",
        [PurchaseOrderStatus.PendingApproval] = "pendiente de aprobación",
        [PurchaseOrderStatus.Approved] = "aprobada",
        [PurchaseOrderStatus.PartiallyReceived] = "recibida parcialmente",
        [PurchaseOrderStatus.Received] = "recibida",
        [PurchaseOrderStatus.Cancelled] = "cancelada"
    };

    public async Task<IReadOnlyList<PurchaseOrderResponse>> ListAsync(PurchaseOrderStatus? status, CancellationToken cancellationToken)
    {
        var query = db.PurchaseOrders.AsNoTracking().Include(item => item.Supplier).Include(item => item.Lines).AsQueryable();

        if (status is { } value)
        {
            query = query.Where(item => item.Status == value);
        }

        var orders = await query
            .OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id)
            .Take(200)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var warehouses = await WarehouseNamesAsync(orders.Select(item => item.DestinationWarehouseId), cancellationToken);
        return orders.Select(item => ToResponse(item, warehouses)).ToList();
    }

    public async Task<PurchaseOrderResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var order = await db.PurchaseOrders.AsNoTracking()
            .Include(item => item.Supplier)
            .Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new NotFoundException("La orden de compra no existe.", "purchase.not_found");

        var warehouses = await WarehouseNamesAsync([order.DestinationWarehouseId], cancellationToken);
        return ToResponse(order, warehouses);
    }

    public async Task<PurchaseOrderResponse> ApproveAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);

            var order = await db.PurchaseOrders.Include(item => item.Supplier)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                ?? throw new NotFoundException("La orden de compra no existe.", "purchase.not_found");

            if (order.Status == PurchaseOrderStatus.Draft)
            {
                throw new ConflictException(
                    $"{order.Folio} es una solicitud de compra; conviértela en orden de compra antes de aprobarla.",
                    "purchase.request_not_converted");
            }

            if (order.Status != PurchaseOrderStatus.PendingApproval)
            {
                throw new ConflictException(
                    $"La orden de compra {order.Folio} está {StatusLabels[order.Status]}; solo se aprueban órdenes pendientes.",
                    "purchase.not_pending_approval");
            }

            if (order.Supplier is null)
            {
                throw new BusinessRuleException($"Vincula un proveedor a {order.Folio} antes de aprobarla.", "purchase.supplier_required");
            }

            if (!order.Supplier.IsActive)
            {
                throw new BusinessRuleException("El proveedor está inactivo; no se puede aprobar la compra.", "purchase.supplier_inactive");
            }

            order.Status = PurchaseOrderStatus.Approved;
            order.ApprovedByUserId = userId;
            order.ApprovedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    public async Task<PurchaseOrderResponse> ReceiveAsync(int id, ReceivePurchaseOrderRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);

            var order = await db.PurchaseOrders.Include(item => item.Lines)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                ?? throw new NotFoundException("La orden de compra no existe.", "purchase.not_found");

            if (order.Status is not (PurchaseOrderStatus.Approved or PurchaseOrderStatus.PartiallyReceived))
            {
                throw new ConflictException(
                    order.Status is PurchaseOrderStatus.Draft or PurchaseOrderStatus.PendingApproval
                        ? $"La orden de compra {order.Folio} debe aprobarse antes de recibirla."
                        : $"La orden de compra {order.Folio} está {StatusLabels[order.Status]}; no se puede recibir.",
                    "purchase.not_receivable");
            }

            if (!await db.Warehouses.AnyAsync(item => item.Id == order.DestinationWarehouseId && item.IsActive, cancellationToken))
            {
                throw new BusinessRuleException("El almacén destino de la compra no existe o está inactivo.", "purchase.destination_inactive");
            }

            var receipts = ResolveReceipts(order, request);

            var salesOrder = order.DeliveryOrderId is { } salesOrderId
                ? await db.DeliveryOrders.AsNoTracking()
                    .Where(item => item.Id == salesOrderId)
                    .Select(item => new { item.Id, item.Status })
                    .FirstOrDefaultAsync(cancellationToken)
                : null;

            var reserveFor = salesOrder is not null && !OrdersNotNeedingStock.Contains(salesOrder.Status) ? salesOrder.Id : (int?)null;
            var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

            foreach (var (line, quantity) in receipts)
            {
                var material = await posting.ResolveMaterialAsync(line.MaterialId, line.PartNumber, $"línea {line.LineNumber} de {order.Folio}", cancellationToken);
                line.MaterialId = material.Id;

                if (material.IsInventoryTracked)
                {
                    var stock = await posting.GetOrCreateStockAsync(order.DestinationWarehouseId, material.Id, line.UnitCost, cancellationToken);

                    posting.Receive(stock, quantity, line.UnitCost, InventoryMovementType.PurchaseReceipt,
                        MovementReference.ForPurchase(order.Id, userId, notes ?? $"Recepción de {order.Folio}, línea {line.LineNumber}"));

                    if (reserveFor is { } salesId)
                    {
                        reservations.Reserve(stock, quantity, salesId, userId, $"Reserva por recepción de {order.Folio}");
                    }
                }

                line.ReceivedQuantity += quantity;
            }

            order.Status = order.Lines.All(line => line.ReceivedQuantity >= line.Quantity)
                ? PurchaseOrderStatus.Received
                : PurchaseOrderStatus.PartiallyReceived;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Crea una solicitud de compra (Draft, folio SOL-…). El proveedor puede vincularse después.</summary>
    public async Task<PurchaseOrderResponse> CreateRequestAsync(CreatePurchaseRequestRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        if (request.Lines.Count == 0)
        {
            throw new BadRequestException("Agrega al menos una partida a la solicitud.", "purchase.lines_required");
        }

        if (request.Lines.GroupBy(line => line.MaterialId).Any(group => group.Count() > 1))
        {
            throw new BadRequestException("Cada material debe aparecer una sola vez; ajusta la cantidad de la partida existente.", "purchase.duplicated_materials");
        }

        if (!await db.Warehouses.AnyAsync(item => item.Id == request.DestinationWarehouseId && item.IsActive, cancellationToken))
        {
            throw new BadRequestException("El almacén destino no existe o está inactivo.", "purchase.destination_inactive");
        }

        if (request.SupplierId is { } supplierId)
        {
            await EnsureActiveSupplierAsync(supplierId, cancellationToken);
        }

        var materialIds = request.Lines.Select(line => line.MaterialId).ToList();
        var materials = await db.Materials.AsNoTracking()
            .Where(item => materialIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        var lines = new List<PurchaseOrderLine>();
        for (var index = 0; index < request.Lines.Count; index++)
        {
            var item = request.Lines[index];
            if (!materials.TryGetValue(item.MaterialId, out var material) || !material.IsActive)
            {
                throw new BadRequestException($"Partida {index + 1}: el material no existe o está inactivo.", "purchase.material_not_found");
            }

            if (material.IsObsolete)
            {
                throw new BusinessRuleException($"Partida {index + 1}: {material.SourceKey} está obsoleto y ya no se compra.", "purchase.material_obsolete");
            }

            if (!material.IsPurchasable)
            {
                throw new BusinessRuleException($"Partida {index + 1}: {material.SourceKey} no está marcado como comprable.", "purchase.material_not_purchasable");
            }

            var unitCost = Math.Round(item.UnitCost ?? material.UnitCost, 4);
            lines.Add(new PurchaseOrderLine
            {
                LineNumber = index + 1,
                MaterialId = material.Id,
                PartNumber = string.IsNullOrWhiteSpace(material.PartNumber) ? material.SourceKey : material.PartNumber,
                Description = material.Description,
                Quantity = item.Quantity,
                UnitCost = unitCost,
                TotalCost = Math.Round(item.Quantity * unitCost, 2),
            });
        }

        var order = new PurchaseOrder
        {
            // Folio temporal único: el definitivo (SOL-000042) se deriva del Id generado.
            Folio = $"TMP-{Guid.NewGuid():N}"[..30],
            SupplierId = request.SupplierId,
            DestinationWarehouseId = request.DestinationWarehouseId,
            Status = PurchaseOrderStatus.Draft,
            CreatedByUserId = userId,
            CreatedAtUtc = DateTime.UtcNow,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            Lines = lines,
            TotalAmount = lines.Sum(line => line.TotalCost),
        };

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.PurchaseOrders.Add(order);
            await db.SaveChangesAsync(cancellationToken);
            order.Folio = $"SOL-{order.Id:000000}";
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(order.Id, cancellationToken);
    }

    /// <summary>Vincula o cambia el proveedor (solo antes de aprobar).</summary>
    public async Task<PurchaseOrderResponse> LinkSupplierAsync(int id, int supplierId, CancellationToken cancellationToken)
    {
        currentUser.RequireId();
        await EnsureActiveSupplierAsync(supplierId, cancellationToken);

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);
            var order = await FindTrackedAsync(id, includeLines: false, cancellationToken);

            if (order.Status is not (PurchaseOrderStatus.Draft or PurchaseOrderStatus.PendingApproval))
            {
                throw new ConflictException(
                    $"{order.Folio} está {StatusLabels[order.Status]}; el proveedor solo se cambia antes de aprobar.",
                    "purchase.supplier_locked");
            }

            order.SupplierId = supplierId;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Convierte una solicitud (SOL-…) en orden de compra (OC-…) pendiente de aprobación.</summary>
    public async Task<PurchaseOrderResponse> ConvertToOrderAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);
            var order = await FindTrackedAsync(id, includeLines: true, cancellationToken);

            if (order.Status != PurchaseOrderStatus.Draft)
            {
                throw new ConflictException(
                    $"{order.Folio} está {StatusLabels[order.Status]}; solo se convierten solicitudes en borrador.",
                    "purchase.not_a_request");
            }

            if (order.SupplierId is not { } supplierId)
            {
                throw new BusinessRuleException($"Vincula un proveedor a {order.Folio} antes de convertirla en orden de compra.", "purchase.supplier_required");
            }

            await EnsureActiveSupplierAsync(supplierId, cancellationToken);

            if (order.Lines.Count == 0)
            {
                throw new BusinessRuleException($"{order.Folio} no tiene partidas.", "purchase.lines_required");
            }

            order.RequestFolio = order.Folio;
            order.Folio = $"OC-{order.Id:000000}";
            order.Status = PurchaseOrderStatus.PendingApproval;
            order.ConvertedByUserId = userId;
            order.ConvertedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// Cancela una solicitud u orden sin mercancía recibida. Las compras generadas por un pedido de venta
    /// se resuelven desde el pedido (para no dejarlo esperando material que nunca llegará).
    /// </summary>
    public async Task<PurchaseOrderResponse> CancelAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var cleanReason = reason?.Trim() ?? string.Empty;
        if (cleanReason.Length < 5)
        {
            throw new BadRequestException("Indica el motivo de la cancelación (al menos 5 caracteres).", "purchase.cancel_reason_required");
        }

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            await LockAsync(id, cancellationToken);
            var order = await FindTrackedAsync(id, includeLines: true, cancellationToken);

            if (order.Status is PurchaseOrderStatus.Cancelled or PurchaseOrderStatus.Received)
            {
                throw new ConflictException($"{order.Folio} ya está {StatusLabels[order.Status]}.", "purchase.not_cancellable");
            }

            if (order.Status == PurchaseOrderStatus.PartiallyReceived || order.Lines.Any(line => line.ReceivedQuantity > 0))
            {
                throw new BusinessRuleException($"{order.Folio} ya tiene mercancía recibida; no se puede cancelar.", "purchase.already_received");
            }

            if (order.DeliveryOrderId is { } salesOrderId)
            {
                throw new BusinessRuleException(
                    $"{order.Folio} abastece el pedido de venta #{salesOrderId}; resuélvela desde ese pedido.", "purchase.linked_to_sale");
            }

            order.Status = PurchaseOrderStatus.Cancelled;
            order.CancelledByUserId = userId;
            order.CancelledAtUtc = DateTime.UtcNow;
            order.CancellationReason = cleanReason.Length > 500 ? cleanReason[..500] : cleanReason;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    private async Task EnsureActiveSupplierAsync(int supplierId, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.AsNoTracking()
            .Where(item => item.Id == supplierId)
            .Select(item => new { item.IsActive })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new BadRequestException("El proveedor no existe.", "purchase.supplier_not_found");

        if (!supplier.IsActive)
        {
            throw new BusinessRuleException("El proveedor está inactivo.", "purchase.supplier_inactive");
        }
    }

    private async Task<PurchaseOrder> FindTrackedAsync(int id, bool includeLines, CancellationToken cancellationToken)
    {
        var query = db.PurchaseOrders.AsQueryable();
        if (includeLines) query = query.Include(item => item.Lines);
        return await query.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
               ?? throw new NotFoundException("La orden de compra no existe.", "purchase.not_found");
    }

    private static List<(PurchaseOrderLine Line, decimal Quantity)> ResolveReceipts(PurchaseOrder order, ReceivePurchaseOrderRequest request)
    {
        static decimal Pending(PurchaseOrderLine line) => Math.Max(0m, line.Quantity - line.ReceivedQuantity);

        if (request.Lines is null || request.Lines.Count == 0)
        {
            var all = order.Lines.Where(line => Pending(line) > 0).Select(line => (line, Pending(line))).ToList();

            return all.Count > 0
                ? all
                : throw new BusinessRuleException($"La orden de compra {order.Folio} no tiene cantidades pendientes de recibir.", "purchase.nothing_pending");
        }

        if (request.Lines.GroupBy(item => item.LineId).Any(group => group.Count() > 1))
        {
            throw new BadRequestException("Cada línea debe aparecer una sola vez en la recepción.", "purchase.duplicated_lines");
        }

        var result = new List<(PurchaseOrderLine, decimal)>();

        foreach (var item in request.Lines)
        {
            var line = order.Lines.FirstOrDefault(candidate => candidate.Id == item.LineId)
                ?? throw new BadRequestException($"La línea {item.LineId} no pertenece a la orden {order.Folio}.", "purchase.line_not_found");

            if (item.Quantity > Pending(line))
            {
                throw new BusinessRuleException(
                    $"La línea {line.LineNumber} solo tiene {Pending(line):0.###} pendientes; no se pueden recibir {item.Quantity:0.###}.",
                    "purchase.over_receipt");
            }

            result.Add((line, item.Quantity));
        }

        return result;
    }

    /// <summary>Bloqueo de fila hasta el fin de la transacción: serializa aprobaciones y recepciones.</summary>
    private Task LockAsync(int id, CancellationToken cancellationToken) =>
        db.Database.IsRelational()
            ? db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM dbo.PURCHASEORDERS WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}", cancellationToken)
            : Task.CompletedTask; // proveedor en memoria de las pruebas: sin bloqueos de fila

    private async Task<Dictionary<int, string>> WarehouseNamesAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var list = ids.Distinct().ToList();
        return await db.Warehouses.AsNoTracking()
            .Where(item => list.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
    }

    private static PurchaseOrderResponse ToResponse(PurchaseOrder order, IReadOnlyDictionary<int, string> warehouses) => new(
        order.Id,
        order.Folio,
        order.SupplierId,
        order.Supplier?.LegalName,
        order.DestinationWarehouseId,
        warehouses.GetValueOrDefault(order.DestinationWarehouseId),
        order.Status.ToString(),
        order.DeliveryOrderId,
        order.TotalAmount,
        order.CreatedByUserId,
        order.CreatedAtUtc,
        order.ApprovedByUserId,
        order.ApprovedAtUtc,
        order.Lines
            .OrderBy(line => line.LineNumber)
            .Select(line => new PurchaseOrderLineResponse(
                line.Id,
                line.LineNumber,
                line.MaterialId,
                line.PartNumber,
                line.Description,
                line.Quantity,
                line.ReceivedQuantity,
                Math.Max(0m, line.Quantity - line.ReceivedQuantity),
                line.UnitCost,
                line.TotalCost))
            .ToList(),
        order.Notes,
        order.RequestFolio,
        order.ConvertedAtUtc,
        order.CancelledAtUtc,
        order.CancellationReason,
        AvailableActions(order));

    /// <summary>Acciones permitidas según el estatus (misma lógica que validan los métodos).</summary>
    public static IReadOnlyList<string> AvailableActions(PurchaseOrder order)
    {
        var nothingReceived = order.Lines.All(line => line.ReceivedQuantity == 0);
        var actions = order.Status switch
        {
            PurchaseOrderStatus.Draft => new List<string> { PurchaseActions.LinkSupplier, PurchaseActions.Convert, PurchaseActions.Cancel },
            PurchaseOrderStatus.PendingApproval => [PurchaseActions.LinkSupplier, PurchaseActions.Approve, PurchaseActions.Cancel],
            PurchaseOrderStatus.Approved => nothingReceived ? [PurchaseActions.Receive, PurchaseActions.Cancel] : [PurchaseActions.Receive],
            PurchaseOrderStatus.PartiallyReceived => [PurchaseActions.Receive],
            _ => [],
        };

        // Las compras generadas por un pedido de venta se cancelan desde el pedido.
        if (order.DeliveryOrderId is not null) actions.Remove(PurchaseActions.Cancel);
        return actions;
    }
}
