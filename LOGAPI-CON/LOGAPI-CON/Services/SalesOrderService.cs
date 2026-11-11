using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using LOGAPI_CON.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Venta multi-producto con forma de pago:
/// <list type="bullet">
/// <item>Cada partida se surte por reserva local, traspaso desde otra sucursal o compra al proveedor.</item>
/// <item>Efectivo: lo recibido en caja debe cubrir el total y se registra el cambio.</item>
/// <item>Tarjeta: exige el número de autorización del voucher.</item>
/// <item>Crédito / pagos parciales: anticipo opcional, saldo pendiente y abonos posteriores hasta liquidar.</item>
/// </list>
/// Todo ocurre en una sola transacción: si una partida falla no se reserva ni se cobra nada.
/// </summary>
public sealed class SalesOrderService(
    AppDbContext db,
    OrderTransitionService transitions,
    INotificationService notifications,
    ICurrentUser currentUser,
    SalesReservationService reservations,
    PriceListService priceLists,
    IBusinessClock clock,
    ILogger<SalesOrderService> logger,
    IMapsService maps,
    MeridaZoning zoning)
{
    public const string Reserve = "Reserve";
    public const string Transfer = "Transfer";
    public const string Purchase = "Purchase";

    private sealed record PlannedLine(
        int LineNumber, Material Material, SalesOrderLineRequest Request, decimal UnitPrice,
        WarehouseStock? Stock, int? SupplierId);

    /// <summary>"+52 999-123-4567" → "9991234567". Exige 10 dígitos (México).</summary>
    public static string NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 13 && digits.StartsWith("521", StringComparison.Ordinal)) digits = digits[3..];
        else if (digits.Length == 12 && digits.StartsWith("52", StringComparison.Ordinal)) digits = digits[2..];

        return digits.Length == 10
            ? digits
            : throw new BadRequestException("El celular del cliente debe tener 10 dígitos.", "sales.invalid_phone");
    }

    public async Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var phone = NormalizePhone(request.CustomerPhone);

        if (request.Lines.Count == 0)
        {
            throw new BadRequestException("Agrega al menos un material a la venta.", "sales.lines_required");
        }

        if (request.Lines.GroupBy(line => line.MaterialId).Any(group => group.Count() > 1))
        {
            throw new BadRequestException("Cada material debe aparecer una sola vez; ajusta la cantidad de la partida.", "sales.duplicated_materials");
        }

        var destinationWarehouseId = request.DestinationWarehouseId ?? request.WarehouseId;
        var warehouseIds = new[] { request.WarehouseId, destinationWarehouseId }.Distinct().ToList();
        if (await db.Warehouses.CountAsync(item => warehouseIds.Contains(item.Id) && item.IsActive, cancellationToken) != warehouseIds.Count)
        {
            throw new BadRequestException("El almacén de venta o el destino del traspaso no existe o está inactivo.", "warehouse.invalid");
        }

        if (request.CustomerId is { } customerId && !await db.Customers.AnyAsync(item => item.Id == customerId && item.IsActive, cancellationToken))
        {
            throw new BadRequestException("El cliente seleccionado no existe o está inactivo.", "customer.invalid");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var materialIds = request.Lines.Select(line => line.MaterialId).ToList();
        var materials = await db.Materials.AsNoTracking()
            .Where(item => materialIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        var planned = new List<PlannedLine>();
        for (var index = 0; index < request.Lines.Count; index++)
        {
            planned.Add(await PlanLineAsync(index + 1, request.Lines[index], materials, request, destinationWarehouseId, cancellationToken));
        }

        // Montos: precio antes de impuestos × cantidad, IVA por material (TaxRate en %).
        var now = clock.UtcNow;
        var lines = planned.Select(plan =>
        {
            var subtotal = Math.Round(plan.Request.Quantity * plan.UnitPrice, 2, MidpointRounding.AwayFromZero);
            var tax = Math.Round(subtotal * plan.Material.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
            return new SalesOrderLine
            {
                LineNumber = plan.LineNumber,
                MaterialId = plan.Material.Id,
                SourceKey = plan.Material.SourceKey,
                Description = plan.Material.Description,
                UnitOfMeasure = plan.Material.UnitOfMeasure,
                Quantity = plan.Request.Quantity,
                UnitPrice = plan.UnitPrice,
                TaxRate = plan.Material.TaxRate,
                Subtotal = subtotal,
                TaxAmount = tax,
                Total = subtotal + tax,
                FulfillmentAction = plan.Request.FulfillmentAction,
                WarehouseId = request.WarehouseId,
                SoldAtUtc = now,
            };
        }).ToList();

        // Zona logística: se ubica la dirección; fuera del periférico se suma el cargo "Fuera de Mérida".
        var point = request.DeliveryLatitude is { } reqLat && request.DeliveryLongitude is { } reqLng
            ? new GeoPoint((double)reqLat, (double)reqLng)
            : await maps.GeocodeAsync(request.DeliveryAddress, cancellationToken);
        var zone = point is { } located ? zoning.Classify(located) : null;
        var surcharge = zone?.Surcharge ?? 0m;

        var total = lines.Sum(line => line.Total) + surcharge;
        var (payments, status, change) = ResolveSalePayment(request.Payment, total, userId, now);

        var order = new DeliveryOrder
        {
            Customer = request.Customer.Trim(),
            CustomerId = request.CustomerId,
            CustomerPhone = phone,
            Weight = request.Weight,
            DeliveryAddress = request.DeliveryAddress.Trim(),
            // Con ubicación, el sector es la zona logística oficial; sin ella se conserva el capturado.
            Sector = zone?.ZoneName ?? request.Sector.Trim(),
            DeliveryZone = zone?.Zone,
            DeliverySurcharge = surcharge,
            DeliveryLatitude = point is { } p1 ? (decimal)p1.Latitude : null,
            DeliveryLongitude = point is { } p2 ? (decimal)p2.Longitude : null,
            CreatedAt = now,
            ScheduledDate = request.ScheduledDate is { } scheduled ? clock.ToBusinessDate(scheduled) : null,
            Status = OrderStatus.Created,
            // Folio temporal único: el definitivo (VENTA-000123) se deriva del Id.
            ExternalFolio = $"TMP-{Guid.NewGuid():N}"[..30],
            SalesWarehouseId = request.WarehouseId,
            PaymentMethod = request.Payment.Method,
            PaymentStatus = status,
            Subtotal = lines.Sum(line => line.Subtotal),
            TaxAmount = lines.Sum(line => line.TaxAmount),
            Total = total,
            AmountPaid = payments.Sum(payment => payment.Amount),
            SalesLines = lines,
            Payments = payments,
        };

        db.DeliveryOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        order.ExternalFolio = $"VENTA-{order.Id:000000}";

        ApplyFulfillment(order, planned, destinationWarehouseId, userId);

        await transitions.RegisterCreatedAsync(order, userId, "Ventas", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        logger.LogInformation("Venta {Folio}: {Lines} partidas, total {Total:0.00}, pago {Method} ({Status}) por {UserId}",
            order.ExternalFolio, lines.Count, total, request.Payment.Method, status, userId);

        return ToResponse(order, change);
    }

    /// <summary>Abono a una venta con saldo pendiente (crédito o pagos parciales).</summary>
    public async Task<SalesOrderResponse> RegisterPaymentAsync(int orderId, RegisterSalesPaymentRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var order = await db.DeliveryOrders
            .Include(item => item.SalesLines)
            .Include(item => item.Payments)
            .FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"No existe el pedido #{orderId}.", "order.not_found");

        if (order.PaymentMethod is null)
        {
            throw new BusinessRuleException("El pedido no se registró como venta; no admite abonos.", "sales.not_a_sale");
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new ConflictException("El pedido está cancelado; no admite abonos.", "sales.cancelled");
        }

        var balance = order.BalanceDue;
        if (balance <= 0)
        {
            throw new ConflictException($"La venta {order.ExternalFolio} ya está liquidada.", "sales.already_paid");
        }

        var amount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
        if (amount > balance)
        {
            throw new BusinessRuleException($"El abono ({amount:0.00}) excede el saldo pendiente ({balance:0.00}).", "sales.overpayment");
        }

        var payment = BuildPayment(request.Instrument, amount, request.AmountTendered, request.Reference, userId, clock.UtcNow, request.Notes);
        order.Payments.Add(payment);
        order.AmountPaid += amount;
        order.PaymentStatus = order.BalanceDue <= 0 ? SalesPaymentStatus.Paid : SalesPaymentStatus.Partial;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Abono de {Amount:0.00} ({Instrument}) a {Folio}; saldo {Balance:0.00}",
            amount, request.Instrument, order.ExternalFolio, order.BalanceDue);

        return ToResponse(order, payment.ChangeGiven);
    }

    public async Task<SalesOrderResponse> GetAsync(int orderId, CancellationToken cancellationToken)
    {
        var order = await db.DeliveryOrders.AsNoTracking()
            .Include(item => item.SalesLines)
            .Include(item => item.Payments)
            .FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"No existe el pedido #{orderId}.", "order.not_found");
        return ToResponse(order, null);
    }

    /// <summary>
    /// Pagos al vender. Devuelve los abonos, el estatus resultante y el cambio (efectivo).
    /// </summary>
    public static (List<SalesPayment> Payments, SalesPaymentStatus Status, decimal? Change) ResolveSalePayment(
        SalesPaymentRequest payment, decimal total, string userId, DateTime nowUtc)
    {
        switch (payment.Method)
        {
            case SalesPaymentMethod.Cash:
            {
                if (total <= 0) return ([], SalesPaymentStatus.Paid, null);
                var cash = BuildPayment(PaymentInstrument.Cash, total, payment.AmountTendered, null, userId, nowUtc, "Contado en efectivo");
                return ([cash], SalesPaymentStatus.Paid, cash.ChangeGiven);
            }

            case SalesPaymentMethod.Card:
            {
                if (total <= 0) return ([], SalesPaymentStatus.Paid, null);
                var card = BuildPayment(PaymentInstrument.Card, total, null, payment.Reference, userId, nowUtc, "Contado con tarjeta");
                return ([card], SalesPaymentStatus.Paid, null);
            }

            case SalesPaymentMethod.Credit:
            {
                if (total <= 0)
                {
                    throw new BadRequestException("Una venta sin importe no puede quedar a crédito.", "sales.credit_without_amount");
                }

                var down = Math.Round(payment.DownPayment ?? 0m, 2, MidpointRounding.AwayFromZero);
                if (down >= total)
                {
                    throw new BadRequestException("El anticipo cubre el total: registra la venta de contado.", "sales.down_payment_covers_total");
                }

                if (down <= 0) return ([], SalesPaymentStatus.Pending, null);

                var instrument = payment.DownPaymentInstrument ?? PaymentInstrument.Cash;
                var first = BuildPayment(instrument, down, payment.AmountTendered, payment.Reference, userId, nowUtc, "Anticipo de venta a crédito");
                return ([first], SalesPaymentStatus.Partial, first.ChangeGiven);
            }

            default:
                throw new BadRequestException("Forma de pago inválida: usa Cash, Card o Credit.", "sales.invalid_payment_method");
        }
    }

    /// <summary>Validaciones por instrumento: caja (efectivo) y referencia (tarjeta/transferencia).</summary>
    private static SalesPayment BuildPayment(
        PaymentInstrument instrument, decimal amount, decimal? tendered, string? reference, string userId, DateTime nowUtc, string? notes)
    {
        var cleanReference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        var payment = new SalesPayment
        {
            Instrument = instrument,
            Amount = amount,
            ReceivedByUserId = userId,
            ReceivedAtUtc = nowUtc,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
        };

        switch (instrument)
        {
            case PaymentInstrument.Cash:
                var received = Math.Round(tendered ?? amount, 2, MidpointRounding.AwayFromZero);
                if (received < amount)
                {
                    throw new BusinessRuleException(
                        $"El efectivo recibido ({received:0.00}) no cubre el importe a cobrar ({amount:0.00}).", "sales.cash_insufficient");
                }

                payment.AmountTendered = received;
                payment.ChangeGiven = received - amount;
                break;

            case PaymentInstrument.Card:
                if (cleanReference is null || cleanReference.Length < 4)
                {
                    throw new BadRequestException("Captura el número de autorización de la tarjeta (al menos 4 caracteres).", "sales.card_reference_required");
                }

                payment.Reference = cleanReference;
                break;

            case PaymentInstrument.BankTransfer:
                if (cleanReference is null || cleanReference.Length < 4)
                {
                    throw new BadRequestException("Captura la referencia o clave de rastreo de la transferencia.", "sales.transfer_reference_required");
                }

                payment.Reference = cleanReference;
                break;

            default:
                throw new BadRequestException("Instrumento de pago inválido.", "sales.invalid_instrument");
        }

        return payment;
    }

    private async Task<PlannedLine> PlanLineAsync(
        int lineNumber, SalesOrderLineRequest line, IReadOnlyDictionary<int, Material> materials,
        CreateSalesOrderRequest request, int destinationWarehouseId, CancellationToken cancellationToken)
    {
        var label = $"Partida {lineNumber}";
        if (!materials.TryGetValue(line.MaterialId, out var material) || !material.IsActive)
        {
            throw new NotFoundException($"{label}: el material no existe o está inactivo.", "material.not_found");
        }

        if (material.IsObsolete)
        {
            throw new BusinessRuleException($"{label}: {material.SourceKey} está obsoleto y ya no se vende.", "material.obsolete");
        }

        if (!material.IsSellable)
        {
            throw new BusinessRuleException($"{label}: {material.SourceKey} no está marcado como vendible.", "material.not_sellable");
        }

        var action = line.FulfillmentAction.Trim();
        WarehouseStock? stock = null;
        int? supplierId = null;

        switch (action)
        {
            case Reserve when material.IsInventoryTracked:
                stock = await db.WarehouseStocks.FirstOrDefaultAsync(
                    item => item.MaterialId == material.Id && item.WarehouseId == request.WarehouseId, cancellationToken);
                var local = stock is null ? 0m : stock.QuantityOnHand - stock.QuantityReserved;
                if (stock is null || local < line.Quantity)
                {
                    throw new ConflictException(
                        $"{label}: inventario insuficiente de {material.SourceKey}. Disponible: {local:0.###}.", "sales.insufficient_stock");
                }
                break;

            case Reserve:
                break; // Servicio o material sin control de inventario: no se aparta nada.

            case Transfer:
                stock = await db.WarehouseStocks
                    .Where(item => item.MaterialId == material.Id && item.WarehouseId != destinationWarehouseId)
                    .OrderByDescending(item => item.QuantityOnHand - item.QuantityReserved)
                    .FirstOrDefaultAsync(cancellationToken);
                if (stock is null || stock.QuantityOnHand - stock.QuantityReserved < line.Quantity)
                {
                    throw new ConflictException(
                        $"{label}: ningún otro almacén tiene suficiente {material.SourceKey} para traspasar.", "sales.insufficient_transfer_stock");
                }
                break;

            case Purchase:
                if (!material.IsPurchasable || line.SupplierId is null)
                {
                    throw new BadRequestException($"{label}: {material.SourceKey} no es comprable o falta el proveedor.", "sales.purchase_requires_supplier");
                }

                if (!await db.Suppliers.AnyAsync(item => item.Id == line.SupplierId && item.IsActive, cancellationToken))
                {
                    throw new BadRequestException($"{label}: el proveedor no existe o está inactivo.", "supplier.invalid");
                }

                supplierId = line.SupplierId;
                break;

            default:
                throw new BadRequestException($"{label}: la forma de surtido debe ser Reserve, Transfer o Purchase.", "sales.invalid_action");
        }

        var unitPrice = line.UnitPrice is { } manual
            ? Math.Round(manual, 4)
            : (await priceLists.QuoteAsync(material.Id, line.Quantity, request.WarehouseId, request.CustomerId, null, cancellationToken)).UnitPrice;

        return new PlannedLine(lineNumber, material, line, unitPrice, stock, supplierId);
    }

    /// <summary>Reservas, traspasos (uno por almacén origen) y requisiciones de compra (una por proveedor).</summary>
    private void ApplyFulfillment(DeliveryOrder order, IReadOnlyList<PlannedLine> planned, int destinationWarehouseId, string userId)
    {
        foreach (var plan in planned.Where(plan => plan.Request.FulfillmentAction == Reserve && plan.Stock is not null))
        {
            reservations.Reserve(plan.Stock!, plan.Request.Quantity, order.Id, userId, $"Reserva de venta {order.ExternalFolio}");
        }

        var transferGroups = planned.Where(plan => plan.Request.FulfillmentAction == Transfer).GroupBy(plan => plan.Stock!.WarehouseId).ToList();
        for (var index = 0; index < transferGroups.Count; index++)
        {
            var group = transferGroups[index];
            foreach (var plan in group)
            {
                // Se aparta en el origen; al recibirse el traspaso la reserva pasa al destino.
                reservations.Reserve(plan.Stock!, plan.Request.Quantity, order.Id, userId, $"Apartado para traspaso de {order.ExternalFolio}");
            }

            var folio = transferGroups.Count == 1 ? $"TR-{order.Id:000000}" : $"TR-{order.Id:000000}-{index + 1}";
            db.WarehouseTransfers.Add(new WarehouseTransfer
            {
                Folio = folio,
                SourceWarehouseId = group.Key,
                DestinationWarehouseId = destinationWarehouseId,
                Status = WarehouseTransferStatus.Requested,
                RequestedByUserId = userId,
                DeliveryOrderId = order.Id,
                Lines = group.Select(plan => new WarehouseTransferLine
                {
                    MaterialId = plan.Material.Id,
                    PartNumber = plan.Material.PartNumber,
                    Description = plan.Material.Description,
                    Quantity = plan.Request.Quantity,
                }).ToList(),
            });
            order.ExternalFolio += $"-{folio}";
        }

        var purchaseGroups = planned.Where(plan => plan.Request.FulfillmentAction == Purchase).GroupBy(plan => plan.SupplierId!.Value).ToList();
        for (var index = 0; index < purchaseGroups.Count; index++)
        {
            var group = purchaseGroups[index].ToList();
            var folio = purchaseGroups.Count == 1 ? $"REQ-{order.Id:000000}" : $"REQ-{order.Id:000000}-{index + 1}";
            var purchaseLines = group.Select((plan, lineIndex) => new PurchaseOrderLine
            {
                LineNumber = lineIndex + 1,
                MaterialId = plan.Material.Id,
                PartNumber = plan.Material.PartNumber,
                Description = plan.Material.Description,
                Quantity = plan.Request.Quantity,
                UnitCost = plan.Material.UnitCost,
                TotalCost = plan.Request.Quantity * plan.Material.UnitCost,
            }).ToList();

            db.PurchaseOrders.Add(new PurchaseOrder
            {
                Folio = folio,
                SupplierId = purchaseGroups[index].Key,
                DestinationWarehouseId = order.SalesWarehouseId!.Value,
                Status = PurchaseOrderStatus.PendingApproval,
                CreatedByUserId = userId,
                // Lo que se reciba de esta compra queda reservado para el pedido.
                DeliveryOrderId = order.Id,
                Lines = purchaseLines,
                TotalAmount = purchaseLines.Sum(line => line.TotalCost),
            });
            order.ExternalFolio += $"-{folio}";
        }

        // El folio compuesto no debe exceder la columna.
        if (order.ExternalFolio!.Length > 100) order.ExternalFolio = order.ExternalFolio[..100];
    }

    public static SalesOrderResponse ToResponse(DeliveryOrder order, decimal? change) => new(
        order.Id,
        order.ExternalFolio,
        order.Customer,
        order.CustomerPhone,
        (int)order.Status,
        order.SalesWarehouseId,
        order.PaymentMethod?.ToString(),
        order.PaymentStatus?.ToString(),
        order.Subtotal,
        order.TaxAmount,
        order.Total,
        order.AmountPaid,
        order.BalanceDue,
        order.CreatedAt,
        order.SalesLines.OrderBy(line => line.LineNumber).Select(line => new SalesOrderLineResponse(
            line.Id, line.LineNumber, line.MaterialId, line.SourceKey, line.Description, line.UnitOfMeasure,
            line.Quantity, line.UnitPrice, line.TaxRate, line.Subtotal, line.TaxAmount, line.Total, line.FulfillmentAction)).ToList(),
        order.Payments.OrderBy(payment => payment.ReceivedAtUtc).Select(payment => new SalesPaymentResponse(
            payment.Id, payment.Instrument.ToString(), payment.Amount, payment.AmountTendered, payment.ChangeGiven,
            payment.Reference, payment.ReceivedAtUtc)).ToList(),
        change);
}
