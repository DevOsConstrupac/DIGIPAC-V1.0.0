using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public static class SupplierReturnActions
{
    public const string Approve = "approve";
    public const string Cancel = "cancel";
    public const string Settle = "settle";
}

/// <summary>
/// Devoluciones a proveedor y cuarentena. Una devolución parte de una recepción ya facturada (MXN): no puede exceder lo
/// aceptado menos lo ya devuelto ni la existencia libre. La captura uno y la autoriza otro (doble autorización); al
/// autorizarse sale del kárdex (SupplierReturn) al costo de la recepción y queda saldo a favor (201.01 contra 115.01),
/// que se aplica a una factura por pagar cuando llega la nota de crédito, o entra a tesorería como reembolso.
/// La cuarentena guarda lo que el cliente devolvió dañado hasta revisarlo.
/// </summary>
public sealed class SupplierReturnService(
    AppDbContext db,
    ICurrentUser currentUser,
    IBusinessClock clock,
    InventoryPostingService inventory,
    AccountingPostingService accounting,
    TreasuryService treasury)
{
    private static readonly string[] Approvers = [AppRoles.IT, AppRoles.Purchasing, AppRoles.Supervisor, AppRoles.Administrator, AppRoles.Direction];
    private static readonly string[] Settlers = [AppRoles.IT, AppRoles.Accounting];

    // ---------------------------------------------------------------- Consulta

    public async Task<ReturnableReceipt> ReturnableAsync(int receiptId, CancellationToken cancellationToken)
    {
        var receipt = await db.PurchaseReceipts.AsNoTracking().Include(item => item.Lines)
                          .FirstOrDefaultAsync(item => item.Id == receiptId, cancellationToken)
                      ?? throw new NotFoundException($"No existe la recepción #{receiptId}.", "supplier_return.receipt_not_found");
        var supplier = receipt.SupplierId is { } supplierId
            ? await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == supplierId, cancellationToken)
            : null;
        var invoice = await InvoiceForAsync(receipt.Id, cancellationToken);
        var returned = await ReturnedAsync(receipt.Id, cancellationToken);
        var lines = new List<ReturnableReceiptLine>();
        foreach (var line in receipt.Lines.Where(item => item.IsInventoryTracked && item.MaterialId != null).OrderBy(item => item.LineNumber))
        {
            var stock = await inventory.FindStockAsync(receipt.WarehouseId, line.MaterialId!.Value, cancellationToken);
            var done = returned.GetValueOrDefault(line.Id);
            lines.Add(new ReturnableReceiptLine(line.Id, line.MaterialId.Value, line.PartNumber, line.Description, line.AcceptedQuantity, done,
                Math.Max(0m, line.AcceptedQuantity - done), stock?.AvailableQuantity ?? 0m, line.UnitCostMxn));
        }

        return new ReturnableReceipt(receipt.Id, receipt.Folio, receipt.SupplierId ?? 0, supplier?.LegalName ?? "Sin proveedor", receipt.WarehouseId,
            receipt.Currency, invoice?.Folio, lines);
    }

    /// <summary>
    /// Buscador de recepciones devolvibles: facturadas, en MXN y con algo aceptado sin devolver. Busca por folio de
    /// recepción o de factura, documento del proveedor o razón social (los folios se arman en memoria).
    /// </summary>
    public async Task<IReadOnlyList<ReturnableReceiptSummary>> SearchReceiptsAsync(string? search, int? supplierId, CancellationToken cancellationToken)
    {
        var links = db.SupplierInvoiceReceipts.AsNoTracking().Where(link => link.IsActive
            && link.SupplierInvoice.Status != SupplierInvoiceStatus.Cancelled && link.SupplierInvoice.Status != SupplierInvoiceStatus.Rejected);
        var query = db.PurchaseReceipts.AsNoTracking().Where(item => item.Currency == Currencies.Mxn && item.SupplierId != null
            && links.Any(link => link.PurchaseReceiptId == item.Id));
        if (supplierId is { } supplier) query = query.Where(item => item.SupplierId == supplier);
        var receipts = await query.OrderByDescending(item => item.Id).Take(400)
            .Select(item => new
            {
                item.Id, item.FolioPrefix, item.SupplierId, item.WarehouseId, item.SupplierDocument, item.ReceivedAtUtc,
                Accepted = item.Lines.Where(line => line.IsInventoryTracked && line.MaterialId != null).Sum(line => (decimal?)line.AcceptedQuantity) ?? 0m,
                Value = item.Lines.Where(line => line.IsInventoryTracked && line.MaterialId != null).Sum(line => (decimal?)line.TotalCostMxn) ?? 0m,
            })
            .ToListAsync(cancellationToken);
        var ids = receipts.Select(item => item.Id).ToList();
        var invoices = (await links.Where(link => ids.Contains(link.PurchaseReceiptId))
                .Select(link => new { link.PurchaseReceiptId, link.SupplierInvoice.Id, link.SupplierInvoice.FolioPrefix, link.SupplierInvoice.Series, link.SupplierInvoice.SupplierFolio })
                .ToListAsync(cancellationToken))
            .GroupBy(item => item.PurchaseReceiptId).ToDictionary(group => group.Key, group => group.First());
        var returned = (await (from line in db.SupplierReturnLines.AsNoTracking()
                    join header in db.SupplierReturns.AsNoTracking() on line.SupplierReturnId equals header.Id
                    where ids.Contains(header.PurchaseReceiptId) && header.Status != SupplierReturnStatus.Cancelled
                    select new { header.PurchaseReceiptId, line.Quantity })
                .ToListAsync(cancellationToken))
            .GroupBy(item => item.PurchaseReceiptId).ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));
        var supplierIds = receipts.Select(item => item.SupplierId!.Value).Distinct().ToList();
        var suppliers = await db.Suppliers.AsNoTracking().Where(item => supplierIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.LegalName, cancellationToken);

        var term = search?.Trim();
        return receipts
            .Where(item => invoices.ContainsKey(item.Id))
            .Select(item =>
            {
                var invoice = invoices[item.Id];
                var pending = item.Accepted - returned.GetValueOrDefault(item.Id);
                return new ReturnableReceiptSummary(item.Id, Folios.Build(item.FolioPrefix, FolioTypes.PurchaseReceipt, item.Id), item.SupplierId!.Value,
                    suppliers.GetValueOrDefault(item.SupplierId.Value) ?? string.Empty, item.WarehouseId, item.SupplierDocument, item.ReceivedAtUtc, invoice.Id,
                    Folios.Build(invoice.FolioPrefix, FolioTypes.SupplierInvoice, invoice.Id), $"{invoice.Series}{invoice.SupplierFolio}", item.Value, Math.Max(0m, pending));
            })
            .Where(item => item.PendingQuantity > 0)
            .Where(item => string.IsNullOrEmpty(term) || Matches(term, item.ReceiptFolio, item.InvoiceFolio, item.SupplierInvoiceFolio, item.SupplierDocument, item.SupplierName))
            .Take(50)
            .ToList();
    }

    /// <summary>Facturas por pagar en MXN del proveedor de la devolución, para aplicar la nota de crédito; primero la de la recepción.</summary>
    public async Task<IReadOnlyList<CreditTargetInvoice>> OpenInvoicesAsync(int id, CancellationToken cancellationToken)
    {
        var supplierReturn = await db.SupplierReturns.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                             ?? throw new NotFoundException($"No existe la devolución a proveedor #{id}.", "supplier_return.not_found");
        var source = await InvoiceForAsync(supplierReturn.PurchaseReceiptId, cancellationToken);
        var invoices = await db.SupplierInvoices.AsNoTracking()
            .Where(item => item.SupplierId == supplierReturn.SupplierId && item.Currency == Currencies.Mxn && item.Status == SupplierInvoiceStatus.Open && item.Balance > 0)
            .OrderBy(item => item.DueDate).Take(100).ToListAsync(cancellationToken);
        return invoices
            .OrderByDescending(item => item.Id == source?.Id)
            .Select(item => new CreditTargetInvoice(item.Id, item.Folio, $"{item.Series}{item.SupplierFolio}", item.Uuid, item.IssueDate, item.DueDate, item.Total,
                item.Balance, item.Id == source?.Id))
            .ToList();
    }

    public async Task<IReadOnlyList<SupplierReturnResponse>> ListAsync(string? status, int? supplierId, CancellationToken cancellationToken)
    {
        var query = Query();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = Enum.TryParse<SupplierReturnStatus>(status, ignoreCase: true, out var parsed)
                ? query.Where(item => item.Status == parsed)
                : throw new BadRequestException($"Estatus desconocido: {status}.", "supplier_return.invalid_status");
        }

        if (supplierId is { } supplier) query = query.Where(item => item.SupplierId == supplier);
        var items = await query.OrderByDescending(item => item.Id).Take(300).ToListAsync(cancellationToken);
        return await ToResponsesAsync(items, cancellationToken);
    }

    public async Task<SupplierReturnResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var item = await Query().FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken)
                   ?? throw new NotFoundException($"No existe la devolución a proveedor #{id}.", "supplier_return.not_found");
        return (await ToResponsesAsync([item], cancellationToken))[0];
    }

    // ---------------------------------------------------------------- Flujo

    public async Task<SupplierReturnResponse> CreateAsync(CreateSupplierReturnRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var receipt = await db.PurchaseReceipts.Include(item => item.Lines).FirstOrDefaultAsync(item => item.Id == request.PurchaseReceiptId, cancellationToken)
                      ?? throw new NotFoundException($"No existe la recepción #{request.PurchaseReceiptId}.", "supplier_return.receipt_not_found");
        if (receipt.SupplierId is null) throw new BusinessRuleException("La recepción no tiene proveedor.", "supplier_return.no_supplier");
        if (receipt.Currency != Currencies.Mxn)
        {
            throw new BusinessRuleException("Las devoluciones a proveedor de compras en USD aún no se registran en el sistema.", "supplier_return.currency_not_supported");
        }

        if (await InvoiceForAsync(receipt.Id, cancellationToken) is null)
        {
            throw new BusinessRuleException(
                "La recepción aún no está facturada: rechaza el material en la recepción o espera la factura del proveedor.", "supplier_return.receipt_not_invoiced");
        }

        var returned = await ReturnedAsync(receipt.Id, cancellationToken);
        var warehouse = await db.Warehouses.AsNoTracking().FirstAsync(item => item.Id == receipt.WarehouseId, cancellationToken);
        var supplierReturn = new SupplierReturn
        {
            FolioPrefix = warehouse.FolioPrefix,
            SupplierId = receipt.SupplierId.Value,
            WarehouseId = receipt.WarehouseId,
            PurchaseReceiptId = receipt.Id,
            Reason = request.Reason.Trim(),
            Currency = Currencies.Mxn,
            RequestedByUserId = userId,
            RequestedAtUtc = clock.UtcNow,
        };

        foreach (var group in request.Lines.GroupBy(item => item.PurchaseReceiptLineId))
        {
            var line = receipt.Lines.FirstOrDefault(item => item.Id == group.Key)
                       ?? throw new BadRequestException($"La partida #{group.Key} no pertenece a la recepción.", "supplier_return.foreign_line");
            if (!line.IsInventoryTracked || line.MaterialId is null)
            {
                throw new BusinessRuleException($"{line.PartNumber} no es inventariable: no se devuelve por esta vía.", "supplier_return.not_inventory");
            }

            var quantity = Math.Round(group.Sum(item => item.Quantity), 3);
            var returnable = line.AcceptedQuantity - returned.GetValueOrDefault(line.Id);
            if (quantity > returnable + 0.0005m)
            {
                throw new BusinessRuleException($"{line.PartNumber}: se aceptaron {line.AcceptedQuantity:0.###} y quedan {returnable:0.###} por devolver.",
                    "supplier_return.quantity_exceeded");
            }

            await EnsureAvailableAsync(receipt.WarehouseId, line.MaterialId.Value, quantity, line.PartNumber, cancellationToken);
            supplierReturn.Lines.Add(new SupplierReturnLine
            {
                PurchaseReceiptLineId = line.Id,
                MaterialId = line.MaterialId.Value,
                Quantity = quantity,
                UnitCostMxn = line.UnitCostMxn,
                TotalMxn = Money(quantity * line.UnitCostMxn),
            });
        }

        supplierReturn.CreditAmount = supplierReturn.Lines.Sum(item => item.TotalMxn);
        db.SupplierReturns.Add(supplierReturn);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(supplierReturn.Id, cancellationToken);
    }

    /// <summary>Segunda autorización: sale del kárdex al costo de la recepción y genera el saldo a favor con su póliza.</summary>
    public async Task<SupplierReturnResponse> ApproveAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var supplierReturn = await TrackedAsync(id, cancellationToken);
        if (supplierReturn.Status != SupplierReturnStatus.Requested) throw new ConflictException("La devolución no está pendiente de autorizar.", "supplier_return.not_requested");
        if (!currentUser.IsInAnyRole(Approvers)) throw new ForbiddenException("Autorizan Compras, un Supervisor o Dirección.", "supplier_return.not_approver");
        if (supplierReturn.RequestedByUserId == userId)
        {
            throw new ForbiddenException("Quien captura la devolución no la autoriza (doble autorización).", "supplier_return.self_approval");
        }

        await using var transaction = await BeginAsync(cancellationToken);
        var note = $"Devolución a proveedor {supplierReturn.Folio}: {supplierReturn.Reason}";
        foreach (var line in supplierReturn.Lines)
        {
            var stock = await inventory.FindStockAsync(supplierReturn.WarehouseId, line.MaterialId, cancellationToken)
                        ?? throw new BusinessRuleException($"No hay existencia del material {line.MaterialId}.", "inventory.insufficient_stock");
            inventory.Issue(stock, line.Quantity, InventoryMovementType.SupplierReturn, fromReserved: false,
                MovementReference.ForSupplierReturn(supplierReturn.Id, userId, note));
        }

        supplierReturn.Status = SupplierReturnStatus.Approved;
        supplierReturn.ApprovedByUserId = userId;
        supplierReturn.ApprovedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var reference = supplierReturn.Id.ToString();
        var movements = db.InventoryMovements.Local
            .Where(item => item.MovementType == InventoryMovementType.SupplierReturn && item.ReferenceId == reference).ToList();
        foreach (var line in supplierReturn.Lines) line.InventoryMovementId = movements.FirstOrDefault(item => item.MaterialId == line.MaterialId)?.Id;
        accounting.PostSupplierReturn(supplierReturn, supplierReturn.Supplier.LegalName, userId);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<SupplierReturnResponse> CancelAsync(int id, CancelPayablesDocumentRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var supplierReturn = await TrackedAsync(id, cancellationToken);
        if (supplierReturn.Status != SupplierReturnStatus.Requested)
        {
            throw new ConflictException("Solo se cancela una devolución que aún no sale del almacén.", "supplier_return.not_cancellable");
        }

        supplierReturn.Status = SupplierReturnStatus.Cancelled;
        supplierReturn.CancelledByUserId = userId;
        supplierReturn.CancelledAtUtc = clock.UtcNow;
        supplierReturn.CancellationReason = request.Reason.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Aplica el saldo a favor a una factura por pagar (nota de crédito del proveedor) o lo registra como reembolso en tesorería.</summary>
    public async Task<SupplierReturnResponse> SettleAsync(int id, SettleSupplierReturnRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!currentUser.IsInAnyRole(Settlers)) throw new ForbiddenException("Aplica el saldo a favor Contabilidad.", "supplier_return.not_settler");
        var supplierReturn = await TrackedAsync(id, cancellationToken);
        if (supplierReturn.Status != SupplierReturnStatus.Approved)
        {
            throw new ConflictException("La devolución no tiene saldo a favor pendiente.", "supplier_return.not_settleable");
        }

        var amount = Money(request.Amount);
        if (amount > supplierReturn.OpenCredit)
        {
            throw new BusinessRuleException($"El saldo a favor pendiente es {supplierReturn.OpenCredit:0.00}.", "supplier_return.amount_exceeded");
        }

        // La nota de crédito del proveedor trae el IVA del material devuelto a la tasa de la factura de origen; Amount (el
        // neto) descuenta el saldo a favor y la aplicación guarda el total que bajó la factura o entró a tesorería.
        var source = await InvoiceForAsync(supplierReturn.PurchaseReceiptId, cancellationToken);
        var vat = VatFor(source, amount);
        var gross = amount + vat;
        var settlement = new SupplierReturnSettlement
        {
            Kind = request.Kind, Amount = gross, Reference = request.Reference.Trim(), CreatedByUserId = userId, CreatedAtUtc = clock.UtcNow,
        };

        await using var transaction = await BeginAsync(cancellationToken);
        if (request.Kind == SupplierReturnSettlementKind.ApplyToInvoice)
        {
            var invoice = await db.SupplierInvoices.FirstOrDefaultAsync(item => item.Id == request.SupplierInvoiceId, cancellationToken)
                          ?? throw new NotFoundException("Selecciona la factura a la que se aplica.", "supplier_return.invoice_not_found");
            if (invoice.SupplierId != supplierReturn.SupplierId) throw new BusinessRuleException("La factura es de otro proveedor.", "supplier_return.invoice_other_supplier");
            if (invoice.Currency != Currencies.Mxn) throw new BusinessRuleException("La factura debe ser en MXN.", "supplier_return.currency_mismatch");
            if (invoice.Status != SupplierInvoiceStatus.Open) throw new ConflictException("La factura no tiene saldo por pagar.", "supplier_return.invoice_not_open");
            if (gross > invoice.Balance)
            {
                throw new BusinessRuleException($"La nota de crédito suma {gross:0.00} con IVA y el saldo de la factura es {invoice.Balance:0.00}.", "supplier_return.exceeds_invoice");
            }

            // El IVA que se cancela es el pendiente de la factura destino en proporción a lo que baja su saldo (así sus
            // pagos posteriores trasladan a 118.01 solo lo que de verdad se pagó); si la tasa difiere, el resto sale de 118.01.
            var vatPending = Math.Min(vat, AccountingPostingService.Proportion(invoice.TaxAmount, gross, invoice.Total));
            invoice.Balance -= gross;
            if (invoice.Balance == 0)
            {
                invoice.Status = SupplierInvoiceStatus.Paid;
                invoice.PaidAtUtc = clock.UtcNow;
            }

            settlement.SupplierInvoiceId = invoice.Id;
            accounting.PostSupplierCreditNote(supplierReturn, supplierReturn.Supplier.LegalName, amount, vatPending, vat - vatPending, settlement.Reference, null, userId);
        }
        else
        {
            if (vat > 0 && source is not null && source.Status != SupplierInvoiceStatus.Paid)
            {
                throw new BusinessRuleException(
                    $"La factura {source.Folio} de la recepción aún tiene saldo: aplica la nota de crédito a esa factura en lugar de pedir reembolso.",
                    "supplier_return.refund_source_unpaid");
            }

            var account = await treasury.RequireAccountAsync(request.TreasuryAccountId ?? 0, Currencies.Mxn, cancellationToken);
            var movement = await treasury.RecordAsync(account, TreasuryMovementKind.Deposit, gross, clock.Today,
                $"Reembolso de {supplierReturn.Supplier.LegalName} por {supplierReturn.Folio}", settlement.Reference, TreasurySources.SupplierReturn,
                supplierReturn.Id, userId, cancellationToken: cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            accounting.PostSupplierCreditNote(supplierReturn, supplierReturn.Supplier.LegalName, amount, 0m, vat, settlement.Reference, TreasuryService.Ledger(account), userId);
            settlement.TreasuryMovementId = movement.Id;
        }

        supplierReturn.Settlements.Add(settlement);
        supplierReturn.SettledAmount += amount;
        if (supplierReturn.OpenCredit == 0) supplierReturn.Status = SupplierReturnStatus.Settled;
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    // ---------------------------------------------------------------- Cuarentena

    public async Task<IReadOnlyList<QuarantineItemResponse>> QuarantineAsync(string? status, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.QuarantineItems.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<QuarantineStatus>(status, ignoreCase: true, out var parsed)) query = query.Where(item => item.Status == parsed);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        var items = await query.OrderByDescending(item => item.Id).Take(500).ToListAsync(cancellationToken);
        return await ToQuarantineResponsesAsync(items, cancellationToken);
    }

    /// <summary>Restocked: entra a existencia (movimiento Return) al costo con que entró. WrittenOff / ReturnedToSupplier: solo se cierra.</summary>
    public async Task<QuarantineItemResponse> ResolveQuarantineAsync(int id, ResolveQuarantineRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var item = await db.QuarantineItems.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken)
                   ?? throw new NotFoundException($"No existe el registro de cuarentena #{id}.", "quarantine.not_found");
        if (item.Status != QuarantineStatus.Pending) throw new ConflictException("El material ya se revisó.", "quarantine.already_resolved");
        if (request.Resolution == QuarantineStatus.Pending) throw new BadRequestException("Indica el resultado de la revisión.", "quarantine.invalid_resolution");

        if (request.Resolution == QuarantineStatus.Restocked)
        {
            var stock = await inventory.GetOrCreateStockAsync(item.WarehouseId, item.MaterialId, item.UnitCost, cancellationToken);
            inventory.Receive(stock, item.Quantity, item.UnitCost, InventoryMovementType.Return,
                MovementReference.ForQuarantine(item.Id, userId, $"Cuarentena revisada: {request.Notes.Trim()}"));
        }

        item.Status = request.Resolution;
        item.ResolutionNotes = request.Notes.Trim();
        item.ResolvedByUserId = userId;
        item.ResolvedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (await ToQuarantineResponsesAsync([item], cancellationToken))[0];
    }

    // ---------------------------------------------------------------- Internos

    private async Task EnsureAvailableAsync(int warehouseId, int materialId, decimal quantity, string partNumber, CancellationToken cancellationToken)
    {
        var stock = await inventory.FindStockAsync(warehouseId, materialId, cancellationToken);
        var available = stock?.AvailableQuantity ?? 0m;
        if (quantity > available)
        {
            throw new BusinessRuleException($"{partNumber}: hay {available:0.###} libres en el almacén (lo apartado no se devuelve).", "supplier_return.insufficient_stock");
        }
    }

    /// <summary>Factura vigente (por pagar, pagada o por autorizar) que cubre la recepción; null si no está facturada.</summary>
    private async Task<SupplierInvoice?> InvoiceForAsync(int receiptId, CancellationToken cancellationToken) =>
        await db.SupplierInvoiceReceipts.AsNoTracking().Where(link => link.PurchaseReceiptId == receiptId && link.IsActive)
            .Select(link => link.SupplierInvoice)
            .FirstOrDefaultAsync(invoice => invoice.Status != SupplierInvoiceStatus.Cancelled && invoice.Status != SupplierInvoiceStatus.Rejected, cancellationToken);

    /// <summary>Cantidad ya devuelta o en trámite por partida de recepción (sin las canceladas).</summary>
    private async Task<Dictionary<int, decimal>> ReturnedAsync(int receiptId, CancellationToken cancellationToken) =>
        await db.SupplierReturnLines.AsNoTracking()
            .Where(line => db.SupplierReturns.Any(item => item.Id == line.SupplierReturnId && item.PurchaseReceiptId == receiptId && item.Status != SupplierReturnStatus.Cancelled))
            .GroupBy(line => line.PurchaseReceiptLineId)
            .Select(group => new { group.Key, Quantity = group.Sum(item => item.Quantity) })
            .ToDictionaryAsync(item => item.Key, item => item.Quantity, cancellationToken);

    private async Task<List<SupplierReturnResponse>> ToResponsesAsync(IReadOnlyList<SupplierReturn> items, CancellationToken cancellationToken)
    {
        var lineIds = items.SelectMany(item => item.Lines).Select(line => line.PurchaseReceiptLineId).ToList();
        var receiptLines = await db.PurchaseReceiptLines.AsNoTracking().Where(line => lineIds.Contains(line.Id))
            .ToDictionaryAsync(line => line.Id, line => (line.PartNumber, line.Description), cancellationToken);
        var invoiceIds = items.SelectMany(item => item.Settlements).Where(item => item.SupplierInvoiceId != null).Select(item => item.SupplierInvoiceId!.Value).ToList();
        var invoices = (await db.SupplierInvoices.AsNoTracking().Where(item => invoiceIds.Contains(item.Id)).ToListAsync(cancellationToken)).ToDictionary(item => item.Id, item => item.Folio);
        var movementIds = items.SelectMany(item => item.Settlements).Where(item => item.TreasuryMovementId != null).Select(item => item.TreasuryMovementId!.Value).ToList();
        var movements = (await db.TreasuryMovements.AsNoTracking().Where(item => movementIds.Contains(item.Id)).ToListAsync(cancellationToken)).ToDictionary(item => item.Id, item => item.Folio);
        var ids = items.Select(item => item.Id.ToString()).ToList();
        var receiptIds = items.Select(item => item.PurchaseReceiptId).Distinct().ToList();
        var sources = (await db.SupplierInvoiceReceipts.AsNoTracking()
                .Where(link => receiptIds.Contains(link.PurchaseReceiptId) && link.IsActive
                    && link.SupplierInvoice.Status != SupplierInvoiceStatus.Cancelled && link.SupplierInvoice.Status != SupplierInvoiceStatus.Rejected)
                .Select(link => new { link.PurchaseReceiptId, link.SupplierInvoice }).ToListAsync(cancellationToken))
            .GroupBy(item => item.PurchaseReceiptId).ToDictionary(group => group.Key, group => group.First().SupplierInvoice);
        // La primera póliza (por Id) es la de la autorización; las notas de crédito comparten el origen.
        var entries = (await db.AccountingEntries.AsNoTracking().Where(item => item.SourceType == AccountingSources.SupplierReturn && ids.Contains(item.SourceId))
                .OrderBy(item => item.Id).Select(item => new { item.Id, item.Type, item.SourceId }).ToListAsync(cancellationToken))
            .GroupBy(item => item.SourceId).ToDictionary(group => group.Key, group => new AccountingEntry { Id = group.First().Id, Type = group.First().Type }.Folio);

        return items.Select(item =>
        {
            var source = sources.GetValueOrDefault(item.PurchaseReceiptId);
            var actions = new List<string>();
            if (item.Status == SupplierReturnStatus.Requested && currentUser.IsInAnyRole(Approvers) && item.RequestedByUserId != currentUser.Id) actions.Add(SupplierReturnActions.Approve);
            if (item.Status == SupplierReturnStatus.Requested) actions.Add(SupplierReturnActions.Cancel);
            if (item.Status == SupplierReturnStatus.Approved && currentUser.IsInAnyRole(Settlers)) actions.Add(SupplierReturnActions.Settle);
            return new SupplierReturnResponse(item.Id, item.Folio, item.SupplierId, item.Supplier.LegalName, item.WarehouseId, item.PurchaseReceiptId,
                item.PurchaseReceipt.Folio, item.Reason, item.Status.ToString(), item.CreditAmount, item.SettledAmount, item.OpenCredit, item.RequestedByUserId,
                item.RequestedAtUtc, item.ApprovedByUserId, item.ApprovedAtUtc, item.CancellationReason, entries.GetValueOrDefault(item.Id.ToString()),
                item.Lines.OrderBy(line => line.Id).Select(line => new SupplierReturnLineResponse(line.Id, line.PurchaseReceiptLineId, line.MaterialId,
                    receiptLines.GetValueOrDefault(line.PurchaseReceiptLineId).PartNumber ?? string.Empty,
                    receiptLines.GetValueOrDefault(line.PurchaseReceiptLineId).Description ?? string.Empty, line.Quantity, line.UnitCostMxn, line.TotalMxn)).ToList(),
                item.Settlements.OrderBy(entry => entry.Id).Select(entry => new SupplierReturnSettlementResponse(entry.Id, entry.Kind.ToString(), entry.SupplierInvoiceId,
                    entry.SupplierInvoiceId is { } invoiceId ? invoices.GetValueOrDefault(invoiceId) : null,
                    entry.TreasuryMovementId is { } movementId ? movements.GetValueOrDefault(movementId) : null,
                    entry.Amount, entry.Reference, entry.CreatedByUserId, entry.CreatedAtUtc)).ToList(),
                actions, source?.Id, source?.Folio, source?.Status.ToString(), TaxRate(source), VatFor(source, item.OpenCredit));
        }).ToList();
    }

    private async Task<List<QuarantineItemResponse>> ToQuarantineResponsesAsync(IReadOnlyList<QuarantineItem> items, CancellationToken cancellationToken)
    {
        var materialIds = items.Select(item => item.MaterialId).Distinct().ToList();
        var materials = await db.Materials.AsNoTracking().Where(item => materialIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => (item.PartNumber, item.Description), cancellationToken);
        var warehouseIds = items.Select(item => item.WarehouseId).Distinct().ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        return items.Select(item => new QuarantineItemResponse(item.Id, item.WarehouseId, warehouses.GetValueOrDefault(item.WarehouseId), item.MaterialId,
            materials.GetValueOrDefault(item.MaterialId).PartNumber, materials.GetValueOrDefault(item.MaterialId).Description, item.Quantity, item.UnitCost,
            item.Reason, item.Status.ToString(), item.ResolutionNotes, item.ResolvedByUserId, item.ResolvedAtUtc, item.CreatedAtUtc)).ToList();
    }

    private IQueryable<SupplierReturn> Query() => db.SupplierReturns.AsNoTracking()
        .Include(item => item.Supplier).Include(item => item.PurchaseReceipt).Include(item => item.Lines).Include(item => item.Settlements).AsSplitQuery();

    private async Task<SupplierReturn> TrackedAsync(int id, CancellationToken cancellationToken) =>
        await db.SupplierReturns.Include(item => item.Supplier).Include(item => item.PurchaseReceipt).Include(item => item.Lines).Include(item => item.Settlements)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new NotFoundException($"No existe la devolución a proveedor #{id}.", "supplier_return.not_found");

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginAsync(CancellationToken cancellationToken) =>
        db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(cancellationToken) : null;

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>IVA de una nota de crédito por <paramref name="net"/> a la tasa efectiva (MXN) de la factura de origen; 0 sin factura o sin IVA.</summary>
    public static decimal VatFor(SupplierInvoice? source, decimal net)
    {
        if (source is null) return 0m;
        var amounts = AccountingPostingService.SupplierInvoiceMxn(source);
        return amounts.Net <= 0 ? 0m : AccountingPostingService.Proportion(amounts.Tax, net, amounts.Net);
    }

    private static decimal TaxRate(SupplierInvoice? source) =>
        source is null || source.NetAmount <= 0 ? 0m : Math.Round(source.TaxAmount / source.NetAmount, 6, MidpointRounding.AwayFromZero);

    private static bool Matches(string term, params string?[] values) =>
        values.Any(value => value is not null && value.Contains(term, StringComparison.OrdinalIgnoreCase));
}
