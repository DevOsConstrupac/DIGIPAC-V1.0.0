using Digipac.Data;
using Digipac.Models;
using Digipac.Security;
using Digipac.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

public sealed record TrackingSnapshot(
    IReadOnlyList<DeliveryOrder> Orders,
    IReadOnlyList<Load> Loads,
    IReadOnlyList<Vehicle> Vehicles);

[ApiController]
[Route("api/tracking")]
[Authorize(Roles = LoadsController.Planners + "," + AppRoles.Driver)]
public sealed class TrackingController(AppDbContext db, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Solo pedidos en ruta. ClientValidated se incluye porque el chofer aún no confirma la entrega.</summary>
    public static readonly OrderStatus[] TrackedStatuses =
    [
        OrderStatus.InTransit,
        OrderStatus.ClientValidated
    ];

    private const int MaxOrders = 300;

    [HttpGet]
    public async Task<ActionResult<TrackingSnapshot>> Get(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var isDriver = currentUser.IsInRole(AppRoles.Driver) && !WorkflowDefinitions.IsSupervisory(currentUser.Role);

        var ordersQuery = db.DeliveryOrders.AsNoTracking().Where(order => TrackedStatuses.Contains(order.Status));

        if (isDriver)
        {
            ordersQuery = ordersQuery.Where(order => db.LoadOrders.Any(item =>
                item.OrderId == order.Id &&
                LoadLifecycleService.ActiveStatuses.Contains(item.Load.Status) &&
                (item.Load.DriverUserId == null || item.Load.DriverUserId == userId)));
        }

        var orders = await ordersQuery
            .OrderByDescending(order => order.StageEnteredAtUtc ?? order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Take(MaxOrders)
            .ToListAsync(cancellationToken);

        var orderIds = orders.Select(order => order.Id).ToList();

        var loadsQuery = db.Loads.AsNoTracking()
            .Include(load => load.Orders)
            .Where(load => load.Status == LoadStatus.InTransit && load.Orders.Any(item => orderIds.Contains(item.OrderId)));

        if (isDriver)
        {
            loadsQuery = loadsQuery.Where(load => load.DriverUserId == null || load.DriverUserId == userId);
        }

        var loads = await loadsQuery
            .OrderByDescending(load => load.Id)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var vehicleIds = loads.Select(load => load.VehicleId).Distinct().ToList();

        var vehicles = await db.Vehicles.AsNoTracking()
            .Where(vehicle => vehicleIds.Contains(vehicle.Id))
            .ToListAsync(cancellationToken);

        return Ok(new TrackingSnapshot(orders, loads, vehicles));
    }
}
