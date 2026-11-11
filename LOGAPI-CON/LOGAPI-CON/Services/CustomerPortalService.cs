using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Consulta pública del estatus de un pedido: el cliente se identifica con su celular (registrado al
/// vender) y el número de pedido o folio. Si cualquiera de los dos no coincide la respuesta es la misma
/// ("no encontrado"), para no revelar qué pedidos o teléfonos existen. El endpoint tiene límite de intentos.
/// </summary>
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

        // "123" → pedido #123; "VENTA-000123" o el folio completo con traspasos/compras.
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
            // Sin el teléfono ni el folio completos en la bitácora (datos personales).
            logger.LogInformation("Consulta pública sin coincidencia (folio {FolioPrefix}…)", cleanFolio[..Math.Min(4, cleanFolio.Length)]);
            throw new NotFoundException(NotFoundMessage, "portal.not_found");
        }

        // El folio visible es el de la venta, sin los folios internos de traspasos o compras.
        var visibleFolio = found.ExternalFolio is { } full && full.StartsWith("VENTA-", StringComparison.Ordinal)
            ? string.Join('-', full.Split('-').Take(2))
            : found.ExternalFolio;

        return new PublicOrderStatusResponse(
            found.Id, visibleFolio, found.Customer, found.DeliveryAddress, found.Weight, (int)found.Status,
            found.CreatedAt, found.ScheduledDate, found.Total, Math.Max(0m, found.Total - found.AmountPaid),
            found.PaymentStatus?.ToString(), found.Items);
    }
}
