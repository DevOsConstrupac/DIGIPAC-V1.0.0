using System.Text.RegularExpressions;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Commercial;

/// <summary>PCI: nunca se guarda ni se registra el número completo de una tarjeta; solo «************1234».</summary>
public static class CardMasking
{
    private static readonly Regex Pan = new(@"(?<!\d)(?:\d[ -]?){12,18}\d(?!\d)", RegexOptions.Compiled);

    /// <summary>Acepta el número completo o los últimos 4 dígitos y devuelve solo la máscara.</summary>
    public static string? Mask(string? cardNumberOrLast4)
    {
        var digits = new string((cardNumberOrLast4 ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        return digits.Length < 4 ? null : $"************{digits[^4..]}";
    }

    /// <summary>Sustituye cualquier número de tarjeta que se haya capturado por error en referencias o notas.</summary>
    public static string? Scrub(string? text) =>
        string.IsNullOrEmpty(text) ? text : Pan.Replace(text, match => Mask(match.Value) ?? match.Value);
}

/// <summary>Cotización → Pedido/Venta → Factura (CFDI), al estilo de los documentos encadenados de Intelisis.</summary>
public sealed class QuoteService(
    AppDbContext db,
    PriceListService priceLists,
    SalesOrderService sales,
    IBusinessClock clock,
    ICurrentUser currentUser,
    ILogger<QuoteService> logger)
{
    public async Task<QuoteResponse> CreateAsync(CreateQuoteRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == request.CustomerId && item.IsActive, cancellationToken)
                       ?? throw new BadRequestException("El cliente no existe o está inactivo.", "customer.invalid");
        if (!await db.Warehouses.AnyAsync(item => item.Id == request.WarehouseId && item.IsActive, cancellationToken))
        {
            throw new BadRequestException("El almacén o sucursal no existe o está inactivo.", "warehouse.invalid");
        }

        if (request.Lines.GroupBy(line => line.MaterialId).Any(group => group.Count() > 1))
        {
            throw new BadRequestException("Cada material debe aparecer una sola vez en la cotización.", "quote.duplicated_materials");
        }

        var ids = request.Lines.Select(line => line.MaterialId).ToList();
        var materials = await db.Materials.AsNoTracking().Where(item => ids.Contains(item.Id)).ToDictionaryAsync(item => item.Id, cancellationToken);
        var lines = new List<QuoteLine>();
        foreach (var (line, index) in request.Lines.Select((line, index) => (line, index)))
        {
            if (!materials.TryGetValue(line.MaterialId, out var material) || !material.IsActive || material.IsObsolete || !material.IsSellable)
            {
                throw new BusinessRuleException($"Partida {index + 1}: el material no existe o no está a la venta.", "material.not_sellable");
            }

            // Respeta las condiciones del cliente: lista de cliente, de clientes frecuentes, de sucursal o precio sugerido.
            var unitPrice = line.UnitPrice is { } manual
                ? Math.Round(manual, 4)
                : (await priceLists.QuoteAsync(material.Id, line.Quantity, request.WarehouseId, customer.Id, null, cancellationToken)).UnitPrice;
            var gross = Math.Round(line.Quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
            var discount = Math.Round(line.DiscountAmount ?? 0m, 2, MidpointRounding.AwayFromZero);
            if (discount > gross) throw new BadRequestException($"Partida {index + 1}: el descuento supera el importe.", "quote.discount_exceeds_amount");
            var subtotal = gross - discount;
            var ieps = Math.Round(subtotal * material.IepsRate / 100m, 2, MidpointRounding.AwayFromZero);
            var tax = Math.Round((subtotal + ieps) * material.TaxRate / 100m, 2, MidpointRounding.AwayFromZero) + ieps;
            lines.Add(new QuoteLine
            {
                LineNumber = index + 1, MaterialId = material.Id, SourceKey = material.SourceKey, Description = material.Description,
                UnitOfMeasure = material.UnitOfMeasure, Quantity = line.Quantity, UnitPrice = unitPrice, DiscountAmount = discount,
                TaxRate = material.TaxRate, Subtotal = subtotal, TaxAmount = tax, Total = subtotal + tax,
            });
        }

        var quote = new Quote
        {
            CustomerId = customer.Id,
            CustomerName = customer.LegalName,
            CustomerPhone = string.IsNullOrWhiteSpace(customer.Phone) ? null : customer.Phone,
            WarehouseId = request.WarehouseId,
            ValidUntil = clock.Today.AddDays(request.ValidDays),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            Subtotal = lines.Sum(line => line.Subtotal),
            DiscountAmount = lines.Sum(line => line.DiscountAmount),
            TaxAmount = lines.Sum(line => line.TaxAmount),
            Total = lines.Sum(line => line.Total),
            CreatedAtUtc = clock.UtcNow,
            CreatedByUserId = userId,
            Lines = lines,
        };

        db.Quotes.Add(quote);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Cotización {Folio} para cliente {CustomerId}: total {Total:0.00}", quote.Folio, customer.Id, quote.Total);
        return await GetAsync(quote.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<QuoteResponse>> ListAsync(string? status, int? customerId, int? warehouseId, CancellationToken cancellationToken)
    {
        var query = db.Quotes.AsNoTracking().Include(item => item.Lines).AsQueryable();
        if (customerId is { } customer) query = query.Where(item => item.CustomerId == customer);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<QuoteStatus>(status, true, out var parsed)) query = query.Where(item => item.Status == parsed);
        var quotes = await query.OrderByDescending(item => item.Id).Take(200).ToListAsync(cancellationToken);
        return await ToResponsesAsync(quotes, cancellationToken);
    }

    public async Task<QuoteResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var quote = await db.Quotes.AsNoTracking().Include(item => item.Lines).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new NotFoundException($"No existe la cotización #{id}.", "quote.not_found");
        return (await ToResponsesAsync([quote], cancellationToken))[0];
    }

    public async Task<QuoteResponse> CancelAsync(int id, CancellationToken cancellationToken)
    {
        var quote = await db.Quotes.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new NotFoundException($"No existe la cotización #{id}.", "quote.not_found");
        if (quote.Status != QuoteStatus.Draft) throw new ConflictException("Solo se cancela una cotización vigente.", "quote.not_draft");
        quote.Status = QuoteStatus.Cancelled;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// Se «reserva» la cotización (estado Convertida, protegida por RowVersion) antes de vender: dos conversiones simultáneas
    /// no generan dos ventas. Si la venta falla, la cotización vuelve a quedar vigente.
    /// </summary>
    public async Task<SalesOrderResponse> ConvertAsync(int id, ConvertQuoteRequest request, CancellationToken cancellationToken)
    {
        var quote = await db.Quotes.Include(item => item.Lines).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new NotFoundException($"No existe la cotización #{id}.", "quote.not_found");
        if (quote.Status == QuoteStatus.Converted) throw new ConflictException($"La cotización ya se convirtió en el pedido #{quote.ConvertedOrderId}.", "quote.already_converted");
        if (quote.Status != QuoteStatus.Draft) throw new ConflictException("La cotización está cancelada.", "quote.not_draft");
        if (quote.ValidUntil.Date < clock.Today) throw new BusinessRuleException($"La cotización venció el {quote.ValidUntil:dd/MM/yyyy}; genera una nueva.", "quote.expired");

        quote.Status = QuoteStatus.Converted;
        quote.ConvertedAtUtc = clock.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Otro usuario está convirtiendo esta cotización.", "quote.conversion_in_progress");
        }

        var lines = quote.Lines.OrderBy(line => line.LineNumber).ToList();
        var actions = request.Fulfillment.ToDictionary(item => item.MaterialId);
        var saleRequest = new CreateSalesOrderRequest
        {
            Customer = string.IsNullOrWhiteSpace(request.Customer) ? quote.CustomerName : request.Customer,
            CustomerId = quote.CustomerId,
            CustomerPhone = request.CustomerPhone ?? quote.CustomerPhone ?? string.Empty,
            Weight = request.Weight,
            DeliveryAddress = request.DeliveryAddress,
            Sector = request.Sector,
            ScheduledDate = request.ScheduledDate,
            DeliveryLatitude = request.DeliveryLatitude,
            DeliveryLongitude = request.DeliveryLongitude,
            WarehouseId = quote.WarehouseId,
            DestinationWarehouseId = request.DestinationWarehouseId,
            Payment = request.Payment,
            Lines = lines.Select(line => new SalesOrderLineRequest
            {
                MaterialId = line.MaterialId,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                DiscountAmount = line.DiscountAmount,
                FulfillmentAction = actions.TryGetValue(line.MaterialId, out var action) ? action.FulfillmentAction : SalesOrderService.Reserve,
                SupplierId = actions.TryGetValue(line.MaterialId, out var supplier) ? supplier.SupplierId : null,
            }).ToList(),
        };

        SalesOrderResponse sale;
        var quoteId = quote.Id;
        try
        {
            sale = await sales.CreateAsync(saleRequest, cancellationToken);
        }
        catch
        {
            db.ChangeTracker.Clear();
            var rollback = await db.Quotes.FirstAsync(item => item.Id == quoteId, CancellationToken.None);
            rollback.Status = QuoteStatus.Draft;
            rollback.ConvertedAtUtc = null;
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        db.ChangeTracker.Clear();
        var converted = await db.Quotes.FirstAsync(item => item.Id == quoteId, cancellationToken);
        converted.ConvertedOrderId = sale.Id;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Cotización {Folio} convertida en la venta {Sale}", converted.Folio, sale.Folio);
        return sale;
    }

    private async Task<List<QuoteResponse>> ToResponsesAsync(IReadOnlyList<Quote> quotes, CancellationToken cancellationToken)
    {
        var orderIds = quotes.Where(item => item.ConvertedOrderId is not null).Select(item => item.ConvertedOrderId!.Value).ToList();
        var folios = await db.DeliveryOrders.AsNoTracking().Where(item => orderIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.ExternalFolio, cancellationToken);
        var invoices = await db.CfdiInvoices.AsNoTracking()
            .Where(item => item.Type == CfdiType.Income && item.DeliveryOrderId != null && orderIds.Contains(item.DeliveryOrderId.Value))
            .Select(item => new { item.Id, item.DeliveryOrderId, item.Status, item.Uuid })
            .ToListAsync(cancellationToken);
        var materialIds = quotes.SelectMany(item => item.Lines).Select(line => line.MaterialId).Distinct().ToList();
        var stock = await db.WarehouseStocks.AsNoTracking().Where(item => materialIds.Contains(item.MaterialId))
            .Select(item => new { item.WarehouseId, item.MaterialId, Available = item.QuantityOnHand - item.QuantityReserved })
            .ToListAsync(cancellationToken);
        var today = clock.Today;

        return quotes.Select(quote =>
        {
            var invoice = invoices.Where(item => item.DeliveryOrderId == quote.ConvertedOrderId).MaxBy(item => item.Id);
            var expired = quote.Status == QuoteStatus.Draft && quote.ValidUntil.Date < today;
            return new QuoteResponse(
                quote.Id, quote.Folio, quote.CustomerId, quote.CustomerName, quote.CustomerPhone, quote.WarehouseId,
                (expired ? QuoteStatus.Expired : quote.Status).ToString(), quote.ValidUntil, expired, quote.Notes, quote.Subtotal,
                quote.DiscountAmount, quote.TaxAmount, quote.Total, quote.CreatedAtUtc, quote.CreatedByUserId, quote.ConvertedOrderId,
                quote.ConvertedOrderId is { } order ? folios.GetValueOrDefault(order) : null, invoice?.Id, invoice?.Status.ToString(), invoice?.Uuid,
                quote.Lines.OrderBy(line => line.LineNumber).Select(line => new QuoteLineResponse(
                    line.LineNumber, line.MaterialId, line.SourceKey, line.Description, line.UnitOfMeasure, line.Quantity, line.UnitPrice,
                    line.DiscountAmount, line.TaxRate, line.Subtotal, line.TaxAmount, line.Total,
                    stock.FirstOrDefault(item => item.WarehouseId == quote.WarehouseId && item.MaterialId == line.MaterialId)?.Available)).ToList());
        }).ToList();
    }
}
