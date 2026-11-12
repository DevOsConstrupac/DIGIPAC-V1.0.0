using Digipac.DTOs;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Digipac.Errors;
using Digipac.Notifications;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderRepository _orders;
    private readonly OrderStatusService _orderStatusService;
    private readonly OrderTransitionService _transitions;
    private readonly INotificationService _notifications;
    private readonly ICurrentUser _currentUser;
    private readonly AppDbContext _db;

    private static readonly OrderStatus[] EditableStatuses =
    [
        OrderStatus.Created, OrderStatus.Validated, OrderStatus.PendingValidation,
        OrderStatus.PendingInventoryValidation, OrderStatus.InventoryValidated,
        OrderStatus.PendingLogisticsValidation, OrderStatus.LogisticsValidated,
        OrderStatus.PendingRouting, OrderStatus.Rescheduled, OrderStatus.Returned,
        OrderStatus.Planned, OrderStatus.InPreparation, OrderStatus.Assigned
    ];

    public OrdersController(
        IOrderRepository orders,
        OrderStatusService orderStatusService,
        OrderTransitionService transitions,
        INotificationService notifications,
        ICurrentUser currentUser,
        AppDbContext db)
    {
        _orders = orders;
        _orderStatusService = orderStatusService;
        _transitions = transitions;
        _notifications = notifications;
        _currentUser = currentUser;
        _db = db;
    }

    [HttpGet]
    [Authorize(Roles =
        AppRoles.Administrator + "," +
        AppRoles.Direction + "," +
        AppRoles.IT + "," +
        AppRoles.Logistics + "," +
        AppRoles.Supervisor + "," +
        AppRoles.Sales + "," +
        AppRoles.Inventory + "," +
        AppRoles.Purchasing + "," +
        AppRoles.Warehouse)]
    public async Task<ActionResult<IReadOnlyList<DeliveryOrder>>> GetAll(
        CancellationToken cancellationToken)
    {
        var orders = await _orders.GetAllAsync(cancellationToken);
        var role = _currentUser.Role;

        return Ok(orders.Select(order => RoleDataVisibility.ForRole(order, role)).ToList());
    }

    [HttpGet("pending")]
    [Authorize(Roles = AppRoles.Administrator + "," + AppRoles.Direction + "," + AppRoles.IT + "," + AppRoles.Logistics + "," + AppRoles.Supervisor + "," + AppRoles.Inventory + "," + AppRoles.Purchasing + "," + AppRoles.Warehouse)]
    public async Task<ActionResult<PagedOrdersResponse>> GetPending([FromQuery] int page = 1, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
        => Ok(await GetPagedAsync(false, page, search, cancellationToken));

    [HttpGet("logistics-board")]
    [Authorize(Policy = AppPolicies.LogisticsBoard)]
    public async Task<ActionResult<LogisticsBoardResponse>> GetLogisticsBoard(
        [FromServices] LogisticsBoardService board,
        [FromServices] IUserScope scope,
        [FromQuery] int deliveredDays = 7,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
        => Ok(await board.GetAsync(deliveredDays, search, cancellationToken, await scope.RequireAsync(cancellationToken)));

    [HttpGet("history")]
    [Authorize(Policy = AppPolicies.SalesHistory)]
    public async Task<ActionResult<PagedOrdersResponse>> GetHistory([FromQuery] int page = 1, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
        => Ok(await GetPagedAsync(true, page, search, cancellationToken));

    private async Task<PagedOrdersResponse> GetPagedAsync(bool history, int page, string? search, CancellationToken cancellationToken)
    {
        const int pageSize = 50;
        page = Math.Max(1, page);
        var query = _db.DeliveryOrders.AsNoTracking().Where(x => history
            ? x.Status == OrderStatus.Finished
            : x.Status != OrderStatus.Finished && x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Customer.Contains(term) || x.DeliveryAddress.Contains(term) || x.Sector.Contains(term) || (x.ExternalFolio != null && x.ExternalFolio.Contains(term)));
        }
        var total = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Min(page, totalPages);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        items = items.Select(order => RoleDataVisibility.ForRole(order, _currentUser.Role)).ToList();
        return new PagedOrdersResponse(items, page, pageSize, total, totalPages);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles =
        AppRoles.Administrator + "," +
        AppRoles.IT + "," +
        AppRoles.Logistics + "," +
        AppRoles.Direction + "," +
        AppRoles.Supervisor + "," +
        AppRoles.Sales + "," +
        AppRoles.Inventory + "," +
        AppRoles.Purchasing + "," +
        AppRoles.Warehouse + "," +
        AppRoles.Driver)]
    public async Task<ActionResult<DeliveryOrder>> GetById(int id, CancellationToken cancellationToken)
    {
        var order = await _orders.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("No se encontró el pedido.", "order.not_found");
        }

        if (_currentUser.IsInRole(AppRoles.Driver) && !await DriverHasOrderAsync(id, cancellationToken))
        {
            throw new NotFoundException("No se encontró el pedido.", "order.not_found");
        }

        return Ok(RoleDataVisibility.ForRole(order, _currentUser.Role));
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.IT + "," + AppRoles.Logistics + "," + AppRoles.Supervisor + "," + AppRoles.Sales)]
    public async Task<ActionResult<DeliveryOrder>> Create(
        [FromBody] CreateDeliveryOrderRequest request, [FromServices] IBusinessClock clock, CancellationToken cancellationToken)
    {
        var userId = _currentUser.RequireId();

        var order = new DeliveryOrder
        {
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

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var createdOrder = await _orders.CreateAsync(order, cancellationToken)
            ?? throw new ConflictException("No fue posible registrar el pedido.", "order.create_failed");

        var tracked = await _db.DeliveryOrders.FirstAsync(item => item.Id == createdOrder.Id, cancellationToken);
        await _transitions.RegisterCreatedAsync(tracked, userId, "captura manual", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await _notifications.PublishPendingAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = tracked.Id }, tracked);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.IT + "," + AppRoles.Logistics + "," + AppRoles.Supervisor + "," + AppRoles.Sales)]
    public async Task<ActionResult<DeliveryOrder>> Update(int id,
        [FromBody] UpdateDeliveryOrderRequest request, [FromServices] IBusinessClock clock, CancellationToken cancellationToken)
    {
        byte[] clientVersion;

        try
        {
            clientVersion = Convert.FromBase64String(request.RowVersion);
        }
        catch (FormatException)
        {
            throw new BadRequestException("La versión del pedido no es válida. Recarga la página.", "order.invalid_row_version");
        }

        var existingOrder = await _orders.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("No se encontró el pedido.", "order.not_found");

        // La versión se compara antes que el estatus para que el usuario vea el mensaje de concurrencia.
        if (!existingOrder.RowVersion.AsSpan().SequenceEqual(clientVersion))
        {
            throw new ConflictException(
                "Otro usuario modificó este pedido mientras lo editabas. Recarga la información e inténtalo de nuevo.",
                "order.concurrency_conflict");
        }

        if (!EditableStatuses.Contains(existingOrder.Status))
        {
            throw new ConflictException(
                "El pedido ya está asignado a una carga o en ruta; sus datos ya no pueden editarse. " +
                "Sácalo de la ruta desde el panel de órdenes si necesitas corregirlo.",
                "order.not_editable");
        }

        var deliveredWeight = await _db.PartialDeliveries
            .Where(item => item.OrderId == id)
            .SumAsync(item => (decimal?)item.DeliveredWeight, cancellationToken) ?? 0m;

        if (request.Weight <= deliveredWeight)
        {
            throw new BusinessRuleException(
                $"El peso debe ser mayor a lo ya entregado en entregas parciales ({deliveredWeight:0.##} kg).",
                "order.weight_below_delivered");
        }

        existingOrder.Customer = request.Customer.Trim();
        existingOrder.Weight = request.Weight;
        existingOrder.DeliveryAddress = request.DeliveryAddress.Trim();
        existingOrder.Sector = request.Sector.Trim();
        existingOrder.ScheduledDate = request.ScheduledDate is { } scheduled ? clock.ToBusinessDate(scheduled) : null;
        existingOrder.RowVersion = clientVersion;

        // El repositorio vuelve a comparar RowVersion dentro del UPDATE; eso cubre un cambio entre esta lectura y el guardado.
        if (!await _orders.UpdateAsync(existingOrder, cancellationToken))
        {
            throw new NotFoundException("No se encontró el pedido.", "order.not_found");
        }

        return Ok(await _orders.GetByIdAsync(id, cancellationToken));
    }

    /// <summary>Endpoint heredado: toda transición se valida contra WorkflowDefinitions, sin saltos de etapa.</summary>
    [HttpPatch("{id:int}/estatus")]
    public async Task<ActionResult<DeliveryOrder>> ChangeStatus(int id,
        [FromBody] ChangeOrderStatusRequest request, CancellationToken cancellationToken)
    {
        var order = await _orderStatusService.ChangeStatusAsync(
            orderId: id,
            newStatus: request.NewStatus,
            reason: request.Reason,
            ticketReference: request.TicketReference,
            isRollback: request.IsRollback,
            cancellationToken: cancellationToken);

        return Ok(order);
    }

    [HttpGet("{id:int}/historial")]
    [Authorize(Roles =
        AppRoles.IT + "," +
        AppRoles.Administrator + "," + 
        AppRoles.Direction + "," +
        AppRoles.Logistics + "," +
        AppRoles.Supervisor )]

    public async Task<ActionResult<IReadOnlyList<OrderStatusHistory>>> 
        GetHistory(int id, [FromServices] Digipac.Data.AppDbContext db, CancellationToken cancellationToken)
    {
        var orderExists = await db.DeliveryOrders.AnyAsync(x => x.Id == id, cancellationToken);

        if (!orderExists)
        {
            throw new NotFoundException($"No se encontró el pedido #{id}.", "order.not_found");
        }

        var history = await db.OrderStatusHistories.AsNoTracking().Where(x => x.OrderId == id).
            OrderBy(x => x.ChangedAt).ThenBy(x => x.Id).ToListAsync(cancellationToken);

        return Ok(history);
    }

    private Task<bool> DriverHasOrderAsync(int orderId, CancellationToken cancellationToken)
    {
        var driverId = _currentUser.Id;
        return _db.LoadOrders.AnyAsync(item =>
            item.OrderId == orderId &&
            LoadLifecycleService.ActiveStatuses.Contains(item.Load.Status) &&
            item.Load.DriverUserId == driverId, cancellationToken);
    }
}
