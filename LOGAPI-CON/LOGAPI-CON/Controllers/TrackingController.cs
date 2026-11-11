using LOGAPI_CON.Data;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

/// <summary>Pedidos en ruta con sus cargas (en tránsito) y unidades, para la pantalla de seguimiento.</summary>
public sealed record TrackingSnapshot(
    IReadOnlyList<DeliveryOrder> Orders,
    IReadOnlyList<Load> Loads,
    IReadOnlyList<Vehicle> Vehicles);

/// <summary>
/// Seguimiento de entregas. Reemplaza las tres consultas generales (pedidos, cargas, unidades) que la
/// pantalla hacía antes y que respondían 403 al chofer. Un chofer solo ve sus cargas (o las que no
/// tienen chofer asignado); los roles de planeación ven todas.
/// </summary>
[ApiController]
[Route("api/tracking")]
[Authorize(Roles = LoadsController.Planners + "," + AppRoles.Driver)]
public sealed class TrackingController(AppDbContext db, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Estatus que aparecen en seguimiento: solo pedidos EN RUTA (la unidad ya salió y la entrega
    /// sigue abierta). ClientValidated se incluye porque el chofer aún no confirma la entrega.
    /// Los pedidos entregados, parciales, devueltos o finalizados ya no se muestran.
    /// </summary>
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
