using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Accounting;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public sealed class PurchaseOrderService(
    AppDbContext db,
    ICurrentUser currentUser,
    InventoryPostingService posting,
    SalesReservationService reservations,
    AccountingPostingService accounting,
    IConfiguration configuration)
{
    /// <summary>Variación máxima (%) del costo real contra el de la OC sin pedir motivo. Configurable.</summary>
    private decimal CostVarianceTolerancePercent =>
        configuration.GetValue<decimal?>("Purchasing:CostVarianceTolerancePercent") is { } value and >= 0 ? value : 5m;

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
        var receipts = await ReceiptCountsAsync(orders.Select(item => item.Id), cancellationToken);
        return orders.Select(item => ToResponse(item, warehouses, receipts.GetValueOrDefault(item.Id))).ToList();
    }

    public async Task<PurchaseOrderResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var order = await db.PurchaseOrders.AsNoTracking()
            .Include(item => item.Supplier)
            .Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new NotFoundException("La orden de compra no existe.", "purchase.not_found");

        var warehouses = await WarehouseNamesAsync([order.DestinationWarehouseId], cancellationToken);
        var receipts = await ReceiptCountsAsync([order.Id], cancellationToken);
        return ToResponse(order, warehouses, receipts.GetValueOrDefault(order.Id));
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

    /// <summary>
    /// Registra una recepción ({PREFIJO}-REC-000000) en una sola transacción: lo aceptado entra al kárdex al costo real
    /// convertido a MXN (recalcula el costo promedio) y, si la OC abastece una venta viva, se aparta para ella; lo
    /// rechazado queda documentado y sigue pendiente en la OC. Genera la provisión 115.01 / 201.02.
    /// </summary>
    public async Task<PurchaseOrderResponse> ReceiveAsync(int id, ReceivePurchaseOrderRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        if (RoleDataVisibility.HidesPurchaseCosts(currentUser.Role) &&
            (request.ExchangeRate is not null || request.Lines?.Any(line => line.UnitCost is not null) == true))
        {
            throw new ForbiddenException(
                "Almacén registra cantidades; el costo real y el tipo de cambio los captura Compras.", "purchase.cost_capture_forbidden");
        }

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

            var plans = ResolveReceipts(order, request);
            var (rate, rateSource) = ResolveExchangeRate(order, request.ExchangeRate);
            var varianceReason = Clean(request.CostVarianceReason, 500);
            var tolerance = CostVarianceTolerancePercent;

            var outOfTolerance = plans.Where(plan => plan.Accepted > 0 && Math.Abs(Variance(plan.Line.UnitCost, plan.UnitCost)) > tolerance).ToList();
            if (outOfTolerance.Count > 0 && (varianceReason?.Length ?? 0) < 10)
            {
                throw new BusinessRuleException(
                    $"El costo real de la línea {outOfTolerance[0].Line.LineNumber} difiere más de {tolerance:0.##}% del pactado; " +
                    "indica el motivo de la variación (mínimo 10 caracteres).",
                    "purchase.cost_variance_reason_required");
            }

            var salesOrder = order.DeliveryOrderId is { } salesOrderId
                ? await db.DeliveryOrders.AsNoTracking()
                    .Where(item => item.Id == salesOrderId)
                    .Select(item => new { item.Id, item.Status })
                    .FirstOrDefaultAsync(cancellationToken)
                : null;

            var reserveFor = salesOrder is not null && !OrdersNotNeedingStock.Contains(salesOrder.Status) ? salesOrder.Id : (int?)null;
            var notes = Clean(request.Notes, 500);

            // 1) Documento de recepción (necesita su Id para el folio que se cita en el kárdex).
            var receipt = new PurchaseReceipt
            {
                PurchaseOrderId = order.Id,
                SupplierId = order.SupplierId,
                WarehouseId = order.DestinationWarehouseId,
                FolioPrefix = await db.FolioPrefixOfAsync(order.DestinationWarehouseId, cancellationToken),
                SupplierDocument = Clean(request.SupplierDocument, 100),
                Currency = order.Currency,
                ExchangeRate = rate,
                ExchangeRateSource = rateSource,
                CostVarianceReason = outOfTolerance.Count > 0 ? varianceReason : null,
                Notes = notes,
                ReceivedByUserId = userId,
                ReceivedAtUtc = DateTime.UtcNow,
            };

            var materials = new Dictionary<PurchaseOrderLine, Material>();
            foreach (var plan in plans)
            {
                var material = await posting.ResolveMaterialAsync(plan.Line.MaterialId, plan.Line.PartNumber,
                    $"línea {plan.Line.LineNumber} de {order.Folio}", cancellationToken);
                plan.Line.MaterialId = material.Id;
                materials[plan.Line] = material;

                var unitCostMxn = Math.Round(plan.UnitCost * rate, 4);
                receipt.Lines.Add(new PurchaseReceiptLine
                {
                    PurchaseOrderLineId = plan.Line.Id,
                    LineNumber = plan.Line.LineNumber,
                    MaterialId = material.Id,
                    PartNumber = plan.Line.PartNumber,
                    Description = plan.Line.Description,
                    DeliveredQuantity = plan.Accepted + plan.Rejected,
                    AcceptedQuantity = plan.Accepted,
                    RejectedQuantity = plan.Rejected,
                    RejectionReason = plan.Rejected > 0 ? plan.RejectionReason : null,
                    OrderedUnitCost = plan.Line.UnitCost,
                    UnitCost = plan.UnitCost,
                    UnitCostMxn = unitCostMxn,
                    TotalCostMxn = Math.Round(plan.Accepted * unitCostMxn, 2),
                    CostVariancePercent = Math.Round(Variance(plan.Line.UnitCost, plan.UnitCost), 2),
                    IsInventoryTracked = material.IsInventoryTracked,
                });
            }

            receipt.Subtotal = plans.Sum(plan => Math.Round(plan.Accepted * plan.UnitCost, 2));
            receipt.SubtotalMxn = receipt.Lines.Sum(line => line.TotalCostMxn);
            db.PurchaseReceipts.Add(receipt);
            await db.SaveChangesAsync(cancellationToken);

            // 2) Kárdex (referencia = la OC, como siempre; la nota cita el folio REC) y apartado para la venta ligada.
            var movements = new List<(PurchaseReceiptLine Line, InventoryMovement Movement)>();
            foreach (var receiptLine in receipt.Lines)
            {
                var orderLine = order.Lines.First(line => line.Id == receiptLine.PurchaseOrderLineId);
                var material = materials[orderLine];

                if (receiptLine.AcceptedQuantity > 0 && material.IsInventoryTracked)
                {
                    var stock = await posting.GetOrCreateStockAsync(order.DestinationWarehouseId, material.Id, receiptLine.UnitCostMxn, cancellationToken);
                    receiptLine.PreviousAverageCost = stock.QuantityOnHand > 0 ? stock.AverageUnitCost : null;

                    var movement = posting.Receive(stock, receiptLine.AcceptedQuantity, receiptLine.UnitCostMxn, InventoryMovementType.PurchaseReceipt,
                        MovementReference.ForPurchase(order.Id, userId,
                            $"Recepción {receipt.Folio} de {order.Folio}, línea {orderLine.LineNumber}" + (notes is null ? string.Empty : $" · {notes}")));
                    receiptLine.NewAverageCost = stock.AverageUnitCost;
                    movements.Add((receiptLine, movement));

                    if (reserveFor is { } salesId)
                    {
                        reservations.Reserve(stock, receiptLine.AcceptedQuantity, salesId, userId, $"Reserva por recepción {receipt.Folio} de {order.Folio}");
                    }
                }

                orderLine.ReceivedQuantity += receiptLine.AcceptedQuantity;
            }

            order.Status = order.Lines.All(line => line.ReceivedQuantity >= line.Quantity)
                ? PurchaseOrderStatus.Received
                : order.Lines.Any(line => line.ReceivedQuantity > 0) ? PurchaseOrderStatus.PartiallyReceived : order.Status;

            // 3) Provisión contable en MXN (sin importe aceptado no hay póliza).
            accounting.PostPurchaseReceipt(receipt, order.Folio, userId);

            await db.SaveChangesAsync(cancellationToken);

            foreach (var (line, movement) in movements) line.InventoryMovementId = movement.Id;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<PurchaseReceiptResponse>> ListReceiptsAsync(
        int? purchaseOrderId, int? supplierId, int? warehouseId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        var query = db.PurchaseReceipts.AsNoTracking().Include(item => item.Lines).AsQueryable();
        if (purchaseOrderId is { } orderId) query = query.Where(item => item.PurchaseOrderId == orderId);
        if (supplierId is { } supplier) query = query.Where(item => item.SupplierId == supplier);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        if (fromUtc is { } from) query = query.Where(item => item.ReceivedAtUtc >= from);
        if (toUtc is { } to) query = query.Where(item => item.ReceivedAtUtc < to);

        var receipts = await query.OrderByDescending(item => item.ReceivedAtUtc).ThenByDescending(item => item.Id)
            .Take(200).AsSplitQuery().ToListAsync(cancellationToken);
        return await ToReceiptResponsesAsync(receipts, cancellationToken);
    }

    public async Task<PurchaseReceiptResponse> GetReceiptAsync(int id, CancellationToken cancellationToken)
    {
        var receipt = await db.PurchaseReceipts.AsNoTracking().Include(item => item.Lines)
                          .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException("La recepción no existe.", "purchase.receipt_not_found");
        return (await ToReceiptResponsesAsync([receipt], cancellationToken))[0];
    }

    /// <summary>Historial de costos de un material: cada partida aceptada, más el último costo por proveedor.</summary>
    public async Task<MaterialCostHistoryResponse> CostHistoryAsync(int materialId, int? supplierId, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.PurchaseReceiptLines.AsNoTracking()
            .Where(line => line.MaterialId == materialId && line.AcceptedQuantity > 0);
        if (supplierId is { } supplier) query = query.Where(line => line.PurchaseReceipt.SupplierId == supplier);
        if (warehouseId is { } warehouse) query = query.Where(line => line.PurchaseReceipt.WarehouseId == warehouse);

        var rows = await query
            .OrderByDescending(line => line.PurchaseReceipt.ReceivedAtUtc).ThenByDescending(line => line.Id)
            .Take(500)
            .Select(line => new
            {
                line.PurchaseReceiptId,
                line.PurchaseReceipt.FolioPrefix,
                OrderFolio = line.PurchaseReceipt.PurchaseOrder.Folio,
                line.PurchaseReceipt.SupplierId,
                line.PurchaseReceipt.WarehouseId,
                line.PartNumber,
                line.Description,
                line.PurchaseReceipt.ReceivedAtUtc,
                line.AcceptedQuantity,
                line.PurchaseReceipt.Currency,
                line.PurchaseReceipt.ExchangeRate,
                line.UnitCost,
                line.UnitCostMxn,
                line.OrderedUnitCost,
                line.CostVariancePercent,
                line.PreviousAverageCost,
                line.NewAverageCost,
            })
            .ToListAsync(cancellationToken);

        var names = await SupplierNamesAsync(rows.Select(row => row.SupplierId), cancellationToken);
        var entries = rows.Select(row => new MaterialCostHistoryEntry(
            row.PurchaseReceiptId, Folios.Build(row.FolioPrefix, FolioTypes.PurchaseReceipt, row.PurchaseReceiptId), row.OrderFolio,
            row.SupplierId, row.SupplierId is { } id ? names.GetValueOrDefault(id) : null, row.WarehouseId, materialId, row.PartNumber,
            row.Description, row.ReceivedAtUtc, row.AcceptedQuantity, row.Currency, row.ExchangeRate, row.UnitCost, row.UnitCostMxn,
            row.OrderedUnitCost, row.CostVariancePercent, row.PreviousAverageCost, row.NewAverageCost)).ToList();

        var bySupplier = entries.GroupBy(entry => entry.SupplierId).Select(group =>
        {
            var last = group.First(); // ya vienen de la más reciente a la más antigua
            return new SupplierLastCost(group.Key, last.SupplierName, last.ReceivedAtUtc, last.Currency, last.UnitCost, last.UnitCostMxn,
                group.Min(entry => entry.UnitCostMxn), group.Max(entry => entry.UnitCostMxn), group.Select(entry => entry.ReceiptId).Distinct().Count());
        }).OrderBy(item => item.LastUnitCostMxn).ToList();

        return new MaterialCostHistoryResponse(materialId, bySupplier, entries);
    }

    private async Task<List<PurchaseReceiptResponse>> ToReceiptResponsesAsync(IReadOnlyList<PurchaseReceipt> receipts, CancellationToken cancellationToken)
    {
        if (receipts.Count == 0) return [];

        var orderIds = receipts.Select(item => item.PurchaseOrderId).Distinct().ToList();
        var orderFolios = await db.PurchaseOrders.AsNoTracking().Where(item => orderIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Folio, cancellationToken);
        var suppliers = await SupplierNamesAsync(receipts.Select(item => item.SupplierId), cancellationToken);
        var warehouses = await WarehouseNamesAsync(receipts.Select(item => item.WarehouseId), cancellationToken);

        var sourceIds = receipts.Select(item => item.Id.ToString()).ToList();
        var entries = (await db.AccountingEntries.AsNoTracking()
                .Where(entry => entry.SourceType == AccountingSources.PurchaseReceipt && sourceIds.Contains(entry.SourceId))
                .ToListAsync(cancellationToken))
            .GroupBy(entry => entry.SourceId).ToDictionary(group => group.Key, group => group.First().Folio);

        return receipts.Select(receipt => new PurchaseReceiptResponse(
            receipt.Id, receipt.Folio, receipt.PurchaseOrderId, orderFolios.GetValueOrDefault(receipt.PurchaseOrderId, string.Empty),
            receipt.SupplierId, receipt.SupplierId is { } id ? suppliers.GetValueOrDefault(id) : null,
            receipt.WarehouseId, warehouses.GetValueOrDefault(receipt.WarehouseId), receipt.SupplierDocument, receipt.Currency,
            receipt.ExchangeRate, receipt.ExchangeRateSource, receipt.Subtotal, receipt.SubtotalMxn, receipt.CostVarianceReason, receipt.Notes,
            receipt.ReceivedByUserId, receipt.ReceivedAtUtc, entries.GetValueOrDefault(receipt.Id.ToString()),
            receipt.Lines.OrderBy(line => line.LineNumber).Select(line => new PurchaseReceiptLineResponse(
                line.Id, line.PurchaseOrderLineId, line.LineNumber, line.MaterialId, line.PartNumber, line.Description,
                line.DeliveredQuantity, line.AcceptedQuantity, line.RejectedQuantity, line.RejectionReason, line.OrderedUnitCost,
                line.UnitCost, line.UnitCostMxn, line.TotalCostMxn, line.CostVariancePercent, line.PreviousAverageCost,
                line.NewAverageCost, line.IsInventoryTracked, line.InventoryMovementId)).ToList())).ToList();
    }

    /// <summary>MXN: siempre 1. USD: el capturado al recibir o, si no se indica, el estimado de la OC.</summary>
    private static (decimal Rate, string Source) ResolveExchangeRate(PurchaseOrder order, decimal? requested)
    {
        if (order.Currency == Currencies.Mxn)
        {
            if (requested is { } value && value != 1m)
            {
                throw new BadRequestException($"{order.Folio} está en MXN; no lleva tipo de cambio.", "purchase.exchange_rate_not_applicable");
            }

            return (1m, ExchangeRateSources.Order);
        }

        return requested is { } rate
            ? (Math.Round(rate, 6), ExchangeRateSources.Receipt)
            : (order.ExchangeRate > 0 ? order.ExchangeRate : throw new BusinessRuleException(
                $"{order.Folio} está en {order.Currency} y no tiene tipo de cambio: captúralo en la recepción.", "purchase.exchange_rate_required"),
                ExchangeRateSources.Order);
    }

    private static decimal Variance(decimal ordered, decimal actual) =>
        ordered <= 0 ? (actual > 0 ? 100m : 0m) : (actual - ordered) / ordered * 100m;

    private static string? Clean(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = value.Trim();
        return text.Length <= max ? text : text[..max];
    }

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

        string? supplierCurrency = null;
        if (request.SupplierId is { } supplierId)
        {
            await EnsureActiveSupplierAsync(supplierId, cancellationToken);
            supplierCurrency = await db.Suppliers.AsNoTracking().Where(item => item.Id == supplierId)
                .Select(item => item.DefaultCurrency).FirstOrDefaultAsync(cancellationToken);
        }

        var currency = Currencies.Normalize(request.Currency ?? supplierCurrency);
        if (!Currencies.IsSupported(currency))
        {
            throw new BadRequestException("La moneda debe ser MXN o USD.", "purchase.invalid_currency");
        }

        decimal exchangeRate;
        if (currency == Currencies.Mxn)
        {
            if (request.ExchangeRate is { } value && value != 1m)
            {
                throw new BadRequestException("Una compra en MXN no lleva tipo de cambio.", "purchase.exchange_rate_not_applicable");
            }

            exchangeRate = 1m;
        }
        else
        {
            exchangeRate = request.ExchangeRate is { } value and > 0
                ? Math.Round(value, 6)
                : throw new BadRequestException($"Indica el tipo de cambio estimado para la compra en {currency}.", "purchase.exchange_rate_required");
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

            // El costo de catálogo está en MXN: en una OC en USD se convierte con el tipo de cambio estimado.
            var unitCost = Math.Round(item.UnitCost ?? material.UnitCost / exchangeRate, 4);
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
            Currency = currency,
            ExchangeRate = exchangeRate,
        };

        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.PurchaseOrders.Add(order);
            await db.SaveChangesAsync(cancellationToken);
            order.Folio = await db.BuildFolioAsync(order.DestinationWarehouseId, FolioTypes.PurchaseRequest, order.Id, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(order.Id, cancellationToken);
    }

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
            order.Folio = await db.BuildFolioAsync(order.DestinationWarehouseId, FolioTypes.PurchaseOrder, order.Id, cancellationToken);
            order.Status = PurchaseOrderStatus.PendingApproval;
            order.ConvertedByUserId = userId;
            order.ConvertedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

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

    private sealed record ReceiptPlan(PurchaseOrderLine Line, decimal Accepted, decimal Rejected, string? RejectionReason, decimal UnitCost);

    private static List<ReceiptPlan> ResolveReceipts(PurchaseOrder order, ReceivePurchaseOrderRequest request)
    {
        static decimal Pending(PurchaseOrderLine line) => Math.Max(0m, line.Quantity - line.ReceivedQuantity);

        if (request.Lines is null || request.Lines.Count == 0)
        {
            var all = order.Lines.OrderBy(line => line.LineNumber).Where(line => Pending(line) > 0)
                .Select(line => new ReceiptPlan(line, Pending(line), 0m, null, line.UnitCost)).ToList();

            return all.Count > 0
                ? all
                : throw new BusinessRuleException($"La orden de compra {order.Folio} no tiene cantidades pendientes de recibir.", "purchase.nothing_pending");
        }

        if (request.Lines.GroupBy(item => item.LineId).Any(group => group.Count() > 1))
        {
            throw new BadRequestException("Cada línea debe aparecer una sola vez en la recepción.", "purchase.duplicated_lines");
        }

        var result = new List<ReceiptPlan>();

        foreach (var item in request.Lines)
        {
            var line = order.Lines.FirstOrDefault(candidate => candidate.Id == item.LineId)
                ?? throw new BadRequestException($"La línea {item.LineId} no pertenece a la orden {order.Folio}.", "purchase.line_not_found");

            if (item.Quantity < 0 || item.RejectedQuantity < 0)
            {
                throw new BadRequestException($"La línea {line.LineNumber} tiene cantidades negativas.", "purchase.invalid_quantity");
            }

            if (item.Quantity + item.RejectedQuantity <= 0)
            {
                throw new BadRequestException($"La línea {line.LineNumber} no tiene cantidad aceptada ni rechazada.", "purchase.empty_line");
            }

            if (item.Quantity > Pending(line))
            {
                throw new BusinessRuleException(
                    $"La línea {line.LineNumber} solo tiene {Pending(line):0.###} pendientes; no se pueden recibir {item.Quantity:0.###}.",
                    "purchase.over_receipt");
            }

            var reason = Clean(item.RejectionReason, 500);
            if (item.RejectedQuantity > 0 && (reason?.Length ?? 0) < 5)
            {
                throw new BadRequestException(
                    $"Indica por qué se rechazan {item.RejectedQuantity:0.###} de la línea {line.LineNumber} (mínimo 5 caracteres).",
                    "purchase.rejection_reason_required");
            }

            result.Add(new ReceiptPlan(line, item.Quantity, item.RejectedQuantity, reason, Math.Round(item.UnitCost ?? line.UnitCost, 4)));
        }

        return result.OrderBy(plan => plan.Line.LineNumber).ToList();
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

    private async Task<Dictionary<int, int>> ReceiptCountsAsync(IEnumerable<int> orderIds, CancellationToken cancellationToken)
    {
        var list = orderIds.Distinct().ToList();
        return await db.PurchaseReceipts.AsNoTracking()
            .Where(item => list.Contains(item.PurchaseOrderId))
            .GroupBy(item => item.PurchaseOrderId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);
    }

    private async Task<Dictionary<int, string>> SupplierNamesAsync(IEnumerable<int?> ids, CancellationToken cancellationToken)
    {
        var list = ids.Where(id => id is not null).Select(id => id!.Value).Distinct().ToList();
        return await db.Suppliers.AsNoTracking()
            .Where(item => list.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.LegalName, cancellationToken);
    }

    private static PurchaseOrderResponse ToResponse(PurchaseOrder order, IReadOnlyDictionary<int, string> warehouses, int receiptsCount) => new(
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
        AvailableActions(order),
        Currency: order.Currency,
        ExchangeRate: order.ExchangeRate,
        ReceiptsCount: receiptsCount);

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

        if (order.DeliveryOrderId is not null) actions.Remove(PurchaseActions.Cancel);
        return actions;
    }
}
