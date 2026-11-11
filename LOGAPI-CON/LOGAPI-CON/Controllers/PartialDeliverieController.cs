using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using LOGAPI_CON.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

[ApiController]
[Route("api/orders/{orderId:int}/partial-deliveries")]
[Authorize(Roles =
    AppRoles.Driver + "," +
    AppRoles.Supervisor + "," +
    AppRoles.Logistics + "," +
    AppRoles.Administrator + "," +
    AppRoles.Owner + "," +
    AppRoles.IT)]
public sealed class PartialDeliveriesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PartialDeliveryService _partialDeliveries;
    private readonly INotificationService _notifications;
    private readonly ICurrentUser _currentUser;

    public PartialDeliveriesController(
        AppDbContext db,
        PartialDeliveryService partialDeliveries,
        INotificationService notifications,
        ICurrentUser currentUser)
    {
        _db = db;
        _partialDeliveries = partialDeliveries;
        _notifications = notifications;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PartialDelivery>>> GetAll(
        int orderId,
        CancellationToken cancellationToken)
    {
        var orderExists = await _db.DeliveryOrders
            .AnyAsync(
                order => order.Id == orderId,
                cancellationToken);

        if (!orderExists)
        {
            throw new NotFoundException("El pedido no existe.", "order.not_found");
        }

        var deliveries = await _db.PartialDeliveries
            .AsNoTracking()
            .Where(item => item.OrderId == orderId)
            .OrderBy(item => item.RegisteredAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(deliveries);
    }

    [HttpPost]
    public async Task<ActionResult<PartialDelivery>> Create(
        int orderId,
        [FromBody] CreatePartialDeliveryRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.RequireId();

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var order = await _db.DeliveryOrders.FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("El pedido no existe.", "order.not_found");

        var partialDelivery = await _partialDeliveries.RegisterAsync(
            order,
            request.DeliveredWeight,
            request.Reason,
            request.Comments,
            request.RescheduledDate,
            userId,
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await _notifications.PublishPendingAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAll), new { orderId }, partialDelivery);
    }
}
