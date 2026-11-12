using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public sealed class CustomerPortalService(AppDbContext db, ILogger<CustomerPortalService> logger)
{
    public const string NotFoundMessage = "No encontramos un pedido con ese celular y folio. Verifica los datos.";

    public async Task<PublicOrderStatusResponse> LookupAsync(string? phone, string? folio, CancellationToken cancellationToken)
    {
        string normalizedPhone;
        try
        {
            normalizedPhone = SalesOrderService.NormalizePhone(phone);
        }
        catch (BadRequestException)
        {
            throw new BadRequestException("Ingresa tu celular a 10 dígitos.", "portal.invalid_phone");
        }

        var cleanFolio = (folio ?? string.Empty).Trim().TrimStart('#').ToUpperInvariant();
        if (cleanFolio.Length is 0 or > 60)
        {
            throw new BadRequestException("Ingresa el número de pedido o folio.", "portal.folio_required");
        }

        // "123" → pedido #123; también "VENTA-000123" o el folio completo.
        var query = db.DeliveryOrders.AsNoTracking().Where(order => order.CustomerPhone == normalizedPhone);
        query = int.TryParse(cleanFolio, out var orderId)
            ? query.Where(order => order.Id == orderId)
            : query.Where(order => order.ExternalFolio == cleanFolio || order.ExternalFolio!.StartsWith(cleanFolio + "-"));

        var found = await query
            .OrderByDescending(order => order.Id)
            .Select(order => new
            {
                order.Id,
                order.ExternalFolio,
                order.Customer,
                order.DeliveryAddress,
                order.Weight,
                order.Status,
                order.CreatedAt,
                order.ScheduledDate,
                order.Total,
                order.AmountPaid,
                order.PaymentStatus,
                Items = order.SalesLines.OrderBy(line => line.LineNumber)
                    .Select(line => new PublicOrderItem(line.Description, line.Quantity, line.UnitOfMeasure)).ToList(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (found is null)
        {
            // Sin teléfono ni folio completos en la bitácora (datos personales).
            logger.LogInformation("Consulta pública sin coincidencia (folio {FolioPrefix}…)", cleanFolio[..Math.Min(4, cleanFolio.Length)]);
            throw new NotFoundException(NotFoundMessage, "portal.not_found");
        }

        var visibleFolio = found.ExternalFolio is { } full && full.StartsWith("VENTA-", StringComparison.Ordinal)
            ? string.Join('-', full.Split('-').Take(2))
            : found.ExternalFolio;

        return new PublicOrderStatusResponse(
            found.Id, visibleFolio, found.Customer, found.DeliveryAddress, found.Weight, (int)found.Status,
            found.CreatedAt, found.ScheduledDate, found.Total, Math.Max(0m, found.Total - found.AmountPaid),
            found.PaymentStatus?.ToString(), found.Items);
    }
}
