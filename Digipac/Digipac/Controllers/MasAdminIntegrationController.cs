using Digipac.Data;
using Digipac.DTOs;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Services;
using Digipac.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

[ApiController]
[Route("api/integrations/mas-admin")]
[Authorize(Roles =
    AppRoles.IT + "," +
    AppRoles.Logistics + "," +
    AppRoles.Sales)]
public sealed class MasAdminIntegrationController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly OrderTransitionService _transitions;
    private readonly INotificationService _notifications;
    private readonly ICurrentUser _currentUser;

    public MasAdminIntegrationController(
        AppDbContext db,
        OrderTransitionService transitions,
        INotificationService notifications,
        ICurrentUser currentUser)
    {
        _db = db;
        _transitions = transitions;
        _notifications = notifications;
        _currentUser = currentUser;
    }

    [HttpPost("orders")]
    public async Task<ActionResult<DeliveryOrder>> ImportOrder(
        [FromBody] ImportMasAdminOrderRequest request,
        [FromServices] IBusinessClock clock,
        CancellationToken cancellationToken)
    {
        var externalFolio =
            request.ExternalFolio.Trim();
        var userId = _currentUser.RequireId();

        var existingOrder = await _db.DeliveryOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(
                order =>
                    order.ExternalFolio == externalFolio,
                cancellationToken);

        if (existingOrder is not null)
        {
            return Ok(new
            {
                created = false,
                duplicated = true,
                message =
                    "El folio ya estaba registrado.",
                order = existingOrder
            });
        }

        var order = new DeliveryOrder
        {
            ExternalFolio = externalFolio,
            Customer = request.Customer.Trim(),
            Weight = request.Weight,
            DeliveryAddress = request.DeliveryAddress.Trim(),
            Sector = request.Sector.Trim(),
            CreatedAt = DateTime.UtcNow,
            ScheduledDate = request.ScheduledDate is { } scheduled ? clock.ToBusinessDate(scheduled) : null,
            Status = OrderStatus.Created,
            IsPriority = false,
            PriorityReason = null
        };

        // Una sola transacción: pedido, historial de alta y avisos se guardan juntos o nada.
        await using (var transaction = await _db.Database.BeginTransactionAsync(cancellationToken))
        {
            _db.DeliveryOrders.Add(order);

            try
            {
                // Hace falta el Id del pedido para su historial.
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueViolation(exception))
            {
                // Otra importación del mismo folio ganó la carrera (índice único de ExternalFolio).
                await transaction.RollbackAsync(cancellationToken);
                _db.Entry(order).State = EntityState.Detached;

                var concurrentOrder = await _db.DeliveryOrders.AsNoTracking()
                    .FirstOrDefaultAsync(item => item.ExternalFolio == externalFolio, cancellationToken);

                if (concurrentOrder is not null)
                {
                    return Ok(new
                    {
                        created = false,
                        duplicated = true,
                        message = "El folio ya estaba registrado.",
                        order = concurrentOrder
                    });
                }

                throw;
            }

            await _transitions.RegisterCreatedAsync(order, userId, "integración MAS-Admin", cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // Los avisos en tiempo real se envían solo después del commit.
        await _notifications.PublishPendingAsync(cancellationToken);

        return Created( $"/api/Orders/{order.Id}", new
            {created = true, duplicated = false, message =
                "Pedido importado correctamente.", order });
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 };
}
