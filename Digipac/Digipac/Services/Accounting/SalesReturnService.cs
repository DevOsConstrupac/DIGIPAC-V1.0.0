using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Commercial;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

/// <summary>
/// Devoluciones parciales o totales (incluida la cancelación de una venta ya cobrada) en una sola transacción:
/// nota de crédito CFDI tipo E relacionada al UUID original, reembolso que descuenta el corte de caja de la sucursal o
/// aplicación contra la CxC, reingreso al almacén de lo que ya había salido (o liberación de lo apartado) y póliza de
/// egreso cuadrada. La nota de crédito se timbra después del commit, como el resto de los CFDI.
/// </summary>
public sealed class SalesReturnService(
    AppDbContext db,
    CfdiService cfdi,
    AccountingPostingService posting,
    CashRegisterService cashRegister,
    InventoryPostingService inventory,
    SalesReservationService reservations,
    IUserScope scope,
    IBusinessClock clock,
    ICurrentUser currentUser,
    ILogger<SalesReturnService> logger,
    IConfiguration? configuration = null)
{
    /// <summary>Por encima de este total (MXN) la devolución la registra Contabilidad, IT o un Supervisor, no el vendedor.</summary>
    public decimal ApprovalThreshold => configuration?.GetValue("Returns:ApprovalThresholdMxn", 3000m) ?? 3000m;

    private static readonly string[] ThresholdApprovers = [AppRoles.Accounting, AppRoles.IT, AppRoles.Supervisor, AppRoles.Administrator, AppRoles.Direction];

    private static readonly PaymentInstrument[] CardInstruments = [PaymentInstrument.CreditCard, PaymentInstrument.DebitCard, PaymentInstrument.Card];

    public async Task<ReturnableSale> GetReturnableAsync(int orderId, CancellationToken cancellationToken)
    {
        var order = await LoadOrderAsync(orderId, tracking: false, cancellationToken);
        var invoice = await IncomeInvoiceAsync(order.Id, cancellationToken);
        var returned = await ReturnedByLineAsync(order.Id, cancellationToken);
        var lines = order.SalesLines.OrderBy(line => line.LineNumber).Select(line =>
        {
            var done = returned.GetValueOrDefault(line.Id).Quantity;
            return new ReturnableLine(line.Id, line.MaterialId, line.SourceKey, line.Description, line.UnitOfMeasure, line.Quantity, done,
                Math.Max(0m, line.Quantity - done), line.UnitPrice, line.TaxRate);
        }).ToList();

        return new ReturnableSale(order.Id, order.ExternalFolio, order.Customer, order.Total, order.AmountPaid, order.ReturnedAmount, order.RefundedAmount,
            order.BalanceDue, invoice?.Status.ToString(), invoice?.Uuid, order.PaymentMethod == SalesPaymentMethod.Credit, lines,
            await ListAsync(order.Id, null, null, cancellationToken));
    }

    public async Task<SalesReturnResponse> CreateAsync(int orderId, CreateSalesReturnRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var method = Enum.Parse<RefundMethod>(request.RefundMethod, ignoreCase: true);
        var order = await LoadOrderAsync(orderId, tracking: true, cancellationToken);
        var warehouseId = order.SalesWarehouseId
                          ?? throw new BusinessRuleException("La venta no tiene sucursal: no se puede registrar el reembolso en un corte de caja.", "returns.no_branch");

        var original = await IncomeInvoiceAsync(order.Id, cancellationToken);
        if (original is null || original.Status is CfdiStatus.Pending or CfdiStatus.Error)
        {
            throw new BusinessRuleException(
                "La factura de la venta aún no está timbrada: corrígela y tímbrala desde el monitor fiscal antes de emitir la nota de crédito.",
                "returns.invoice_not_stamped");
        }

        if (original.Status == CfdiStatus.Cancelled)
        {
            throw new ConflictException("La factura de la venta está cancelada ante el SAT: no admite nota de crédito.", "returns.invoice_cancelled");
        }

        var returned = await ReturnedByLineAsync(order.Id, cancellationToken);
        var reasonCode = string.IsNullOrWhiteSpace(request.ReasonCode) ? null : request.ReasonCode.Trim();
        if (reasonCode is not null && !ReturnReasonCodes.All.ContainsKey(reasonCode))
        {
            throw new BadRequestException($"Motivo de devolución desconocido: {reasonCode}.", "returns.invalid_reason_code");
        }

        // Si una partida llega varias veces, basta una marcada como dañada para mandarla a cuarentena.
        var requested = request.ReturnAll
            ? order.SalesLines.Select(line => (Line: line, Quantity: line.Quantity - returned.GetValueOrDefault(line.Id).Quantity, Condition: request.AllCondition))
                .Where(item => item.Quantity > 0).ToList()
            : request.Lines.GroupBy(item => item.SalesOrderLineId).Select(group =>
            {
                var line = order.SalesLines.FirstOrDefault(item => item.Id == group.Key)
                           ?? throw new BadRequestException($"La partida #{group.Key} no pertenece a la venta.", "returns.foreign_line");
                return (Line: line, Quantity: group.Sum(item => item.Quantity),
                    Condition: group.Any(item => item.Condition == ReturnCondition.Damaged) ? ReturnCondition.Damaged : ReturnCondition.Good);
            }).ToList();

        if (requested.Count == 0) throw new BusinessRuleException("No hay partidas pendientes de devolver.", "returns.nothing_to_return");

        var salesReturn = new SalesReturn
        {
            DeliveryOrderId = order.Id,
            WarehouseId = warehouseId,
            CustomerId = order.CustomerId,
            Reason = request.Reason.Trim(),
            ReasonCode = reasonCode,
            RefundMethod = method,
            RefundReference = string.IsNullOrWhiteSpace(request.RefundReference) ? null : CardMasking.Scrub(request.RefundReference.Trim()),
            CreatedAtUtc = clock.UtcNow,
            CreatedByUserId = userId,
        };

        foreach (var (line, quantity, condition) in requested)
        {
            var previous = returned.GetValueOrDefault(line.Id);
            var remaining = line.Quantity - previous.Quantity;
            if (quantity > remaining + 0.0005m)
            {
                throw new BusinessRuleException(
                    $"{line.SourceKey}: solo quedan {remaining:0.###} {line.UnitOfMeasure} por devolver (se vendieron {line.Quantity:0.###}).", "returns.quantity_exceeded");
            }

            // La última devolución de la partida toma el remanente exacto para que lo devuelto sume lo facturado.
            var closes = quantity >= remaining - 0.0005m;
            decimal Part(decimal lineAmount, decimal previousAmount) => closes
                ? lineAmount - previousAmount
                : Math.Round(lineAmount * quantity / line.Quantity, 2, MidpointRounding.AwayFromZero);

            var subtotal = Part(line.Subtotal, previous.Subtotal);
            var tax = Part(line.TaxAmount, previous.Tax);
            var ieps = Part(line.IepsAmount, previous.Ieps);
            salesReturn.Lines.Add(new SalesReturnLine
            {
                SalesOrderLineId = line.Id,
                MaterialId = line.MaterialId,
                WarehouseId = line.WarehouseId,
                SourceKey = line.SourceKey,
                Description = line.Description,
                UnitOfMeasure = line.UnitOfMeasure,
                Quantity = closes ? remaining : quantity,
                UnitPrice = Math.Round(subtotal / (closes ? remaining : quantity), 4),
                TaxRate = line.TaxRate,
                IepsRate = line.IepsRate,
                Subtotal = subtotal,
                TaxAmount = tax,
                IepsAmount = ieps,
                Total = subtotal + tax + ieps,
                Condition = condition,
            });
        }

        salesReturn.Subtotal = salesReturn.Lines.Sum(line => line.Subtotal);
        salesReturn.TaxAmount = salesReturn.Lines.Sum(line => line.TaxAmount);
        salesReturn.IepsAmount = salesReturn.Lines.Sum(line => line.IepsAmount);
        salesReturn.Total = salesReturn.Subtotal + salesReturn.TaxAmount + salesReturn.IepsAmount;
        salesReturn.Kind = order.SalesLines.All(line =>
            line.Quantity - returned.GetValueOrDefault(line.Id).Quantity - salesReturn.Lines.Where(item => item.SalesOrderLineId == line.Id).Sum(item => item.Quantity) <= 0.0005m)
            ? SalesReturnKind.Total
            : SalesReturnKind.Partial;

        // Dinero: lo devuelto primero reduce lo que el cliente aún debe; solo lo cobrado de más se reembolsa.
        var netPaid = order.AmountPaid - order.RefundedAmount;
        var netTotalAfter = order.Total - order.ReturnedAmount - salesReturn.Total;
        salesReturn.RefundAmount = Math.Clamp(netPaid - netTotalAfter, 0m, salesReturn.Total);
        salesReturn.AppliedToReceivable = salesReturn.Total - salesReturn.RefundAmount;

        var refundInstrument = ValidateRefund(order, salesReturn, method);

        if (salesReturn.Total > ApprovalThreshold && !currentUser.IsInAnyRole(ThresholdApprovers))
        {
            throw new ForbiddenException(
                $"La devolución suma {salesReturn.Total:C} y supera {ApprovalThreshold:C}: la registra Contabilidad o un Supervisor.", "returns.approval_required");
        }

        // Con turno abierto, el reembolso en efectivo sale de ese cajón y no puede superar lo que debe haber en él.
        if (refundInstrument == PaymentInstrument.Cash && salesReturn.RefundAmount > 0
            && await cashRegister.OpenShiftAsync(userId, warehouseId, cancellationToken) is { } shift)
        {
            var available = await cashRegister.ExpectedCashAsync(shift, cancellationToken);
            if (salesReturn.RefundAmount > available)
            {
                throw new BusinessRuleException(
                    $"En tu caja debe haber {available:C}: no alcanza para reembolsar {salesReturn.RefundAmount:C} en efectivo.", "returns.cash_insufficient");
            }
        }

        await cashRegister.EnsureOpenCutAsync(warehouseId, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        db.SalesReturns.Add(salesReturn);
        order.ReturnedAmount += salesReturn.Total;
        order.RefundedAmount += salesReturn.RefundAmount;


        if (salesReturn.RefundAmount > 0)
        {
            var refund = new SalesPayment
            {
                DeliveryOrderId = order.Id,
                Instrument = refundInstrument!.Value,
                Amount = -salesReturn.RefundAmount,
                Reference = salesReturn.RefundReference,
                ReceivedByUserId = userId,
                ReceivedAtUtc = clock.UtcNow,
                Notes = $"Reembolso por devolución: {salesReturn.Reason}",
                IsRefund = true,
            };
            await cashRegister.AssignAsync(refund, warehouseId, cancellationToken);
            db.SalesPayments.Add(refund);
            salesReturn.RefundPayment = refund;
        }

        if (salesReturn.AppliedToReceivable > 0 &&
            await db.AccountsReceivable.FirstOrDefaultAsync(item => item.DeliveryOrderId == order.Id && item.Status == ReceivableStatus.Open, cancellationToken) is { } receivable)
        {
            receivable.Balance = Math.Max(0m, receivable.Balance - salesReturn.AppliedToReceivable);
            if (receivable.Balance == 0m)
            {
                receivable.Status = ReceivableStatus.Paid;
                receivable.PaidAtUtc = clock.UtcNow;
            }
        }

        await RestockAsync(order.Id, salesReturn, userId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var creditNote = cfdi.CreateCreditNote(salesReturn, original, SatCatalogs.PaymentFormFor(refundInstrument ?? MainInstrument(order)), userId);
        creditNote.SalesReturnId = salesReturn.Id;
        salesReturn.CreditNoteInvoice = creditNote;
        posting.PostReturn(order, salesReturn, refundInstrument, userId);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Devolución {Folio} de la venta {OrderId}: total {Total:0.00}, reembolso {Refund:0.00} ({Method}), aplicado a CxC {Applied:0.00}",
            salesReturn.Folio, order.Id, salesReturn.Total, salesReturn.RefundAmount, method, salesReturn.AppliedToReceivable);

        try
        {
            await cfdi.StampAsync(creditNote.Id, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // La nota queda pendiente/en error y el CfdiStampingWorker la reintenta; la devolución ya es definitiva.
            logger.LogWarning(exception, "La nota de crédito {Id} no se timbró de inmediato.", creditNote.Id);
        }

        return (await ListAsync(order.Id, salesReturn.Id, null, cancellationToken))[0];
    }

    public async Task<IReadOnlyList<SalesReturnResponse>> ListAsync(int? orderId, int? returnId, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.SalesReturns.AsNoTracking().Include(item => item.Lines).AsQueryable();
        if (orderId is { } order) query = query.Where(item => item.DeliveryOrderId == order);
        if (returnId is { } id) query = query.Where(item => item.Id == id);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        var items = await query.OrderByDescending(item => item.Id).Take(500).ToListAsync(cancellationToken);

        var orderIds = items.Select(item => item.DeliveryOrderId).Distinct().ToList();
        var folios = await db.DeliveryOrders.AsNoTracking().Where(item => orderIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.ExternalFolio, cancellationToken);
        var noteIds = items.Where(item => item.CreditNoteInvoiceId != null).Select(item => item.CreditNoteInvoiceId!.Value).ToList();
        var notes = await db.CfdiInvoices.AsNoTracking().Where(item => noteIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Status, item.Uuid, item.RelatedInvoiceId }).ToDictionaryAsync(item => item.Id, cancellationToken);
        var relatedIds = notes.Values.Where(item => item.RelatedInvoiceId != null).Select(item => item.RelatedInvoiceId!.Value).ToList();
        var related = await db.CfdiInvoices.AsNoTracking().Where(item => relatedIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Uuid, cancellationToken);

        return items.Select(item =>
        {
            var note = item.CreditNoteInvoiceId is { } noteId ? notes.GetValueOrDefault(noteId) : null;
            return new SalesReturnResponse(item.Id, item.Folio, item.DeliveryOrderId, folios.GetValueOrDefault(item.DeliveryOrderId), item.WarehouseId,
                item.Kind.ToString(), item.Reason, item.Subtotal, item.TaxAmount, item.IepsAmount, item.Total, item.AppliedToReceivable, item.RefundAmount,
                item.RefundMethod.ToString(), item.RefundReference, item.CreditNoteInvoiceId, note?.Status.ToString(), note?.Uuid,
                note?.RelatedInvoiceId is { } relatedId ? related.GetValueOrDefault(relatedId) : null, item.CreatedAtUtc, item.CreatedByUserId,
                item.Lines.Select(line => new SalesReturnLineResponse(line.SalesOrderLineId, line.MaterialId, line.SourceKey, line.Description, line.Quantity,
                    line.UnitPrice, line.Subtotal, line.TaxAmount, line.Total, line.RestockedQuantity, line.ReleasedQuantity)).ToList());
        }).ToList();
    }

    /// <summary>Devuelve el instrumento del reembolso (null si todo se aplica a la CxC).</summary>
    private static PaymentInstrument? ValidateRefund(DeliveryOrder order, SalesReturn salesReturn, RefundMethod method)
    {
        if (salesReturn.RefundAmount <= 0)
        {
            salesReturn.RefundMethod = RefundMethod.CreditToReceivable;
            return null;
        }

        if (method == RefundMethod.CreditToReceivable)
        {
            throw new BusinessRuleException(
                $"Hay {salesReturn.RefundAmount:C} cobrados de más que deben regresarse al cliente: elige efectivo, transferencia o reverso a la tarjeta.",
                "returns.refund_required");
        }

        if (method is RefundMethod.BankTransfer or RefundMethod.CardReversal && string.IsNullOrWhiteSpace(salesReturn.RefundReference))
        {
            throw new BadRequestException("Captura la referencia del reembolso (clave de rastreo SPEI o folio del reverso).", "returns.reference_required");
        }

        if (method == RefundMethod.CardReversal)
        {
            var card = order.Payments.Where(payment => !payment.IsRefund && CardInstruments.Contains(payment.Instrument))
                .OrderByDescending(payment => payment.Amount).FirstOrDefault()
                ?? throw new BusinessRuleException("La venta no se cobró con tarjeta: el reembolso no puede ser un reverso.", "returns.no_card_payment");
            var cardPaid = order.Payments.Where(payment => CardInstruments.Contains(payment.Instrument)).Sum(payment => payment.Amount);
            if (salesReturn.RefundAmount > cardPaid + 0.004m)
            {
                throw new BusinessRuleException($"El reverso no puede exceder lo cobrado con tarjeta ({cardPaid:C}).", "returns.reversal_exceeds_card");
            }

            return card.Instrument;
        }

        return method == RefundMethod.Cash ? PaymentInstrument.Cash : PaymentInstrument.BankTransfer;
    }

    /// <summary>Lo que seguía apartado se libera; lo que ya salió del almacén vuelve a existencia con su costo promedio.</summary>
    private async Task RestockAsync(int orderId, SalesReturn salesReturn, string userId, CancellationToken cancellationToken)
    {
        var pending = (await reservations.GetPendingAsync(orderId, cancellationToken))
            .ToDictionary(item => (item.WarehouseId, item.MaterialId), item => item.Pending);
        var note = $"Devolución: {salesReturn.Reason}";

        // Lo que salió físicamente (despachos) menos lo que ya regresó en devoluciones anteriores. En una venta cancelada
        // el apartado ya se liberó: solo vuelve a existencia lo que de verdad se entregó.
        var reference = orderId.ToString();
        var dispatched = (await db.InventoryMovements.AsNoTracking()
                .Where(item => item.ReferenceType == MovementReference.DeliveryOrderType && item.ReferenceId == reference &&
                               item.MovementType == InventoryMovementType.SaleDispatch)
                .GroupBy(item => new { item.WarehouseId, item.MaterialId })
                .Select(group => new { group.Key.WarehouseId, group.Key.MaterialId, Quantity = group.Sum(item => item.Quantity) })
                .ToListAsync(cancellationToken))
            .ToDictionary(item => (item.WarehouseId, item.MaterialId), item => Math.Abs(item.Quantity));
        var restockedBefore = await db.SalesReturnLines.AsNoTracking()
            .Where(line => db.SalesReturns.Any(item => item.Id == line.SalesReturnId && item.DeliveryOrderId == orderId))
            .GroupBy(line => new { line.WarehouseId, line.MaterialId })
            .Select(group => new { group.Key.WarehouseId, group.Key.MaterialId, Quantity = group.Sum(item => item.RestockedQuantity) })
            .ToListAsync(cancellationToken);
        foreach (var row in restockedBefore)
        {
            if (dispatched.TryGetValue((row.WarehouseId, row.MaterialId), out var value)) dispatched[(row.WarehouseId, row.MaterialId)] = value - row.Quantity;
        }

        foreach (var line in salesReturn.Lines)
        {
            var stock = await inventory.GetOrCreateStockAsync(line.WarehouseId, line.MaterialId, 0m, cancellationToken);
            var reserved = pending.GetValueOrDefault((line.WarehouseId, line.MaterialId));
            var release = Math.Min(reserved, line.Quantity);
            if (release > 0)
            {
                inventory.ReleaseReservation(stock, release, MovementReference.ForOrder(orderId, userId, note));
                pending[(line.WarehouseId, line.MaterialId)] = reserved - release;
                line.ReleasedQuantity = release;
            }

            var key = (line.WarehouseId, line.MaterialId);
            var restock = Math.Min(line.Quantity - release, Math.Max(0m, dispatched.GetValueOrDefault(key)));
            dispatched[key] = dispatched.GetValueOrDefault(key) - restock;
            if (restock > 0 && line.Condition == ReturnCondition.Damaged)
            {
                // Dañado: no vuelve a la existencia disponible; queda en cuarentena para revisión (decisión 5).
                db.QuarantineItems.Add(new QuarantineItem
                {
                    WarehouseId = line.WarehouseId,
                    MaterialId = line.MaterialId,
                    SalesReturnLine = line,
                    Quantity = restock,
                    UnitCost = stock.AverageUnitCost,
                    Reason = $"Devolución de cliente (venta #{orderId}): {salesReturn.Reason}",
                    CreatedByUserId = userId,
                    CreatedAtUtc = clock.UtcNow,
                });
                line.QuarantinedQuantity = restock;
            }
            else if (restock > 0)
            {
                inventory.Receive(stock, restock, stock.AverageUnitCost, InventoryMovementType.Return, MovementReference.ForOrder(orderId, userId, note));
                line.RestockedQuantity = restock;
            }
        }
    }

    private static PaymentInstrument MainInstrument(DeliveryOrder order) =>
        order.Payments.Where(payment => !payment.IsRefund).OrderByDescending(payment => payment.Amount).Select(payment => (PaymentInstrument?)payment.Instrument)
            .FirstOrDefault() ?? PaymentInstrument.Cash;

    private async Task<DeliveryOrder> LoadOrderAsync(int orderId, bool tracking, CancellationToken cancellationToken)
    {
        var query = db.DeliveryOrders.Include(item => item.SalesLines).Include(item => item.Payments).AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        var order = await query.FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
                    ?? throw new NotFoundException($"No existe el pedido #{orderId}.", "order.not_found");
        if (order.PaymentMethod is null || order.SalesLines.Count == 0)
        {
            throw new BusinessRuleException("Solo las ventas registradas en Ventas admiten devolución con nota de crédito.", "returns.not_a_sale");
        }

        if (!(await scope.RequireAsync(cancellationToken)).Allows(order.SalesWarehouseId))
        {
            throw new ForbiddenException("La venta pertenece a otra sucursal.", "scope.foreign_warehouse");
        }

        return order;
    }

    private Task<CfdiInvoice?> IncomeInvoiceAsync(int orderId, CancellationToken cancellationToken) =>
        db.CfdiInvoices.AsNoTracking().Where(item => item.DeliveryOrderId == orderId && item.Type == CfdiType.Income)
            .OrderByDescending(item => item.Status == CfdiStatus.Stamped).ThenByDescending(item => item.Id).FirstOrDefaultAsync(cancellationToken);

    private async Task<Dictionary<int, (decimal Quantity, decimal Subtotal, decimal Tax, decimal Ieps)>> ReturnedByLineAsync(int orderId, CancellationToken cancellationToken)
    {
        var rows = await db.SalesReturnLines.AsNoTracking()
            .Where(line => db.SalesReturns.Any(item => item.Id == line.SalesReturnId && item.DeliveryOrderId == orderId))
            .GroupBy(line => line.SalesOrderLineId)
            .Select(group => new { group.Key, Quantity = group.Sum(item => item.Quantity), Subtotal = group.Sum(item => item.Subtotal),
                Tax = group.Sum(item => item.TaxAmount), Ieps = group.Sum(item => item.IepsAmount) })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(row => row.Key, row => (row.Quantity, row.Subtotal, row.Tax, row.Ieps));
    }
}
