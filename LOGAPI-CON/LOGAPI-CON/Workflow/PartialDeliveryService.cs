using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Services;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Workflow;

/// <summary>
/// Registro de entregas parciales compartido por el endpoint dedicado y la interfaz de trabajo
/// del chofer. No guarda: el llamador confirma la transacción.
/// </summary>
public sealed class PartialDeliveryService(
    AppDbContext db,
    OrderTransitionService transitions,
    SalesReservationService reservations,
    IBusinessClock clock)
{
    public async Task<PartialDelivery> RegisterAsync(
        DeliveryOrder order,
        decimal deliveredWeight,
        string reason,
        string? comments,
        DateTime? rescheduledDate,
        string userId,
        CancellationToken cancellationToken)
    {
        if (order.Status != OrderStatus.InTransit)
        {
            throw new BusinessRuleException(
                "Solo se puede registrar una entrega parcial cuando el pedido está en ruta.",
                "order.partial_requires_in_transit");
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 3)
        {
            throw new BadRequestException("Indica el motivo de la entrega parcial (mínimo 3 caracteres).", "partial.reason_required");
        }

        if (rescheduledDate is null)
        {
            throw new BadRequestException("Debes indicar la nueva fecha de entrega del remanente.", "partial.date_required");
        }

        // "Hoy" en la zona de negocio (America/Merida), no en la del servidor.
        var newDate = clock.ToBusinessDate(rescheduledDate.Value);

        if (newDate < clock.Today)
        {
            throw new BadRequestException("La nueva fecha de entrega no puede estar en el pasado.", "partial.date_in_past");
        }

        if (deliveredWeight <= 0)
        {
            throw new BadRequestException("El peso entregado debe ser mayor a cero.", "partial.weight_invalid");
        }

        var alreadyDelivered = await db.PartialDeliveries
            .Where(item => item.OrderId == order.Id)
            .SumAsync(item => (decimal?)item.DeliveredWeight, cancellationToken) ?? 0m;

        var pendingWeight = order.Weight - alreadyDelivered - deliveredWeight;

        if (pendingWeight <= 0)
        {
            throw new BusinessRuleException(
                $"El peso entregado no deja remanente (pendiente actual: {order.Weight - alreadyDelivered:0.##} kg). " +
                "Si se entregó todo, registra una entrega completa.",
                "partial.no_remaining_weight");
        }

        var partial = new PartialDelivery
        {
            OrderId = order.Id,
            OrderedWeight = order.Weight,
            DeliveredWeight = deliveredWeight,
            PendingWeight = pendingWeight,
            Reason = reason.Trim(),
            Comments = string.IsNullOrWhiteSpace(comments) ? null : comments.Trim(),
            RescheduledDate = newDate,
            RegisteredByUserId = userId,
            RegisteredAtUtc = DateTime.UtcNow
        };

        db.PartialDeliveries.Add(partial);
        order.ScheduledDate = newDate;

        // Inventario: sale la misma proporción de lo reservado que el peso entregado representa
        // sobre el peso que faltaba entregar. El remanente sigue reservado para la nueva ruta y se
        // despacha por completo cuando el pedido llegue a Entregado.
        var weightBefore = order.Weight - alreadyDelivered;
        var fraction = Math.Round(deliveredWeight / weightBefore, 6);
        await reservations.DispatchForOrderAsync(order.Id, fraction, userId,
            $"Salida por entrega parcial del pedido #{order.Id}: {deliveredWeight:0.##} de {weightBefore:0.##} kg", cancellationToken);

        await transitions.ApplyAsync(order, OrderStatus.PartiallyDelivered, userId, reason, cancellationToken);

        return partial;
    }
}
