using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Services.Accounting;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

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
    MeridaZoning zoning,
    SalesAccountingService accounting,
    IPaymentGatewayService gateway)
{
    public const string Reserve = "Reserve";
    public const string Transfer = "Transfer";
    public const string Purchase = "Purchase";

    private sealed record PlannedLine(
        int LineNumber, Material Material, SalesOrderLineRequest Request, decimal UnitPrice,
        WarehouseStock? Stock, int? SupplierId);

    /// <summary>"+52 999-123-4567" → "9991234567". Exige 10 dígitos.</summary>
    public static string NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 13 && digits.StartsWith("521", StringComparison.Ordinal)) digits = digits[3..];
        else if (digits.Length == 12 && digits.StartsWith("52", StringComparison.Ordinal)) digits = digits[2..];

        return digits.Length == 10
            ? digits
            : throw new BadRequestException("El celular del cliente debe tener 10 dígitos.", "sales.invalid_phone");
    }

    /// <summary>En cada ronda de conflicto al menos una venta confirma: N cajas simultáneas sobre un material necesitan ≤ N intentos.</summary>
    public const int MaxConcurrencyAttempts = 8;

    /// <summary>
    /// Dos cajas que venden el mismo material a la vez chocan en la RowVersion de WarehouseStock. En lugar de devolver
    /// 409 al cajero, la venta completa se reintenta: la transacción se revirtió y la existencia se vuelve a validar desde
    /// cero, así que nunca se sobrevende (si ya no alcanza, responde sales.insufficient_stock).
    /// </summary>
    public async Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await CreateOnceAsync(request, cancellationToken);
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxConcurrencyAttempts)
            {
                db.ChangeTracker.Clear();
                logger.LogInformation("Venta en conflicto de existencias con otra caja (intento {Attempt}); se reintenta.", attempt);
                await Task.Delay(Random.Shared.Next(20, 120) * attempt, cancellationToken);
            }
        }
    }

    private async Task<SalesOrderResponse> CreateOnceAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken)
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

        await accounting.PrepareCashCutAsync(request.WarehouseId, cancellationToken);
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

        var now = clock.UtcNow;
        var lines = planned.Select(plan => BuildLine(plan, request.WarehouseId, now)).ToList();

        var point = request.DeliveryLatitude is { } reqLat && request.DeliveryLongitude is { } reqLng
            ? new GeoPoint((double)reqLat, (double)reqLng)
            : await maps.GeocodeAsync(request.DeliveryAddress, cancellationToken);
        var zone = point is { } located ? zoning.Classify(located) : null;
        var surcharge = zone?.Surcharge ?? 0m;

        var total = lines.Sum(line => line.Total) + surcharge;

        // Crédito y datos fiscales se validan antes de cobrar: una venta que no se puede facturar no se cobra.
        var fiscalPlan = await accounting.PlanAsync(request, total, cancellationToken);
        var authorization = await AuthorizeCardAsync(request, total, cancellationToken);

        DeliveryOrder order;
        decimal? change;
        SalesPaymentStatus status;
        IReadOnlyList<CfdiInvoice> invoices;

        try
        {
            (var payments, status, change) = ResolveSalePayment(request.Payment, total, userId, now);

            order = new DeliveryOrder
            {
                Customer = request.Customer.Trim(),
                CustomerId = request.CustomerId,
                CustomerPhone = phone,
                Weight = request.Weight,
                DeliveryAddress = request.DeliveryAddress.Trim(),
                DeliveryMethod = request.DeliveryMethod == DeliveryMethods.Pickup ? DeliveryMethods.Pickup : DeliveryMethods.Delivery,
                // Con ubicación, el sector es la zona logística oficial; sin ella se conserva el capturado.
                Sector = zone?.ZoneName ?? request.Sector.Trim(),
                DeliveryZone = zone?.Zone,
                DeliverySurcharge = surcharge,
                DeliveryLatitude = point is { } p1 ? (decimal)p1.Latitude : null,
                DeliveryLongitude = point is { } p2 ? (decimal)p2.Longitude : null,
                CreatedAt = now,
                ScheduledDate = request.ScheduledDate is { } scheduled ? clock.ToBusinessDate(scheduled) : null,
                Status = OrderStatus.Created,
                // Folio temporal único: el definitivo (MER-VENTA-000123) se deriva del prefijo del almacén y del Id.
                ExternalFolio = $"TMP-{Guid.NewGuid():N}"[..30],
                SalesWarehouseId = request.WarehouseId,
                PaymentMethod = request.Payment.Method,
                PaymentStatus = status,
                Subtotal = lines.Sum(line => line.Subtotal),
                DiscountAmount = lines.Sum(line => line.DiscountAmount),
                IepsAmount = lines.Sum(line => line.IepsAmount),
                TaxAmount = lines.Sum(line => line.TaxAmount),
                Total = total,
                AmountPaid = payments.Sum(payment => payment.Amount),
                SalesLines = lines,
                Payments = payments,
            };

            db.DeliveryOrders.Add(order);
            await db.SaveChangesAsync(cancellationToken);
            order.ExternalFolio = await db.BuildFolioAsync(order.SalesWarehouseId, FolioTypes.Sale, order.Id, cancellationToken);

            await ApplyFulfillmentAsync(order, planned, destinationWarehouseId, userId, cancellationToken);

            await transitions.RegisterCreatedAsync(order, userId, "Ventas", cancellationToken);
            invoices = await accounting.RegisterSaleAsync(order, fiscalPlan, userId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch when (authorization?.TransactionId is not null)
        {
            // La venta no se guardó: se libera la autorización para no cobrarle al cliente.
            await gateway.VoidAsync(authorization.TransactionId!, CancellationToken.None);
            throw;
        }

        if (authorization?.TransactionId is { } transactionId)
        {
            try
            {
                await gateway.CaptureAsync(transactionId, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // La venta ya está guardada: no se responde 500 al cajero; la autorización queda para captura manual.
                logger.LogError(exception, "No se capturó el cargo {TransactionId} de la venta {Folio}; requiere captura manual en la pasarela.",
                    transactionId, order.ExternalFolio);
            }
        }

        await notifications.PublishPendingAsync(cancellationToken);
        await accounting.StampAllAsync(invoices, cancellationToken);

        logger.LogInformation("Venta {Folio}: {Lines} partidas, total {Total:0.00}, pago {Method} ({Status}) por {UserId}",
            order.ExternalFolio, lines.Count, total, request.Payment.Method, status, userId);

        return ToResponse(order, change) with { Fiscal = await accounting.SummaryAsync(order.Id, cancellationToken) };
    }

    private static SalesOrderLine BuildLine(PlannedLine plan, int warehouseId, DateTime nowUtc)
    {
        var gross = Math.Round(plan.Request.Quantity * plan.UnitPrice, 2, MidpointRounding.AwayFromZero);
        var discount = Math.Round(plan.Request.DiscountAmount ?? 0m, 2, MidpointRounding.AwayFromZero);
        if (discount > gross)
        {
            throw new BadRequestException($"Partida {plan.LineNumber}: el descuento ({discount:0.00}) supera el importe ({gross:0.00}).", "sales.discount_exceeds_amount");
        }

        var subtotal = gross - discount;
        var ieps = Math.Round(subtotal * plan.Material.IepsRate / 100m, 2, MidpointRounding.AwayFromZero);
        var tax = Math.Round((subtotal + ieps) * plan.Material.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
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
            DiscountAmount = discount,
            IepsRate = plan.Material.IepsRate,
            IepsAmount = ieps,
            TaxAmount = tax,
            Total = subtotal + ieps + tax,
            FulfillmentAction = plan.Request.FulfillmentAction,
            WarehouseId = warehouseId,
            SoldAtUtc = nowUtc,
        };
    }

    /// <summary>Cobro en línea (modo Gateway): autoriza antes de guardar y devuelve la autorización a capturar.</summary>
    private async Task<CardAuthorization?> AuthorizeCardAsync(CreateSalesOrderRequest request, decimal total, CancellationToken cancellationToken)
    {
        var payment = request.Payment;
        if (!string.Equals(payment.CardEntryMode, CardEntryModes.Gateway, StringComparison.Ordinal)) return null;

        var isCredit = payment.Method == SalesPaymentMethod.Credit;
        var instrument = isCredit ? payment.DownPaymentInstrument : ContadoInstrument(payment);
        var amount = isCredit ? Math.Round(payment.DownPayment ?? 0m, 2, MidpointRounding.AwayFromZero) : total;
        if (instrument is not (PaymentInstrument.Card or PaymentInstrument.CreditCard or PaymentInstrument.DebitCard) || amount <= 0) return null;

        if (string.IsNullOrWhiteSpace(payment.GatewayToken))
        {
            throw new BadRequestException("El cobro en línea requiere el token de la tarjeta.", "payment.token_required");
        }

        var result = await gateway.AuthorizeAsync(
            new CardChargeRequest(amount, payment.GatewayToken, $"Venta Digipac a {request.Customer.Trim()}", instrument.Value), cancellationToken);
        if (!result.Approved)
        {
            throw new BusinessRuleException($"Pago rechazado por {result.Provider}: {result.DeclineReason}", "payment.declined");
        }

        payment.Reference = result.AuthorizationCode;
        logger.LogInformation("Tarjeta autorizada por {Provider}: {Amount:0.00}, autorización {Code}", result.Provider, amount, result.AuthorizationCode);
        return result;
    }

    /// <summary>Instrumento del contado; Method=Card sin instrumento conserva el comportamiento previo (tarjeta genérica).</summary>
    public static PaymentInstrument ContadoInstrument(SalesPaymentRequest payment)
    {
        var instrument = payment.Instrument ?? (payment.Method == SalesPaymentMethod.Card ? PaymentInstrument.Card : PaymentInstrument.Cash);
        if (payment.Method == SalesPaymentMethod.Card && instrument is not (PaymentInstrument.Card or PaymentInstrument.CreditCard or PaymentInstrument.DebitCard))
        {
            throw new BadRequestException("Con forma de pago Tarjeta el instrumento debe ser tarjeta de crédito o débito.", "sales.instrument_mismatch");
        }

        return instrument;
    }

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

        var payment = BuildPayment(request.Instrument, amount, request.AmountTendered, request.Reference, userId, clock.UtcNow, request.Notes, request.CardNumber);
        var paidBefore = order.AmountPaid;

        if (order.SalesWarehouseId is { } warehouseId) await accounting.PrepareCashCutAsync(warehouseId, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        order.Payments.Add(payment);
        order.AmountPaid += amount;
        order.PaymentStatus = order.BalanceDue <= 0 ? SalesPaymentStatus.Paid : SalesPaymentStatus.Partial;
        var complements = await accounting.RegisterPaymentAsync(order, payment, paidBefore, request.GenerateComplement, userId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await accounting.StampAllAsync(complements, cancellationToken);

        logger.LogInformation("Abono de {Amount:0.00} ({Instrument}) a {Folio}; saldo {Balance:0.00}",
            amount, request.Instrument, order.ExternalFolio, order.BalanceDue);

        return ToResponse(order, payment.ChangeGiven) with { Fiscal = await accounting.SummaryAsync(order.Id, cancellationToken) };
    }

    public async Task<SalesOrderResponse> GetAsync(int orderId, CancellationToken cancellationToken)
    {
        var order = await db.DeliveryOrders.AsNoTracking()
            .Include(item => item.SalesLines)
            .Include(item => item.Payments)
            .FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new NotFoundException($"No existe el pedido #{orderId}.", "order.not_found");
        return ToResponse(order, null) with { Fiscal = await accounting.SummaryAsync(order.Id, cancellationToken) };
    }

    public static (List<SalesPayment> Payments, SalesPaymentStatus Status, decimal? Change) ResolveSalePayment(
        SalesPaymentRequest payment, decimal total, string userId, DateTime nowUtc)
    {
        switch (payment.Method)
        {
            case SalesPaymentMethod.Cash:
            case SalesPaymentMethod.Card:
            {
                if (total <= 0) return ([], SalesPaymentStatus.Paid, null);
                var instrument = ContadoInstrument(payment);
                var paid = instrument == PaymentInstrument.Cash
                    ? BuildPayment(instrument, total, payment.AmountTendered, null, userId, nowUtc, "Contado en efectivo")
                    : BuildPayment(instrument, total, null, payment.Reference, userId, nowUtc, $"Contado ({instrument})", payment.CardNumber);
                return ([paid], SalesPaymentStatus.Paid, paid.ChangeGiven);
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
                var first = BuildPayment(instrument, down, payment.AmountTendered, payment.Reference, userId, nowUtc, "Anticipo de venta a crédito", payment.CardNumber);
                return ([first], SalesPaymentStatus.Partial, first.ChangeGiven);
            }

            default:
                throw new BadRequestException("Forma de pago inválida: usa Cash, Card o Credit.", "sales.invalid_payment_method");
        }
    }

    private static SalesPayment BuildPayment(
        PaymentInstrument instrument, decimal amount, decimal? tendered, string? reference, string userId, DateTime nowUtc, string? notes,
        string? cardNumber = null)
    {
        // PCI: un número de tarjeta capturado por error en la referencia o notas se enmascara antes de guardarse.
        var cleanReference = string.IsNullOrWhiteSpace(reference) ? null : Commercial.CardMasking.Scrub(reference.Trim());
        var payment = new SalesPayment
        {
            Instrument = instrument,
            Amount = amount,
            ReceivedByUserId = userId,
            ReceivedAtUtc = nowUtc,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : Commercial.CardMasking.Scrub(notes.Trim()),
            MaskedCardNumber = instrument is PaymentInstrument.Card or PaymentInstrument.CreditCard or PaymentInstrument.DebitCard
                ? Commercial.CardMasking.Mask(cardNumber)
                : null,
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
            case PaymentInstrument.CreditCard:
            case PaymentInstrument.DebitCard:
                if (cleanReference is null || cleanReference.Length < 4)
                {
                    throw new BadRequestException("Captura el número de autorización de la tarjeta (al menos 4 caracteres).", "sales.card_reference_required");
                }

                payment.Reference = cleanReference;
                break;

            case PaymentInstrument.ElectronicWallet:
                if (cleanReference is null || cleanReference.Length < 4)
                {
                    throw new BadRequestException("Captura el folio de la operación del monedero electrónico.", "sales.wallet_reference_required");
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
                break;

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

    private async Task ApplyFulfillmentAsync(
        DeliveryOrder order, IReadOnlyList<PlannedLine> planned, int destinationWarehouseId, string userId, CancellationToken cancellationToken)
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

            // El traspaso lleva el prefijo del almacén que entrega (origen): es quien responde por la salida.
            var folio = await db.BuildFolioAsync(group.Key, FolioTypes.Transfer, order.Id, cancellationToken,
                transferGroups.Count == 1 ? null : index + 1);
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
            var folio = await db.BuildFolioAsync(order.SalesWarehouseId, FolioTypes.Requisition, order.Id, cancellationToken,
                purchaseGroups.Count == 1 ? null : index + 1);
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
            line.Quantity, line.UnitPrice, line.TaxRate, line.Subtotal, line.TaxAmount, line.Total, line.FulfillmentAction,
            line.DiscountAmount, line.IepsAmount)).ToList(),
        order.Payments.OrderBy(payment => payment.ReceivedAtUtc).Select(payment => new SalesPaymentResponse(
            payment.Id, payment.Instrument.ToString(), payment.Amount, payment.AmountTendered, payment.ChangeGiven,
            payment.Reference, payment.ReceivedAtUtc, payment.MaskedCardNumber)).ToList(),
        change,
        DiscountAmount: order.DiscountAmount,
        IepsAmount: order.IepsAmount);
}
