using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Reports;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public static class PayablesActions
{
    public const string Authorize = "authorize";
    public const string Reject = "reject";
    public const string Pay = "pay";
    public const string Cancel = "cancel";
}

/// <summary>
/// Cuentas por pagar: facturas de proveedor (CFDI XML o captura manual autorizada) con match de tres vías contra la OC y
/// las recepciones, provisión 201.02 → 201.01, pagos parciales o totales en MXN / USD, antigüedad de saldos y
/// recepciones por facturar. Toda póliza cuadra y toda cancelación se revierte con su propia póliza.
/// </summary>
public sealed class PayablesService(
    AppDbContext db,
    ICurrentUser currentUser,
    IBusinessClock clock,
    AccountingPostingService accounting,
    CompanyFiscalProfile company,
    IConfiguration configuration,
    TreasuryService? treasury = null)
{
    public const int ManualJustificationMinLength = 20;
    public const int DueSoonDays = 7;

    private static readonly string[] Writers = [AppRoles.IT, AppRoles.Accounting];
    private static readonly string[] Approvers = [AppRoles.Administrator, AppRoles.Direction];

    private decimal TolerancePercent => configuration.GetValue("Payables:MatchTolerancePercent", 1m);
    private decimal ToleranceAmount => configuration.GetValue("Payables:MatchToleranceAmount", 1m);

    // ---------------------------------------------------------------- Facturas

    public async Task<SupplierInvoiceResponse> CreateInvoiceAsync(CreateSupplierInvoiceRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var supplier = await db.Suppliers.FirstOrDefaultAsync(item => item.Id == request.SupplierId, cancellationToken)
                       ?? throw new NotFoundException($"No existe el proveedor #{request.SupplierId}.", "payables.supplier_not_found");
        if (!supplier.IsActive) throw new BusinessRuleException($"El proveedor {supplier.LegalName} está dado de baja.", "payables.supplier_inactive");

        var receipts = await LoadReceiptsAsync(request.ReceiptIds, supplier.Id, cancellationToken);
        var warehouseId = receipts.Count > 0
            ? receipts[0].WarehouseId
            : request.WarehouseId ?? throw new BadRequestException("Indica la sucursal de la factura (no tiene recepciones ligadas).", "payables.warehouse_required");
        var warehouse = await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(item => item.Id == warehouseId, cancellationToken)
                        ?? throw new NotFoundException($"No existe el almacén #{warehouseId}.", "payables.warehouse_not_found");

        var invoice = new SupplierInvoice
        {
            SupplierId = supplier.Id,
            WarehouseId = warehouse.Id,
            FolioPrefix = warehouse.FolioPrefix,
            Notes = Clean(request.Notes),
            CreatedByUserId = userId,
            CreatedAtUtc = clock.UtcNow,
        };
        var reasons = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.Xml))
        {
            FillFromXml(invoice, SupplierCfdiReader.Read(request.Xml), supplier, request);
            invoice.XmlContent = request.Xml.TrimStart('﻿');
            if (await db.Set<SupplierInvoice>().AnyAsync(item => item.Uuid == invoice.Uuid && item.Status != SupplierInvoiceStatus.Cancelled && item.Status != SupplierInvoiceStatus.Rejected, cancellationToken))
            {
                throw new ConflictException($"El CFDI {invoice.Uuid} ya está registrado.", "payables.duplicate_uuid");
            }
        }
        else
        {
            FillManual(invoice, supplier, request);
            reasons.Add($"Captura manual: {invoice.ManualJustification}");
        }

        if (await db.Set<SupplierInvoice>().AnyAsync(item => item.SupplierId == supplier.Id && item.Series == invoice.Series
                && item.SupplierFolio == invoice.SupplierFolio && item.Status != SupplierInvoiceStatus.Cancelled && item.Status != SupplierInvoiceStatus.Rejected, cancellationToken))
        {
            throw new ConflictException($"La factura {invoice.Series}{invoice.SupplierFolio} de {supplier.LegalName} ya está registrada.", "payables.duplicate_folio");
        }

        if (invoice.IssueDate > clock.Today.AddDays(1))
        {
            throw new BadRequestException("La fecha de emisión no puede ser futura.", "payables.future_issue_date");
        }

        invoice.DueDate = (request.DueDate?.Date ?? invoice.IssueDate.AddDays(Math.Max(supplier.CreditDays, 0))).Date;
        if (invoice.DueDate < invoice.IssueDate)
        {
            throw new BadRequestException("El vencimiento no puede ser anterior a la emisión.", "payables.invalid_due_date");
        }

        if (receipts.Any(item => item.Currency != invoice.Currency))
        {
            throw new BusinessRuleException($"La factura es en {invoice.Currency} y las recepciones en {receipts[0].Currency}.", "payables.currency_mismatch");
        }

        if (invoice.Total <= 0) throw new BadRequestException("El total de la factura debe ser mayor que cero.", "payables.invalid_total");

        reasons.AddRange(Match(invoice, receipts));
        invoice.AuthorizationReason = reasons.Count == 0 ? null : Truncate(string.Join(" · ", reasons), 1000);
        invoice.Status = reasons.Count == 0 ? SupplierInvoiceStatus.Open : SupplierInvoiceStatus.PendingAuthorization;
        invoice.Balance = invoice.Total;
        invoice.TotalMxn = AccountingPostingService.SupplierInvoiceMxn(invoice).Payable;

        await EnsureOpenPeriodAsync(clock.Today, cancellationToken);
        await using var transaction = await BeginAsync(cancellationToken);
        db.Add(invoice);
        await db.SaveChangesAsync(cancellationToken);
        if (invoice.Status == SupplierInvoiceStatus.Open)
        {
            accounting.PostSupplierInvoice(invoice, supplier.LegalName, userId);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetInvoiceAsync(invoice.Id, null, cancellationToken);
    }

    /// <summary>Dirección / Administración autoriza la excepción (captura manual o diferencia): se provisiona en 201.01.</summary>
    public async Task<SupplierInvoiceResponse> AuthorizeInvoiceAsync(int id, ReviewSupplierInvoiceRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var invoice = await LoadInvoiceAsync(id, cancellationToken);
        RequirePending(invoice);
        if (invoice.CreatedByUserId == userId)
        {
            throw new ForbiddenException("Quien captura la factura no puede autorizarla.", "payables.self_authorization");
        }

        await EnsureOpenPeriodAsync(clock.Today, cancellationToken);
        invoice.Status = SupplierInvoiceStatus.Open;
        invoice.ReviewedByUserId = userId;
        invoice.ReviewedAtUtc = clock.UtcNow;
        invoice.ReviewNotes = request.Notes.Trim();
        accounting.PostSupplierInvoice(invoice, invoice.Supplier.LegalName, userId);
        await db.SaveChangesAsync(cancellationToken);
        return await GetInvoiceAsync(id, null, cancellationToken);
    }

    public async Task<SupplierInvoiceResponse> RejectInvoiceAsync(int id, ReviewSupplierInvoiceRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var invoice = await LoadInvoiceAsync(id, cancellationToken);
        RequirePending(invoice);
        invoice.Status = SupplierInvoiceStatus.Rejected;
        invoice.ReviewedByUserId = userId;
        invoice.ReviewedAtUtc = clock.UtcNow;
        invoice.ReviewNotes = request.Notes.Trim();
        invoice.Balance = 0m;
        foreach (var link in invoice.Receipts) link.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
        return await GetInvoiceAsync(id, null, cancellationToken);
    }

    /// <summary>Solo sin pagos vigentes. Libera las recepciones (vuelven a 201.02) y revierte la provisión si la hubo.</summary>
    public async Task<SupplierInvoiceResponse> CancelInvoiceAsync(int id, CancelPayablesDocumentRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var invoice = await LoadInvoiceAsync(id, cancellationToken);
        if (invoice.Status is not (SupplierInvoiceStatus.PendingAuthorization or SupplierInvoiceStatus.Open))
        {
            throw new ConflictException($"La factura {invoice.Folio} está {invoice.Status} y ya no se cancela.", "payables.invoice_not_cancellable");
        }

        if (invoice.Applications.Any(item => item.SupplierPayment.Status == SupplierPaymentStatus.Applied))
        {
            throw new BusinessRuleException($"La factura {invoice.Folio} tiene pagos aplicados: cancela primero los pagos.", "payables.invoice_has_payments");
        }

        await EnsureOpenPeriodAsync(clock.Today, cancellationToken);
        var wasPosted = invoice.Status == SupplierInvoiceStatus.Open;
        invoice.Status = SupplierInvoiceStatus.Cancelled;
        invoice.Balance = 0m;
        invoice.CancelledAtUtc = clock.UtcNow;
        invoice.CancelledByUserId = userId;
        invoice.CancellationReason = request.Reason.Trim();
        foreach (var link in invoice.Receipts) link.IsActive = false;
        if (wasPosted)
        {
            await accounting.ReversePayablesAsync(AccountingSources.SupplierInvoice, invoice.Id, request.Reason.Trim(), userId, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetInvoiceAsync(id, null, cancellationToken);
    }

    public async Task<IReadOnlyList<SupplierInvoiceResponse>> ListInvoicesAsync(string? status, int? supplierId, int? warehouseId, int? scopeWarehouseId,
        bool overdueOnly, string? search, CancellationToken cancellationToken)
    {
        var query = InvoiceQuery();
        if (scopeWarehouseId is { } scoped) query = query.Where(item => item.WarehouseId == scoped);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        if (supplierId is { } supplier) query = query.Where(item => item.SupplierId == supplier);
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (string.Equals(status, "Payable", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(item => item.Status == SupplierInvoiceStatus.Open);
            }
            else if (Enum.TryParse<SupplierInvoiceStatus>(status, ignoreCase: true, out var parsed))
            {
                query = query.Where(item => item.Status == parsed);
            }
            else
            {
                throw new BadRequestException($"Estatus desconocido: {status}.", "payables.invalid_status");
            }
        }

        var today = clock.Today;
        if (overdueOnly) query = query.Where(item => item.Status == SupplierInvoiceStatus.Open && item.DueDate < today);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(item => item.SupplierFolio.Contains(text) || (item.Uuid != null && item.Uuid.Contains(text))
                                        || item.Supplier.LegalName.Contains(text) || item.IssuerRfc.Contains(text));
        }

        var items = await query.OrderBy(item => item.Status).ThenBy(item => item.DueDate).ThenBy(item => item.Id).Take(500).ToListAsync(cancellationToken);
        return await ToInvoiceResponsesAsync(items, cancellationToken);
    }

    public async Task<SupplierInvoiceResponse> GetInvoiceAsync(int id, int? scopeWarehouseId, CancellationToken cancellationToken)
    {
        var invoice = await InvoiceQuery().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (invoice is null || (scopeWarehouseId is { } scoped && invoice.WarehouseId != scoped))
        {
            throw new NotFoundException($"No existe la factura de proveedor #{id}.", "payables.invoice_not_found");
        }

        return (await ToInvoiceResponsesAsync([invoice], cancellationToken))[0];
    }

    public async Task<(byte[] Content, string FileName)> GetInvoiceXmlAsync(int id, int? scopeWarehouseId, CancellationToken cancellationToken)
    {
        var invoice = await db.Set<SupplierInvoice>().AsNoTracking()
                          .Where(item => item.Id == id && (scopeWarehouseId == null || item.WarehouseId == scopeWarehouseId))
                          .Select(item => new { item.Id, item.FolioPrefix, item.Uuid, item.XmlContent })
                          .FirstOrDefaultAsync(cancellationToken)
                      ?? throw new NotFoundException($"No existe la factura de proveedor #{id}.", "payables.invoice_not_found");
        if (string.IsNullOrEmpty(invoice.XmlContent))
        {
            throw new NotFoundException("La factura se capturó a mano: no tiene XML.", "payables.xml_not_available");
        }

        return (System.Text.Encoding.UTF8.GetBytes(invoice.XmlContent), $"{invoice.Uuid ?? Folios.Build(invoice.FolioPrefix, FolioTypes.SupplierInvoice, invoice.Id)}.xml");
    }

    // ---------------------------------------------------------------- Pagos

    public async Task<SupplierPaymentResponse> CreatePaymentAsync(CreateSupplierPaymentRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var supplier = await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == request.SupplierId, cancellationToken)
                       ?? throw new NotFoundException($"No existe el proveedor #{request.SupplierId}.", "payables.supplier_not_found");
        var ids = request.Applications.Select(item => item.InvoiceId).ToList();
        if (ids.Distinct().Count() != ids.Count)
        {
            throw new BadRequestException("Cada factura se aplica una sola vez por pago.", "payables.duplicate_application");
        }

        var invoices = await db.Set<SupplierInvoice>()
            .Include(item => item.Applications).ThenInclude(item => item.SupplierPayment)
            .Where(item => ids.Contains(item.Id))
            .ToListAsync(cancellationToken);
        if (invoices.Count != ids.Count) throw new NotFoundException("Alguna de las facturas no existe.", "payables.invoice_not_found");

        var currency = Currencies.Normalize(request.Currency ?? invoices[0].Currency);
        if (!Currencies.IsSupported(currency)) throw new BadRequestException($"Moneda no soportada: {currency}.", "payables.currency_not_supported");
        var rate = ResolveRate(currency, request.ExchangeRate);

        foreach (var invoice in invoices)
        {
            if (invoice.SupplierId != supplier.Id)
            {
                throw new BusinessRuleException($"La factura {invoice.Folio} es de otro proveedor.", "payables.invoice_other_supplier");
            }

            if (invoice.Status == SupplierInvoiceStatus.PendingAuthorization)
            {
                throw new BusinessRuleException($"La factura {invoice.Folio} está pendiente de autorización.", "payables.invoice_pending_authorization");
            }

            if (invoice.Status != SupplierInvoiceStatus.Open)
            {
                throw new ConflictException($"La factura {invoice.Folio} está {invoice.Status}: no tiene saldo por pagar.", "payables.invoice_not_payable");
            }

            if (invoice.Currency != currency)
            {
                throw new BusinessRuleException($"La factura {invoice.Folio} es en {invoice.Currency} y el pago en {currency}.", "payables.currency_mismatch");
            }
        }

        if (request.Method is SupplierPaymentMethod.Transfer or SupplierPaymentMethod.Check && string.IsNullOrWhiteSpace(request.Reference))
        {
            throw new BadRequestException("Captura la clave de rastreo de la transferencia o el número de cheque.", "payables.reference_required");
        }

        var paymentDate = (request.PaymentDate ?? clock.Today).Date;
        if (paymentDate > clock.Today) throw new BadRequestException("La fecha de pago no puede ser futura.", "payables.future_payment_date");
        await EnsureOpenPeriodAsync(paymentDate, cancellationToken);
        await EnsureOpenPeriodAsync(clock.Today, cancellationToken);

        var warehouseId = request.WarehouseId ?? invoices[0].WarehouseId;
        var warehouse = await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(item => item.Id == warehouseId, cancellationToken)
                        ?? throw new NotFoundException($"No existe el almacén #{warehouseId}.", "payables.warehouse_not_found");

        TreasuryAccount? source = null;
        if (request.TreasuryAccountId is { } treasuryAccountId)
        {
            if (treasury is null) throw new InvalidOperationException("TreasuryService no está registrado.");
            source = await treasury.RequireAccountAsync(treasuryAccountId, currency, cancellationToken);
            if ((request.Method == SupplierPaymentMethod.Cash) != source.IsCash)
            {
                throw new BusinessRuleException(request.Method == SupplierPaymentMethod.Cash
                    ? "Un pago en efectivo sale de una caja (caja chica o fondo), no de un banco."
                    : "Las transferencias, cheques y tarjetas salen de una cuenta bancaria.", "payables.treasury_account_kind");
            }
        }

        var payment = new SupplierPayment
        {
            SupplierId = supplier.Id,
            WarehouseId = warehouse.Id,
            FolioPrefix = warehouse.FolioPrefix,
            PaymentDate = paymentDate,
            Method = request.Method,
            Currency = currency,
            ExchangeRate = rate,
            Reference = Clean(request.Reference),
            SourceAccount = Clean(request.SourceAccount) ?? source?.Name,
            TreasuryAccountId = source?.Id,
            Notes = Clean(request.Notes),
            CreatedByUserId = userId,
            CreatedAtUtc = clock.UtcNow,
        };

        foreach (var line in request.Applications)
        {
            var invoice = invoices.Single(item => item.Id == line.InvoiceId);
            var amount = Math.Round(line.Amount, 2, MidpointRounding.AwayFromZero);
            if (amount > invoice.Balance)
            {
                throw new BusinessRuleException($"A la factura {invoice.Folio} se le aplican {amount:0.00} pero su saldo es {invoice.Balance:0.00}.", "payables.overpayment");
            }

            var newBalance = invoice.Balance - amount;
            // Los saldos a favor de devoluciones aplicados a la factura ya se descargaron de 201.01 al autorizar la devolución.
            var credited = await db.SupplierReturnSettlements.Where(item => item.SupplierInvoiceId == invoice.Id)
                .SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0m;
            var atInvoiceRate = newBalance == 0
                ? invoice.TotalMxn - credited - invoice.Applications.Where(item => item.SupplierPayment.Status == SupplierPaymentStatus.Applied).Sum(item => item.AmountMxnAtInvoiceRate)
                : Money(amount * invoice.ExchangeRate);
            var atPaymentRate = Money(amount * rate);
            payment.Applications.Add(new SupplierPaymentApplication
            {
                SupplierInvoice = invoice,
                Amount = amount,
                PreviousBalance = invoice.Balance,
                NewBalance = newBalance,
                AmountMxnAtInvoiceRate = atInvoiceRate,
                AmountMxnAtPaymentRate = atPaymentRate,
                ExchangeDifferenceMxn = atInvoiceRate - atPaymentRate,
            });

            invoice.Balance = newBalance;
            if (newBalance == 0)
            {
                invoice.Status = SupplierInvoiceStatus.Paid;
                invoice.PaidAtUtc = clock.UtcNow;
            }
        }

        payment.Amount = payment.Applications.Sum(item => item.Amount);
        payment.AmountMxn = payment.Applications.Sum(item => item.AmountMxnAtPaymentRate);

        await using var transaction = await BeginAsync(cancellationToken);
        db.Add(payment);
        await db.SaveChangesAsync(cancellationToken);
        if (source is not null)
        {
            await treasury!.RecordAsync(source, TreasuryMovementKind.SupplierPayment, -payment.Amount, paymentDate,
                $"Pago {payment.Folio} a {supplier.LegalName}", payment.Reference, TreasurySources.SupplierPayment, payment.Id, userId,
                cancellationToken: cancellationToken);
        }

        accounting.PostSupplierPayment(payment, supplier.LegalName, userId, source is null ? null : TreasuryService.Ledger(source));
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetPaymentAsync(payment.Id, null, cancellationToken);
    }

    /// <summary>Devuelve el saldo a cada factura (vuelve a Open si estaba pagada) y revierte la póliza del pago.</summary>
    public async Task<SupplierPaymentResponse> CancelPaymentAsync(int id, CancelPayablesDocumentRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var payment = await db.Set<SupplierPayment>()
                          .Include(item => item.Applications).ThenInclude(item => item.SupplierInvoice)
                          .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"No existe el pago a proveedor #{id}.", "payables.payment_not_found");
        if (payment.Status != SupplierPaymentStatus.Applied)
        {
            throw new ConflictException($"El pago {payment.Folio} ya está cancelado.", "payables.payment_already_cancelled");
        }

        await EnsureOpenPeriodAsync(payment.PaymentDate, cancellationToken);
        await EnsureOpenPeriodAsync(clock.Today, cancellationToken);
        foreach (var application in payment.Applications)
        {
            var invoice = application.SupplierInvoice;
            invoice.Balance += application.Amount;
            if (invoice.Status == SupplierInvoiceStatus.Paid)
            {
                invoice.Status = SupplierInvoiceStatus.Open;
                invoice.PaidAtUtc = null;
            }
        }

        payment.Status = SupplierPaymentStatus.Cancelled;
        payment.CancelledAtUtc = clock.UtcNow;
        payment.CancelledByUserId = userId;
        payment.CancellationReason = request.Reason.Trim();
        await using var transaction = await BeginAsync(cancellationToken);
        if (treasury is not null && payment.TreasuryAccountId is not null)
        {
            await treasury.ReverseSourceAsync(TreasurySources.SupplierPayment, payment.Id, request.Reason.Trim(), userId, cancellationToken);
        }

        await accounting.ReversePayablesAsync(AccountingSources.SupplierPayment, payment.Id, request.Reason.Trim(), userId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetPaymentAsync(id, null, cancellationToken);
    }

    public async Task<IReadOnlyList<SupplierPaymentResponse>> ListPaymentsAsync(int? supplierId, int? scopeWarehouseId, DateTime? from, DateTime? to,
        CancellationToken cancellationToken)
    {
        var query = PaymentQuery();
        if (scopeWarehouseId is { } scoped) query = query.Where(item => item.WarehouseId == scoped);
        if (supplierId is { } supplier) query = query.Where(item => item.SupplierId == supplier);
        if (from is { } start) query = query.Where(item => item.PaymentDate >= start.Date);
        if (to is { } end) query = query.Where(item => item.PaymentDate <= end.Date);
        var items = await query.OrderByDescending(item => item.PaymentDate).ThenByDescending(item => item.Id).Take(500).ToListAsync(cancellationToken);
        return await ToPaymentResponsesAsync(items, cancellationToken);
    }

    public async Task<SupplierPaymentResponse> GetPaymentAsync(int id, int? scopeWarehouseId, CancellationToken cancellationToken)
    {
        var payment = await PaymentQuery().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (payment is null || (scopeWarehouseId is { } scoped && payment.WarehouseId != scoped))
        {
            throw new NotFoundException($"No existe el pago a proveedor #{id}.", "payables.payment_not_found");
        }

        return (await ToPaymentResponsesAsync([payment], cancellationToken))[0];
    }

    // ---------------------------------------------------------------- Reportes

    /// <summary>Antigüedad de saldos por proveedor (MXN al tipo de cambio de la factura) y lo que vence en 7 días.</summary>
    public async Task<PayablesAgingResponse> AgingAsync(int? warehouseId, int? scopeWarehouseId, CancellationToken cancellationToken)
    {
        var query = db.Set<SupplierInvoice>().AsNoTracking().Include(item => item.Supplier)
            .Include(item => item.Applications).ThenInclude(item => item.SupplierPayment)
            .Where(item => item.Status == SupplierInvoiceStatus.Open || item.Status == SupplierInvoiceStatus.PendingAuthorization);
        if (scopeWarehouseId is { } scoped) query = query.Where(item => item.WarehouseId == scoped);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        var invoices = await query.ToListAsync(cancellationToken);
        var today = clock.Today;

        var open = invoices.Where(item => item.Status == SupplierInvoiceStatus.Open).ToList();
        var rows = open.GroupBy(item => item.SupplierId).Select(group =>
        {
            decimal Bucket(string bucket) => group.Where(item => AgingBuckets.For(DaysOverdue(item, today)) == bucket).Sum(BalanceMxn);
            return new PayablesAgingRow(group.Key, group.First().Supplier.LegalName, group.Count(),
                Bucket(AgingBuckets.Current), Bucket(AgingBuckets.Days1To30), Bucket(AgingBuckets.Days31To60), Bucket(AgingBuckets.Days61To90),
                Bucket(AgingBuckets.Over90), group.Sum(BalanceMxn), group.Where(item => item.Currency == Currencies.Usd).Sum(item => item.Balance),
                group.Min(item => (DateTime?)item.DueDate));
        }).OrderByDescending(row => row.TotalMxn).ToList();

        var totals = new PayablesAgingRow(0, "Total", rows.Sum(row => row.OpenInvoices), rows.Sum(row => row.Current), rows.Sum(row => row.Days1To30),
            rows.Sum(row => row.Days31To60), rows.Sum(row => row.Days61To90), rows.Sum(row => row.Over90), rows.Sum(row => row.TotalMxn),
            rows.Sum(row => row.UsdBalance), rows.Min(row => row.NextDueDate));
        var dueSoon = open.Where(item => item.DueDate <= today.AddDays(DueSoonDays)).Sum(BalanceMxn);
        return new PayablesAgingResponse(today, rows, totals, invoices.Count(item => item.Status == SupplierInvoiceStatus.PendingAuthorization), dueSoon);
    }

    /// <summary>Libro Excel de la antigüedad de saldos: resumen por proveedor (MXN) y detalle de facturas por pagar.</summary>
    public static byte[] AgingToXlsx(PayablesAgingResponse aging, IReadOnlyList<SupplierInvoiceResponse> invoices)
    {
        var summary = new XlsxSheet("Por proveedor", 40, 10, 16, 16, 16, 16, 16, 18, 16, 14) { FreezeAfterRow = 3 };
        summary.Row(XlsxCell.Text("Antigüedad de saldos · cuentas por pagar", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Al {aging.AsOf:dd/MM/yyyy} · importes en MXN al tipo de cambio de cada factura · vence en {DueSoonDays} días: {aging.DueNext7DaysMxn:N2} · por autorizar: {aging.PendingAuthorization}", XlsxStyle.Muted))
            .Row(new[] { "Proveedor", "Facturas", "Por vencer", "1-30 días", "31-60 días", "61-90 días", "Más de 90", "Total MXN", "Saldo USD", "Próx. vencimiento" }
                .Select(label => XlsxCell.Text(label, XlsxStyle.Header)).ToArray());

        static XlsxCell[] AgingCells(PayablesAgingRow row, bool bold) =>
        [
            XlsxCell.Text(row.SupplierName, bold ? XlsxStyle.Bold : XlsxStyle.Normal), XlsxCell.Int(row.OpenInvoices),
            XlsxCell.Money(row.Current, bold), XlsxCell.Money(row.Days1To30, bold), XlsxCell.Money(row.Days31To60, bold),
            XlsxCell.Money(row.Days61To90, bold), XlsxCell.Money(row.Over90, bold), XlsxCell.Money(row.TotalMxn, bold),
            XlsxCell.Money(row.UsdBalance, bold), XlsxCell.Text(row.NextDueDate?.ToString("dd/MM/yyyy")),
        ];

        foreach (var row in aging.Rows) summary.Row(AgingCells(row, bold: false));
        summary.Row(AgingCells(aging.Totals, bold: true));

        var detail = new XlsxSheet("Facturas por pagar", 18, 36, 20, 38, 12, 12, 10, 8, 10, 16, 16, 16, 12, 18) { FreezeAfterRow = 1 };
        detail.Row(new[] { "Folio", "Proveedor", "Serie-folio", "UUID", "Emisión", "Vencimiento", "Días vencida", "Moneda", "T. cambio", "Total",
                           "Saldo", "Saldo MXN", "Antigüedad", "Conciliación" }
            .Select(label => XlsxCell.Text(label, XlsxStyle.Header)).ToArray());
        foreach (var invoice in invoices.OrderBy(item => item.DueDate).ThenBy(item => item.Id))
        {
            detail.Row(XlsxCell.Text(invoice.Folio), XlsxCell.Text(invoice.SupplierName),
                XlsxCell.Text(string.IsNullOrEmpty(invoice.Series) ? invoice.SupplierFolio : $"{invoice.Series}-{invoice.SupplierFolio}"),
                XlsxCell.Text(invoice.Uuid), XlsxCell.Text(invoice.IssueDate.ToString("dd/MM/yyyy")), XlsxCell.Text(invoice.DueDate.ToString("dd/MM/yyyy")),
                XlsxCell.Int(Math.Max(invoice.DaysOverdue, 0)), XlsxCell.Text(invoice.Currency), new XlsxCell(invoice.ExchangeRate),
                XlsxCell.Money(invoice.Total), XlsxCell.Money(invoice.Balance), XlsxCell.Money(invoice.BalanceMxn),
                XlsxCell.Text(invoice.AgingBucket == AgingBuckets.Current ? "Por vencer" : $"{invoice.AgingBucket} días"), XlsxCell.Text(invoice.MatchStatus));
        }

        return XlsxWorkbookWriter.Build("Antigüedad de saldos CxP", [summary, detail]);
    }

    /// <summary>Conciliación de 201.02: recepciones sin factura vigente contra el saldo contable de la cuenta.</summary>
    public async Task<UninvoicedReceiptsResponse> UninvoicedReceiptsAsync(int? supplierId, int? scopeWarehouseId, CancellationToken cancellationToken)
    {
        var invoiced = db.Set<SupplierInvoiceReceipt>().Where(link => link.IsActive).Select(link => link.PurchaseReceiptId);
        var query = db.PurchaseReceipts.AsNoTracking().Include(item => item.Lines).Include(item => item.PurchaseOrder)
            .Where(item => item.SubtotalMxn > 0 && !invoiced.Contains(item.Id));
        if (scopeWarehouseId is { } scoped) query = query.Where(item => item.WarehouseId == scoped);
        if (supplierId is { } supplier) query = query.Where(item => item.SupplierId == supplier);
        var receipts = await query.OrderBy(item => item.ReceivedAtUtc).Take(1000).ToListAsync(cancellationToken);

        var supplierIds = receipts.Where(item => item.SupplierId != null).Select(item => item.SupplierId!.Value).Distinct().ToList();
        var names = await db.Suppliers.AsNoTracking().Where(item => supplierIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.LegalName, cancellationToken);
        var today = clock.Today;
        var items = receipts.Select(item => new UninvoicedReceiptResponse(item.Id, item.Folio, item.PurchaseOrder?.Folio, item.SupplierId ?? 0,
            item.SupplierId is { } id && names.TryGetValue(id, out var name) ? name : "Sin proveedor", item.WarehouseId, item.Currency, item.ExchangeRate,
            item.Subtotal, item.SubtotalMxn, OrderedAmount(item), item.ReceivedAtUtc, Math.Max(0, (today - clock.ToBusinessDate(item.ReceivedAtUtc)).Days))).ToList();

        var ledger = db.Set<AccountingEntryLine>().AsNoTracking()
            .Where(line => line.AccountCode == ChartOfAccounts.UninvoicedReceipts.Code)
            .Join(db.AccountingEntries.AsNoTracking(), line => line.AccountingEntryId, entry => entry.Id, (line, entry) => new { line.Debit, line.Credit, entry.WarehouseId });
        if (scopeWarehouseId is { } scopedLedger) ledger = ledger.Where(item => item.WarehouseId == scopedLedger);
        var balance = await ledger.SumAsync(item => item.Credit - item.Debit, cancellationToken);
        return new UninvoicedReceiptsResponse(items, items.Sum(item => item.SubtotalMxn), balance);
    }

    // ---------------------------------------------------------------- Internos

    private void FillFromXml(SupplierInvoice invoice, SupplierCfdi cfdi, Supplier supplier, CreateSupplierInvoiceRequest request)
    {
        if (supplier.IsForeign)
        {
            throw new BusinessRuleException("El proveedor es extranjero: su factura no es CFDI, captúrala a mano con justificación.", "payables.xml_foreign_supplier");
        }

        if (!string.Equals(cfdi.IssuerRfc, supplier.TaxId?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException($"El CFDI lo emite {cfdi.IssuerRfc} y el proveedor tiene RFC {supplier.TaxId}.", "payables.xml_issuer_mismatch");
        }

        if (!string.Equals(cfdi.ReceiverRfc, company.Rfc, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException($"El CFDI está a nombre de {cfdi.ReceiverRfc}, no de la empresa ({company.Rfc}).", "payables.xml_receiver_mismatch");
        }

        var currency = Currencies.Normalize(cfdi.Currency);
        if (!Currencies.IsSupported(currency)) throw new BusinessRuleException($"Moneda no soportada: {cfdi.Currency}.", "payables.currency_not_supported");

        invoice.CaptureMode = InvoiceCaptureMode.Xml;
        invoice.Uuid = cfdi.Uuid;
        invoice.Series = cfdi.Series;
        invoice.SupplierFolio = cfdi.Folio;
        invoice.IssuerRfc = cfdi.IssuerRfc;
        invoice.ReceiverRfc = cfdi.ReceiverRfc;
        invoice.IssueDate = cfdi.IssueDate;
        invoice.PaymentMethodCode = cfdi.PaymentMethod;
        invoice.PaymentFormCode = cfdi.PaymentForm;
        invoice.Currency = currency;
        invoice.ExchangeRate = ResolveRate(currency, cfdi.ExchangeRate ?? request.ExchangeRate);
        invoice.Subtotal = cfdi.Subtotal;
        invoice.Discount = cfdi.Discount;
        invoice.TaxAmount = cfdi.TaxTransferred;
        invoice.WithheldVat = cfdi.WithheldVat;
        invoice.WithheldIsr = cfdi.WithheldIsr;
        invoice.Total = cfdi.Total;
    }

    private void FillManual(SupplierInvoice invoice, Supplier supplier, CreateSupplierInvoiceRequest request)
    {
        var justification = Clean(request.ManualJustification);
        if (justification is null || justification.Length < ManualJustificationMinLength)
        {
            throw new BadRequestException(
                $"Sin XML la captura es manual: justifica por qué (mínimo {ManualJustificationMinLength} caracteres, p. ej. proveedor extranjero).",
                "payables.manual_justification_required");
        }

        if (string.IsNullOrWhiteSpace(request.SupplierFolio) || request.IssueDate is null || request.Subtotal is null)
        {
            throw new BadRequestException("En captura manual indica folio del proveedor, fecha de emisión y subtotal.", "payables.manual_fields_required");
        }

        var currency = Currencies.Normalize(request.Currency ?? supplier.DefaultCurrency);
        if (!Currencies.IsSupported(currency)) throw new BadRequestException($"Moneda no soportada: {currency}.", "payables.currency_not_supported");

        invoice.CaptureMode = InvoiceCaptureMode.Manual;
        invoice.ManualJustification = justification;
        invoice.Series = Clean(request.Series)?.ToUpperInvariant();
        invoice.SupplierFolio = request.SupplierFolio.Trim().ToUpperInvariant();
        invoice.IssuerRfc = supplier.TaxId?.Trim().ToUpperInvariant() ?? string.Empty;
        invoice.IssueDate = request.IssueDate.Value.Date;
        invoice.Currency = currency;
        invoice.ExchangeRate = ResolveRate(currency, request.ExchangeRate);
        invoice.Subtotal = Money(request.Subtotal.Value);
        invoice.Discount = Money(request.Discount ?? 0m);
        invoice.TaxAmount = Money(request.TaxAmount ?? 0m);
        invoice.WithheldVat = Money(request.WithheldVat ?? 0m);
        invoice.WithheldIsr = Money(request.WithheldIsr ?? 0m);
        invoice.Total = invoice.Subtotal - invoice.Discount + invoice.TaxAmount - invoice.WithheldVat - invoice.WithheldIsr;
    }

    /// <summary>Match de tres vías: OC (costo pactado × aceptado) · recepción (costo real) · factura (neto). Devuelve los motivos de autorización.</summary>
    private IEnumerable<string> Match(SupplierInvoice invoice, IReadOnlyList<PurchaseReceipt> receipts)
    {
        if (receipts.Count == 0)
        {
            invoice.MatchStatus = ThreeWayMatchStatus.NoReceipts;
            yield return "Factura sin recepción ligada";
            yield break;
        }

        foreach (var receipt in receipts)
        {
            invoice.Receipts.Add(new SupplierInvoiceReceipt
            {
                PurchaseReceiptId = receipt.Id,
                PurchaseReceipt = receipt,
                OrderedAmount = OrderedAmount(receipt),
                ReceivedAmount = receipt.Subtotal,
                ReceivedAmountMxn = receipt.SubtotalMxn,
            });
        }

        invoice.OrderedAmount = invoice.Receipts.Sum(link => link.OrderedAmount);
        invoice.ReceivedAmount = invoice.Receipts.Sum(link => link.ReceivedAmount);
        invoice.ReceivedAmountMxn = invoice.Receipts.Sum(link => link.ReceivedAmountMxn);
        invoice.MatchVariance = invoice.NetAmount - invoice.ReceivedAmount;
        invoice.MatchVariancePercent = invoice.ReceivedAmount == 0 ? 100m : Math.Round(invoice.MatchVariance / invoice.ReceivedAmount * 100m, 2);
        var allowed = Math.Max(ToleranceAmount, invoice.ReceivedAmount * TolerancePercent / 100m);
        var gap = Math.Abs(invoice.MatchVariance);
        invoice.MatchStatus = gap <= 0.01m ? ThreeWayMatchStatus.Matched : gap <= allowed ? ThreeWayMatchStatus.WithinTolerance : ThreeWayMatchStatus.Variance;
        if (invoice.MatchStatus == ThreeWayMatchStatus.Variance)
        {
            yield return $"Diferencia factura vs recepción {invoice.MatchVariance:0.00} {invoice.Currency} ({invoice.MatchVariancePercent:0.##}%)";
        }
    }

    private async Task<List<PurchaseReceipt>> LoadReceiptsAsync(IReadOnlyCollection<int> requested, int supplierId, CancellationToken cancellationToken)
    {
        var ids = requested.Distinct().ToList();
        if (ids.Count == 0) return [];
        var receipts = await db.PurchaseReceipts.Include(item => item.Lines).Include(item => item.PurchaseOrder)
            .Where(item => ids.Contains(item.Id)).OrderBy(item => item.Id).ToListAsync(cancellationToken);
        if (receipts.Count != ids.Count) throw new NotFoundException("Alguna de las recepciones no existe.", "payables.receipt_not_found");
        if (receipts.Any(item => item.SupplierId != supplierId))
        {
            throw new BusinessRuleException("Todas las recepciones deben ser del proveedor de la factura.", "payables.receipt_other_supplier");
        }

        if (receipts.Any(item => item.SubtotalMxn <= 0))
        {
            throw new BusinessRuleException("Una recepción totalmente rechazada no se factura.", "payables.receipt_without_amount");
        }

        if (receipts.Select(item => item.WarehouseId).Distinct().Count() > 1)
        {
            throw new BusinessRuleException("Las recepciones de una factura deben ser del mismo almacén.", "payables.receipts_mixed_warehouses");
        }

        if (receipts.Select(item => item.Currency).Distinct().Count() > 1)
        {
            throw new BusinessRuleException("Las recepciones de una factura deben estar en la misma moneda.", "payables.receipts_mixed_currency");
        }

        var taken = await db.Set<SupplierInvoiceReceipt>().AsNoTracking().Include(link => link.SupplierInvoice)
            .Where(link => link.IsActive && ids.Contains(link.PurchaseReceiptId)).ToListAsync(cancellationToken);
        if (taken.Count > 0)
        {
            var first = taken[0];
            var folio = receipts.Single(item => item.Id == first.PurchaseReceiptId).Folio;
            throw new ConflictException($"La recepción {folio} ya está en la factura {first.SupplierInvoice.Folio}.", "payables.receipt_already_invoiced");
        }

        return receipts;
    }

    private async Task<SupplierInvoice> LoadInvoiceAsync(int id, CancellationToken cancellationToken) =>
        await db.Set<SupplierInvoice>().Include(item => item.Supplier)
            .Include(item => item.Receipts).ThenInclude(link => link.PurchaseReceipt)
            .Include(item => item.Applications).ThenInclude(item => item.SupplierPayment)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new NotFoundException($"No existe la factura de proveedor #{id}.", "payables.invoice_not_found");

    private static void RequirePending(SupplierInvoice invoice)
    {
        if (invoice.Status != SupplierInvoiceStatus.PendingAuthorization)
        {
            throw new ConflictException($"La factura {invoice.Folio} no está pendiente de autorización.", "payables.invoice_not_pending");
        }
    }

    private IQueryable<SupplierInvoice> InvoiceQuery() => db.Set<SupplierInvoice>().AsNoTracking()
        .Include(item => item.Supplier)
        .Include(item => item.Receipts).ThenInclude(link => link.PurchaseReceipt).ThenInclude(receipt => receipt.PurchaseOrder)
        .Include(item => item.Applications).ThenInclude(item => item.SupplierPayment)
        .AsSplitQuery();

    private IQueryable<SupplierPayment> PaymentQuery() => db.Set<SupplierPayment>().AsNoTracking()
        .Include(item => item.Supplier)
        .Include(item => item.TreasuryAccount)
        .Include(item => item.Applications).ThenInclude(item => item.SupplierInvoice)
        .AsSplitQuery();

    private async Task<List<SupplierInvoiceResponse>> ToInvoiceResponsesAsync(IReadOnlyList<SupplierInvoice> invoices, CancellationToken cancellationToken)
    {
        var ids = invoices.Select(item => item.Id.ToString()).ToList();
        var entries = await EntryFoliosAsync(AccountingSources.SupplierInvoice, ids, cancellationToken);
        var warehouseIds = invoices.Select(item => item.WarehouseId).Distinct().ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var today = clock.Today;
        var canWrite = currentUser.IsInAnyRole(Writers);
        var canApprove = currentUser.IsInAnyRole(Approvers);

        return invoices.Select(invoice =>
        {
            var overdue = DaysOverdue(invoice, today);
            var hasPayments = invoice.Applications.Any(item => item.SupplierPayment.Status == SupplierPaymentStatus.Applied);
            var actions = new List<string>();
            if (invoice.Status == SupplierInvoiceStatus.PendingAuthorization && canApprove) actions.AddRange([PayablesActions.Authorize, PayablesActions.Reject]);
            if (invoice.Status == SupplierInvoiceStatus.Open && canWrite) actions.Add(PayablesActions.Pay);
            if (invoice.Status is SupplierInvoiceStatus.PendingAuthorization or SupplierInvoiceStatus.Open && !hasPayments && canWrite) actions.Add(PayablesActions.Cancel);

            return new SupplierInvoiceResponse(invoice.Id, invoice.Folio, invoice.SupplierId, invoice.Supplier.LegalName, invoice.WarehouseId,
                warehouses.GetValueOrDefault(invoice.WarehouseId), invoice.CaptureMode.ToString(), invoice.Uuid, invoice.Series, invoice.SupplierFolio,
                invoice.IssuerRfc, invoice.IssueDate, invoice.DueDate, invoice.PaymentMethodCode, invoice.Currency, invoice.ExchangeRate,
                invoice.Subtotal, invoice.Discount, invoice.TaxAmount, invoice.WithheldVat, invoice.WithheldIsr, invoice.Total, invoice.TotalMxn,
                invoice.Balance, BalanceMxn(invoice), invoice.MatchStatus.ToString(), invoice.OrderedAmount, invoice.ReceivedAmount,
                invoice.MatchVariance, invoice.MatchVariancePercent, invoice.ManualJustification, invoice.AuthorizationReason,
                invoice.ReviewedByUserId, invoice.ReviewedAtUtc, invoice.ReviewNotes, invoice.Status.ToString(), overdue, AgingBuckets.For(overdue),
                entries.GetValueOrDefault(invoice.Id.ToString()), !string.IsNullOrEmpty(invoice.XmlContent) || invoice.CaptureMode == InvoiceCaptureMode.Xml,
                invoice.Notes, invoice.CreatedByUserId, invoice.CreatedAtUtc, invoice.CancelledAtUtc, invoice.CancellationReason,
                invoice.Receipts.OrderBy(link => link.PurchaseReceiptId).Select(link => new SupplierInvoiceReceiptResponse(link.PurchaseReceiptId,
                    link.PurchaseReceipt.Folio, link.PurchaseReceipt.PurchaseOrder?.Folio, link.PurchaseReceipt.ReceivedAtUtc, link.OrderedAmount,
                    link.ReceivedAmount, link.ReceivedAmountMxn, link.IsActive)).ToList(),
                invoice.Applications.OrderBy(item => item.Id).Select(item => ToApplication(item, item.SupplierPayment, invoice)).ToList(),
                actions);
        }).ToList();
    }

    private async Task<List<SupplierPaymentResponse>> ToPaymentResponsesAsync(IReadOnlyList<SupplierPayment> payments, CancellationToken cancellationToken)
    {
        var entries = await EntryFoliosAsync(AccountingSources.SupplierPayment, payments.Select(item => item.Id.ToString()).ToList(), cancellationToken);
        return payments.Select(payment => new SupplierPaymentResponse(payment.Id, payment.Folio, payment.SupplierId, payment.Supplier.LegalName,
            payment.WarehouseId, payment.PaymentDate, payment.Method.ToString(), payment.Currency, payment.ExchangeRate, payment.Amount, payment.AmountMxn,
            payment.Applications.Sum(item => item.ExchangeDifferenceMxn), payment.Reference, payment.SourceAccount, payment.Notes, payment.Status.ToString(),
            entries.GetValueOrDefault(payment.Id.ToString()), payment.CreatedByUserId, payment.CreatedAtUtc, payment.CancelledAtUtc,
            payment.CancellationReason, payment.Applications.OrderBy(item => item.Id).Select(item => ToApplication(item, payment, item.SupplierInvoice)).ToList(),
            payment.TreasuryAccountId, payment.TreasuryAccount?.Name))
            .ToList();
    }

    private static SupplierPaymentApplicationResponse ToApplication(SupplierPaymentApplication item, SupplierPayment payment, SupplierInvoice invoice) =>
        new(payment.Id, payment.Folio, invoice.Id, invoice.Folio, payment.PaymentDate, item.Amount, item.PreviousBalance, item.NewBalance,
            item.AmountMxnAtInvoiceRate, item.AmountMxnAtPaymentRate, item.ExchangeDifferenceMxn, payment.Status == SupplierPaymentStatus.Cancelled);

    private async Task<Dictionary<string, string>> EntryFoliosAsync(string sourceType, List<string> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return [];
        var entries = await db.AccountingEntries.AsNoTracking()
            .Where(entry => entry.SourceType == sourceType && ids.Contains(entry.SourceId))
            .Select(entry => new { entry.Id, entry.Type, entry.SourceId })
            .ToListAsync(cancellationToken);
        return entries.GroupBy(entry => entry.SourceId)
            .ToDictionary(group => group.Key, group => new AccountingEntry { Id = group.First().Id, Type = group.First().Type }.Folio);
    }

    /// <summary>Saldo en MXN: lo provisionado en 201.01 menos lo descargado por pagos vigentes (cuadra al centavo con contabilidad).</summary>
    private static decimal BalanceMxn(SupplierInvoice invoice) => invoice.Status != SupplierInvoiceStatus.Open
        ? 0m
        : invoice.TotalMxn - invoice.Applications.Where(item => item.SupplierPayment.Status == SupplierPaymentStatus.Applied).Sum(item => item.AmountMxnAtInvoiceRate);

    private static int DaysOverdue(SupplierInvoice invoice, DateTime today) =>
        invoice.Status == SupplierInvoiceStatus.Open && today.Date > invoice.DueDate.Date ? (today.Date - invoice.DueDate.Date).Days : 0;

    private static decimal OrderedAmount(PurchaseReceipt receipt) =>
        receipt.Lines.Sum(line => Money(line.OrderedUnitCost * line.AcceptedQuantity));

    private static decimal ResolveRate(string currency, decimal? requested)
    {
        if (currency == Currencies.Mxn)
        {
            return requested is null or 1m
                ? 1m
                : throw new BadRequestException("En MXN el tipo de cambio es 1.", "payables.exchange_rate_not_applicable");
        }

        return requested is > 0 ? requested.Value : throw new BadRequestException($"Indica el tipo de cambio para {currency}.", "payables.exchange_rate_required");
    }

    private async Task EnsureOpenPeriodAsync(DateTime date, CancellationToken cancellationToken)
    {
        if (await db.AccountingPeriodCloses.AnyAsync(item => item.Year == date.Year && item.Month == date.Month, cancellationToken))
        {
            throw new ConflictException($"El periodo {date:MM/yyyy} está cerrado: no admite movimientos de cuentas por pagar.", "period.closed");
        }
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginAsync(CancellationToken cancellationToken) =>
        db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(cancellationToken) : null;

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Truncate(string value, int length) => value.Length > length ? value[..length] : value;
}
