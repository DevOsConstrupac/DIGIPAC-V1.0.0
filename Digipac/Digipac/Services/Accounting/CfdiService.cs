using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

public sealed record CfdiReceiver(string Rfc, string Name, string FiscalRegime, string PostalCode, string CfdiUse);

/// <summary>
/// Emisión de CFDI 4.0: factura de ingreso PUE (contado) o PPD (crédito) por venta y complemento de pago (REP) por
/// cada parcialidad cobrada a una factura PPD. Toda factura nace Pendiente y se timbra de inmediato; si el PAC falla
/// queda en Error y el CfdiStampingWorker la reintenta, de modo que nunca se acumulan facturas sin timbrar.
/// </summary>
public sealed class CfdiService(
    AppDbContext db,
    IFacturacionPacService pac,
    CompanyFiscalProfile company,
    AccountingPostingService posting,
    IBusinessClock clock,
    ICurrentUser currentUser,
    ILogger<CfdiService> logger)
{
    public const int MaxAutomaticAttempts = 5;

    public static CfdiReceiver ReceiverFor(Customer? customer, CompanyFiscalProfile company)
    {
        var rfc = customer?.TaxId?.Trim().ToUpperInvariant();
        if (customer is null || string.IsNullOrWhiteSpace(rfc) || SatCatalogs.IsGenericRfc(rfc))
        {
            return new CfdiReceiver(SatCatalogs.GenericRfc, SatCatalogs.GenericName, SatCatalogs.GenericRegime, company.PostalCode, SatCatalogs.NoTaxEffectsUse);
        }

        return new CfdiReceiver(rfc, customer.LegalName.Trim().ToUpperInvariant(), customer.FiscalRegime?.Trim() ?? string.Empty,
            customer.FiscalPostalCode?.Trim() ?? string.Empty, customer.CfdiUse?.Trim().ToUpperInvariant() ?? "G03");
    }

    public IReadOnlyList<string> Validate(CfdiReceiver receiver, CfdiType type) =>
        SatCatalogs.ValidateReceiver(receiver.Rfc, receiver.Name, receiver.FiscalRegime, receiver.PostalCode, receiver.CfdiUse, type, company.PostalCode);

    public CfdiInvoice CreateIncome(DeliveryOrder order, CfdiReceiver receiver, bool isCredit, string userId)
    {
        var mainPayment = order.Payments.OrderByDescending(payment => payment.Amount).FirstOrDefault();
        var invoice = new CfdiInvoice
        {
            Type = CfdiType.Income,
            Serie = SerieFor(order.SalesWarehouseId),
            DeliveryOrderId = order.Id,
            WarehouseId = order.SalesWarehouseId,
            PaymentMethodCode = isCredit ? SatCatalogs.Ppd : SatCatalogs.Pue,
            PaymentFormCode = isCredit || mainPayment is null ? SatCatalogs.PaymentFormToDefine : SatCatalogs.PaymentFormFor(mainPayment.Instrument),
            Subtotal = order.Subtotal + order.DiscountAmount + order.DeliverySurcharge,
            Discount = order.DiscountAmount,
            IvaAmount = order.TaxAmount,
            IepsAmount = order.IepsAmount,
            Total = order.Total,
            CreatedAtUtc = clock.UtcNow,
            CreatedByUserId = userId,
        };

        ApplyParties(invoice, receiver);
        db.CfdiInvoices.Add(invoice);
        return invoice;
    }

    /// <summary>Serie de la sucursal que vende; sin serie propia, la de la empresa.</summary>
    private string SerieFor(int? warehouseId) =>
        warehouseId is { } id && db.Warehouses.Find(id)?.InvoiceSerie is { Length: > 0 } serie ? serie : company.InvoiceSerie;

    /// <summary>Nota de crédito (tipo E) por una devolución, relacionada con la factura de ingreso timbrada.</summary>
    public CfdiInvoice CreateCreditNote(SalesReturn salesReturn, CfdiInvoice original, string paymentFormCode, string userId)
    {
        var invoice = new CfdiInvoice
        {
            Type = CfdiType.Egress,
            Serie = company.CreditNoteSerie,
            DeliveryOrderId = salesReturn.DeliveryOrderId,
            WarehouseId = salesReturn.WarehouseId,
            // Por Id: la factura original suele venir de una consulta sin seguimiento.
            RelatedInvoiceId = original.Id,
            SalesReturnId = salesReturn.Id == 0 ? null : salesReturn.Id,
            PaymentMethodCode = SatCatalogs.Pue,
            PaymentFormCode = paymentFormCode,
            Subtotal = salesReturn.Subtotal,
            IvaAmount = salesReturn.TaxAmount,
            IepsAmount = salesReturn.IepsAmount,
            Total = salesReturn.Total,
            CreatedAtUtc = clock.UtcNow,
            CreatedByUserId = userId,
        };

        ApplyParties(invoice, new CfdiReceiver(original.ReceiverRfc, original.ReceiverName, original.ReceiverFiscalRegime, original.ReceiverPostalCode,
            SatCatalogs.IsGenericRfc(original.ReceiverRfc) ? SatCatalogs.NoTaxEffectsUse : SatCatalogs.ReturnsUse));
        db.CfdiInvoices.Add(invoice);
        return invoice;
    }

    /// <summary>SHA-256 de emisor, serie, folio, tipo, total y receptor: identifica el comprobante ante el PAC.</summary>
    public static string IdempotencyKeyFor(CfdiInvoice invoice) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(
            $"{invoice.IssuerRfc}|{invoice.Serie}|{invoice.Id}|{invoice.Type}|{invoice.Total.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}|{invoice.ReceiverRfc}")));

    /// <summary>REP de una parcialidad. Total guarda el monto pagado (en el XML tipo P el Total es 0, como pide el SAT).</summary>
    public CfdiInvoice CreatePaymentComplement(AccountReceivable receivable, CreditPayment payment, CfdiInvoice related, string userId)
    {
        var invoice = new CfdiInvoice
        {
            Type = CfdiType.Payment,
            Serie = company.PaymentSerie,
            DeliveryOrderId = receivable.DeliveryOrderId,
            WarehouseId = receivable.WarehouseId,
            AccountReceivable = receivable,
            CreditPayment = payment,
            RelatedInvoice = related,
            PaymentMethodCode = null,
            PaymentFormCode = payment.PaymentFormCode,
            Total = payment.Amount,
            CreatedAtUtc = clock.UtcNow,
            CreatedByUserId = userId,
        };

        ApplyParties(invoice, new CfdiReceiver(related.ReceiverRfc, related.ReceiverName, related.ReceiverFiscalRegime, related.ReceiverPostalCode, SatCatalogs.PaymentsUse));
        db.CfdiInvoices.Add(invoice);
        return invoice;
    }

    /// <summary>Timbra si sigue pendiente o con error. Nunca lanza por fallas del PAC: el resultado queda en la factura.</summary>
    public async Task<CfdiInvoice> StampAsync(int invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await db.CfdiInvoices.FirstOrDefaultAsync(item => item.Id == invoiceId, cancellationToken)
                      ?? throw new NotFoundException($"No existe la factura #{invoiceId}.", "cfdi.not_found");

        if (invoice.Status is CfdiStatus.Stamped or CfdiStatus.Cancelled) return invoice;

        // Idempotencia: la clave y el intento se guardan ANTES de llamar al PAC. Si el proceso cae después de timbrar y
        // antes de guardar el UUID, el siguiente intento consulta al PAC con la misma clave y recupera ese timbrado.
        var retrying = invoice.StampAttempts > 0 || invoice.IdempotencyKey is not null;
        invoice.IdempotencyKey ??= IdempotencyKeyFor(invoice);
        invoice.StampAttempts++;
        invoice.LastAttemptAtUtc = clock.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otro proceso está timbrando esta misma factura: se respeta su resultado.
            await db.Entry(invoice).ReloadAsync(cancellationToken);
            return invoice;
        }

        if (retrying && await pac.ConsultarAsync(invoice.IdempotencyKey, cancellationToken) is { Success: true } previous)
        {
            logger.LogWarning("CFDI {Serie}-{Folio}: el PAC ya lo había timbrado (UUID {Uuid}); se recupera sin timbrar de nuevo.",
                invoice.Serie, invoice.Folio, previous.Uuid);
            return await ApplyStampAsync(invoice, previous, cancellationToken);
        }

        var problems = SatCatalogs.ValidateReceiver(invoice.ReceiverRfc, invoice.ReceiverName, invoice.ReceiverFiscalRegime,
            invoice.ReceiverPostalCode, invoice.CfdiUse, invoice.Type, invoice.ExpeditionPostalCode);
        if (problems.Count > 0)
        {
            return await FailAsync(invoice, CfdiErrorKind.Validation, string.Join(" ", problems), cancellationToken);
        }

        var (xml, blocker) = await BuildXmlAsync(invoice, stampRelated: true, cancellationToken);
        if (xml is null)
        {
            // Solo vale la pena reintentar si la factura PPD aún puede timbrarse; cancelada o inexistente, no.
            var retryable = blocker?.Contains("aún no está timbrada", StringComparison.Ordinal) == true
                            && !blocker.Contains($"({CfdiStatus.Cancelled})", StringComparison.Ordinal);
            return await FailAsync(invoice, retryable ? CfdiErrorKind.Pac : CfdiErrorKind.Validation, blocker ?? "No fue posible armar el XML.", cancellationToken);
        }

        var result = await pac.TimbrarAsync(xml, invoice.IdempotencyKey, cancellationToken);
        if (!result.Success)
        {
            var kind = result.ErrorCode?.StartsWith("CFDI", StringComparison.Ordinal) == true ? CfdiErrorKind.Validation : CfdiErrorKind.Pac;
            return await FailAsync(invoice, kind, $"{result.ErrorCode}: {result.ErrorMessage}", cancellationToken);
        }

        return await ApplyStampAsync(invoice, result, cancellationToken);
    }

    private async Task<CfdiInvoice> ApplyStampAsync(CfdiInvoice invoice, PacStampResult result, CancellationToken cancellationToken)
    {
        invoice.Status = CfdiStatus.Stamped;
        invoice.Uuid = result.Uuid;
        invoice.Xml = result.StampedXml;
        invoice.StampedAtUtc = result.StampedAtUtc;
        invoice.SatCertificateNumber = result.SatCertificateNumber;
        invoice.PacProvider = pac.ProviderName;
        invoice.ErrorKind = CfdiErrorKind.None;
        invoice.LastError = null;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning("La factura {Id} cambió mientras se timbraba; se conserva la versión guardada.", invoice.Id);
            await db.Entry(invoice).ReloadAsync(cancellationToken);
            return invoice;
        }

        logger.LogInformation("CFDI {Serie}-{Folio} ({Type}) timbrado con UUID {Uuid} por {Pac}",
            invoice.Serie, invoice.Folio, invoice.Type, invoice.Uuid, pac.ProviderName);
        return invoice;
    }

    /// <summary>Timbrado inmediato desde el monitor fiscal, con corrección opcional de los datos del receptor.</summary>
    public async Task<CfdiInvoiceResponse> RetryAsync(int invoiceId, StampInvoiceRequest? fix, CancellationToken cancellationToken)
    {
        var invoice = await db.CfdiInvoices.FirstOrDefaultAsync(item => item.Id == invoiceId, cancellationToken)
                      ?? throw new NotFoundException($"No existe la factura #{invoiceId}.", "cfdi.not_found");

        if (invoice.Status == CfdiStatus.Stamped) throw new ConflictException("La factura ya está timbrada.", "cfdi.already_stamped");
        if (invoice.Status == CfdiStatus.Cancelled) throw new ConflictException("La factura está cancelada.", "cfdi.cancelled");

        if (fix is not null)
        {
            if (fix.ReceiverRfc is { } rfc) invoice.ReceiverRfc = rfc.Trim().ToUpperInvariant();
            if (fix.ReceiverName is { } name) invoice.ReceiverName = name.Trim().ToUpperInvariant();
            if (fix.ReceiverFiscalRegime is { } regime) invoice.ReceiverFiscalRegime = regime.Trim();
            if (fix.ReceiverPostalCode is { } postalCode) invoice.ReceiverPostalCode = postalCode.Trim();
            if (fix.CfdiUse is { } use && invoice.Type == CfdiType.Income) invoice.CfdiUse = use.Trim().ToUpperInvariant();

            if (fix.UpdateCustomerProfile && invoice.DeliveryOrderId is { } orderId)
            {
                var customerId = await db.DeliveryOrders.Where(item => item.Id == orderId).Select(item => item.CustomerId).FirstOrDefaultAsync(cancellationToken);
                if (customerId is { } id && await db.Customers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken) is { } customer)
                {
                    customer.TaxId = invoice.ReceiverRfc;
                    customer.FiscalRegime = invoice.ReceiverFiscalRegime;
                    customer.FiscalPostalCode = invoice.ReceiverPostalCode;
                    if (invoice.Type == CfdiType.Income) customer.CfdiUse = invoice.CfdiUse;
                    customer.UpdatedAtUtc = clock.UtcNow;
                }
            }

            invoice.Status = CfdiStatus.Pending;
            invoice.ErrorKind = CfdiErrorKind.None;
            await db.SaveChangesAsync(cancellationToken);
        }

        var stamped = await StampAsync(invoice.Id, cancellationToken);
        return await ToResponseAsync(stamped, cancellationToken);
    }

    public async Task<CfdiInvoiceResponse> CancelAsync(int invoiceId, CancelInvoiceRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var invoice = await db.CfdiInvoices.FirstOrDefaultAsync(item => item.Id == invoiceId, cancellationToken)
                      ?? throw new NotFoundException($"No existe la factura #{invoiceId}.", "cfdi.not_found");

        if (invoice.Status == CfdiStatus.Cancelled) throw new ConflictException("La factura ya está cancelada.", "cfdi.already_cancelled");

        if (request.Reason == "01" && string.IsNullOrWhiteSpace(request.ReplacementUuid))
        {
            throw new BadRequestException("El motivo 01 requiere el UUID del CFDI que sustituye a este.", "cfdi.replacement_required");
        }

        if (invoice.Type == CfdiType.Income && await db.CfdiInvoices.AnyAsync(item =>
                item.RelatedInvoiceId == invoice.Id && item.Type == CfdiType.Payment && item.Status == CfdiStatus.Stamped, cancellationToken))
        {
            throw new BusinessRuleException("La factura tiene complementos de pago timbrados: cancélalos primero.", "cfdi.has_payment_complements");
        }

        if (invoice.Status == CfdiStatus.Stamped)
        {
            var result = await pac.CancelarAsync(invoice.Uuid!, invoice.IssuerRfc, request.Reason, request.ReplacementUuid?.ToUpperInvariant(), cancellationToken);
            if (!result.Success)
            {
                throw new ExternalServiceException($"El PAC rechazó la cancelación: {result.ErrorMessage}", "cfdi.cancel_failed");
            }
        }

        invoice.Status = CfdiStatus.Cancelled;
        invoice.CancelledAtUtc = clock.UtcNow;
        invoice.CancellationReason = request.Reason;
        invoice.CancelledByUserId = userId;

        if (request.Reason == "03" && invoice.Type == CfdiType.Income && invoice.DeliveryOrderId is { } orderId)
        {
            await posting.ReverseOrderAsync(orderId, $"CFDI {invoice.Serie}-{invoice.Folio} motivo 03", userId, cancellationToken);
            if (invoice.AccountReceivableId is { } receivableId &&
                await db.AccountsReceivable.FirstOrDefaultAsync(item => item.Id == receivableId, cancellationToken) is { } receivable)
            {
                receivable.Status = ReceivableStatus.Cancelled;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("CFDI {Serie}-{Folio} cancelado (motivo {Reason}) por {UserId}", invoice.Serie, invoice.Folio, request.Reason, userId);
        return await ToResponseAsync(invoice, cancellationToken);
    }

    public async Task<CfdiInvoicePage> ListAsync(string? status, string? type, DateTime? from, DateTime? to, string? search, int? warehouseId,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.CfdiInvoices.AsNoTracking().AsQueryable();
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        if (from is { } start)
        {
            var startUtc = BusinessDayStartUtc(start, clock);
            query = query.Where(item => item.CreatedAtUtc >= startUtc);
        }

        if (to is { } end)
        {
            var endUtc = BusinessDayStartUtc(end.Date.AddDays(1), clock);
            query = query.Where(item => item.CreatedAtUtc < endUtc);
        }
        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<CfdiType>(type, true, out var parsedType)) query = query.Where(item => item.Type == parsedType);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(item => item.ReceiverRfc.Contains(term) || item.ReceiverName.Contains(term) || (item.Uuid != null && item.Uuid.Contains(term)));
        }

        var counts = await query.GroupBy(item => item.Status).Select(group => new { group.Key, Count = group.Count() }).ToListAsync(cancellationToken);
        int Count(CfdiStatus value) => counts.FirstOrDefault(row => row.Key == value)?.Count ?? 0;

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CfdiStatus>(status, true, out var parsedStatus)) query = query.Where(item => item.Status == parsedStatus);

        var total = await query.CountAsync(cancellationToken);
        var size = Math.Clamp(pageSize, 1, 200);
        var items = await query.OrderByDescending(item => item.Id).Skip((Math.Max(page, 1) - 1) * size).Take(size).ToListAsync(cancellationToken);
        var folios = await OrderFoliosAsync(items, cancellationToken);

        return new CfdiInvoicePage(
            items.Select(item =>
            {
                var order = item.DeliveryOrderId is { } id ? folios.GetValueOrDefault(id) : default;
                return ToResponse(item, order.Folio, order.Cancelled);
            }).ToList(),
            total,
            new CfdiStatusCounts(Count(CfdiStatus.Stamped), Count(CfdiStatus.Pending), Count(CfdiStatus.Error), Count(CfdiStatus.Cancelled)));
    }

    /// <summary>Inicio (en UTC) de un día de calendario de negocio.</summary>
    public static DateTime BusinessDayStartUtc(DateTime businessDate, IBusinessClock clock) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(businessDate.Date, DateTimeKind.Unspecified), clock.TimeZone);

    public async Task<CfdiInvoice> GetEntityAsync(int invoiceId, CancellationToken cancellationToken) =>
        await db.CfdiInvoices.AsNoTracking().FirstOrDefaultAsync(item => item.Id == invoiceId, cancellationToken)
        ?? throw new NotFoundException($"No existe la factura #{invoiceId}.", "cfdi.not_found");

    /// <summary>XML timbrado; si aún no se timbra, la vista previa sin timbre.</summary>
    public async Task<(string Xml, bool Stamped)> GetXmlAsync(int invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await GetEntityAsync(invoiceId, cancellationToken);
        if (invoice.Xml is not null) return (invoice.Xml, true);

        var (xml, blocker) = await BuildXmlAsync(invoice, stampRelated: false, cancellationToken);
        return xml is not null ? (xml, false) : throw new ConflictException(blocker ?? "No fue posible armar el XML.", "cfdi.xml_unavailable");
    }

    public async Task<IReadOnlyList<CfdiLineInput>> LinesForAsync(CfdiInvoice invoice, CancellationToken cancellationToken)
    {
        if (invoice.Type == CfdiType.Egress)
        {
            var returnLines = await db.SalesReturnLines.AsNoTracking().Where(line => line.SalesReturnId == invoice.SalesReturnId)
                .OrderBy(line => line.Id).ToListAsync(cancellationToken);
            var returnMaterialIds = returnLines.Select(line => line.MaterialId).Distinct().ToList();
            var returnKeys = await db.Materials.AsNoTracking().Where(item => returnMaterialIds.Contains(item.Id))
                .ToDictionaryAsync(item => item.Id, item => item.SatCode, cancellationToken);
            return returnLines.Select(line => new CfdiLineInput(
                string.IsNullOrWhiteSpace(returnKeys.GetValueOrDefault(line.MaterialId)) ? SatCatalogs.DefaultProductKey : returnKeys[line.MaterialId]!.Trim(),
                line.SourceKey, line.Quantity, SatCatalogs.DefaultUnitKey, line.UnitOfMeasure, $"Devolución: {line.Description}",
                line.UnitPrice, line.Subtotal, 0m, Taxable: true, line.TaxRate, line.TaxAmount, line.IepsRate, line.IepsAmount)).ToList();
        }

        if (invoice.Type != CfdiType.Income || invoice.DeliveryOrderId is null) return [];

        var order = await db.DeliveryOrders.AsNoTracking().Include(item => item.SalesLines)
            .FirstOrDefaultAsync(item => item.Id == invoice.DeliveryOrderId, cancellationToken);
        if (order is null) return [];

        var materialIds = order.SalesLines.Select(line => line.MaterialId).Distinct().ToList();
        var keys = await db.Materials.AsNoTracking().Where(item => materialIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.SatCode, cancellationToken);

        var lines = order.SalesLines.OrderBy(line => line.LineNumber).Select(line => new CfdiLineInput(
            string.IsNullOrWhiteSpace(keys.GetValueOrDefault(line.MaterialId)) ? SatCatalogs.DefaultProductKey : keys[line.MaterialId]!.Trim(),
            line.SourceKey,
            line.Quantity,
            SatCatalogs.DefaultUnitKey,
            line.UnitOfMeasure,
            line.Description,
            line.UnitPrice,
            line.Subtotal + line.DiscountAmount,
            line.DiscountAmount,
            Taxable: true,
            line.TaxRate,
            line.TaxAmount,
            line.IepsRate,
            line.IepsAmount)).ToList();

        if (order.DeliverySurcharge > 0)
        {
            lines.Add(new CfdiLineInput(CfdiXmlBuilder.FreightProductKey, null, 1m, CfdiXmlBuilder.ServiceUnitKey, "Servicio",
                $"Cargo por entrega fuera de zona ({order.DeliveryZone ?? order.Sector})", order.DeliverySurcharge, order.DeliverySurcharge, 0m,
                Taxable: false, 0m, 0m, 0m, 0m));
        }

        return lines;
    }

    private async Task<(string? Xml, string? Blocker)> BuildXmlAsync(CfdiInvoice invoice, bool stampRelated, CancellationToken cancellationToken)
    {
        var issuedLocal = TimeZoneInfo.ConvertTimeFromUtc(invoice.CreatedAtUtc, clock.TimeZone);

        if (invoice.Type == CfdiType.Income)
        {
            var lines = await LinesForAsync(invoice, cancellationToken);
            return lines.Count == 0
                ? (null, "La venta no tiene partidas para facturar.")
                : (CfdiXmlBuilder.BuildIncome(invoice, lines, issuedLocal), null);
        }

        if (invoice.Type == CfdiType.Egress)
        {
            var original = invoice.RelatedInvoiceId is { } originalId
                ? await db.CfdiInvoices.AsNoTracking().FirstOrDefaultAsync(item => item.Id == originalId, cancellationToken)
                : null;
            if (original is not { Status: CfdiStatus.Stamped, Uuid: not null })
            {
                return (null, "La nota de crédito requiere la factura de ingreso timbrada y vigente.");
            }

            var lines = await LinesForAsync(invoice, cancellationToken);
            return lines.Count == 0
                ? (null, "La devolución no tiene partidas.")
                : (CfdiXmlBuilder.BuildEgress(invoice, lines, issuedLocal, original.Uuid), null);
        }

        var related = invoice.RelatedInvoiceId is { } relatedId
            ? await db.CfdiInvoices.FirstOrDefaultAsync(item => item.Id == relatedId, cancellationToken)
            : null;
        if (related is null) return (null, "El complemento no tiene factura PPD relacionada.");

        if (related.Status != CfdiStatus.Stamped && stampRelated && related.Status != CfdiStatus.Cancelled)
        {
            related = await StampAsync(related.Id, cancellationToken);
        }

        if (related.Status != CfdiStatus.Stamped || related.Uuid is null)
        {
            return (null, $"La factura PPD {related.Serie}-{related.Folio} aún no está timbrada ({related.Status}); se timbrará el complemento después.");
        }

        var payment = invoice.CreditPaymentId is { } paymentId
            ? await db.CreditPayments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == paymentId, cancellationToken)
            : null;
        if (payment is null) return (null, "El complemento no tiene abono relacionado.");

        var orderLines = await db.SalesOrderLines.AsNoTracking().Where(line => line.DeliveryOrderId == related.DeliveryOrderId).ToListAsync(cancellationToken);
        var taxes = CfdiXmlBuilder.ProrateTaxes(CfdiXmlBuilder.TaxGroups(orderLines), related.Total, payment.Amount);
        var input = new CfdiPaymentInput(
            TimeZoneInfo.ConvertTimeFromUtc(payment.PaidAtUtc, clock.TimeZone),
            payment.PaymentFormCode, payment.Amount, payment.PartialityNumber, payment.PreviousBalance, payment.NewBalance,
            related.Uuid, related.Serie, related.Folio, taxes);

        return (CfdiXmlBuilder.BuildPayment(invoice, input, issuedLocal), null);
    }

    private async Task<CfdiInvoice> FailAsync(CfdiInvoice invoice, CfdiErrorKind kind, string message, CancellationToken cancellationToken)
    {
        invoice.Status = CfdiStatus.Error;
        invoice.ErrorKind = kind;
        invoice.LastError = message.Length > 2000 ? message[..2000] : message;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await db.Entry(invoice).ReloadAsync(cancellationToken);
        }

        logger.LogWarning("CFDI {Serie}-{Folio} sin timbrar ({Kind}): {Error}", invoice.Serie, invoice.Folio, kind, invoice.LastError);
        return invoice;
    }

    private void ApplyParties(CfdiInvoice invoice, CfdiReceiver receiver)
    {
        invoice.IssuerRfc = company.Rfc;
        invoice.IssuerName = company.LegalName;
        invoice.IssuerFiscalRegime = company.FiscalRegime;
        invoice.ExpeditionPostalCode = company.PostalCode;
        invoice.ReceiverRfc = receiver.Rfc;
        invoice.ReceiverName = receiver.Name;
        invoice.ReceiverFiscalRegime = receiver.FiscalRegime;
        invoice.ReceiverPostalCode = receiver.PostalCode;
        invoice.CfdiUse = receiver.CfdiUse;
    }

    private async Task<Dictionary<int, (string? Folio, bool Cancelled)>> OrderFoliosAsync(IEnumerable<CfdiInvoice> invoices, CancellationToken cancellationToken)
    {
        var ids = invoices.Where(item => item.DeliveryOrderId is not null).Select(item => item.DeliveryOrderId!.Value).Distinct().ToList();
        return await db.DeliveryOrders.AsNoTracking().Where(item => ids.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => (item.ExternalFolio, item.Status == OrderStatus.Cancelled), cancellationToken);
    }

    public async Task<CfdiInvoiceResponse> ToResponseAsync(CfdiInvoice invoice, CancellationToken cancellationToken)
    {
        var folios = await OrderFoliosAsync([invoice], cancellationToken);
        var order = invoice.DeliveryOrderId is { } id ? folios.GetValueOrDefault(id) : default;
        return ToResponse(invoice, order.Folio, order.Cancelled);
    }

    public static CfdiInvoiceResponse ToResponse(CfdiInvoice invoice, string? orderFolio, bool orderCancelled = false) => new(
        invoice.Id, invoice.Type.ToString(), invoice.Serie, invoice.Folio, invoice.DeliveryOrderId, orderFolio, invoice.RelatedInvoiceId,
        invoice.PaymentMethodCode, invoice.PaymentFormCode, invoice.ReceiverRfc, invoice.ReceiverName, invoice.ReceiverFiscalRegime,
        invoice.ReceiverPostalCode, invoice.CfdiUse, invoice.Subtotal, invoice.Discount, invoice.IvaAmount, invoice.IepsAmount, invoice.Total,
        invoice.Status.ToString(), invoice.Uuid, invoice.StampedAtUtc, invoice.PacProvider,
        invoice.PacProvider == SandboxPacService.Provider, invoice.StampAttempts, invoice.ErrorKind.ToString(), invoice.LastError,
        invoice.CreatedAtUtc, invoice.CancelledAtUtc, invoice.CancellationReason, invoice.WarehouseId, orderCancelled, invoice.IdempotencyKey);
}
