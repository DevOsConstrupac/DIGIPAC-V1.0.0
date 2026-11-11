using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using LOGAPI_CON.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = LoadsController.Planners)]
public sealed class LoadsController(
    AppDbContext db,
    LoadLifecycleService loads,
    OrderTransitionService transitions,
    INotificationService notifications,
    ICurrentUser currentUser,
    IBusinessClock clock) : ControllerBase
{
    internal const string Planners =
        AppRoles.IT + "," + AppRoles.Owner + "," + AppRoles.Administrator + "," + AppRoles.Logistics + "," + AppRoles.Supervisor;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Load>>> GetAll([FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        var warehouse = await scope.RequireAsync(cancellationToken);
        var warehouseId = warehouse.WarehouseId;
        var result = await db.Loads
            .AsNoTracking()
            .Where(load => warehouse.IsGlobal || load.OriginWarehouseId == null || load.OriginWarehouseId == warehouseId)
            .Include(load => load.Orders)
            .OrderByDescending(load => load.RouteDate)
            .ThenByDescending(load => load.Id)
            .Take(500)
            .ToListAsync(cancellationToken);

        return Ok(result);
    }

    /// <summary>Choferes activos para asignar como responsables de una carga.</summary>
    [HttpGet("drivers")]
    public async Task<ActionResult<IReadOnlyList<object>>> GetDrivers(CancellationToken cancellationToken)
        => Ok(await db.AuthUsers.AsNoTracking()
            .Where(user => user.IsActive && user.Role == AppRoles.Driver)
            .OrderBy(user => user.Username)
            .Select(user => new { user.Id, user.Username })
            .ToListAsync(cancellationToken));

    /// <summary>
    /// Ruta de una carga para el mapa del chofer: salida, paradas en orden y destino de retorno.
    /// </summary>
    [HttpGet("{id:int}/route")]
    [Authorize(Roles = Planners + "," + AppRoles.Driver)]
    public async Task<ActionResult<LoadRouteResponse>> GetRoute(int id, CancellationToken cancellationToken)
    {
        var load = await db.Loads.AsNoTracking().Include(item => item.Orders)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new NotFoundException("La carga no existe.", "load.not_found");

        if (currentUser.IsInRole(AppRoles.Driver) && load.DriverUserId is not null && load.DriverUserId != currentUser.Id)
        {
            throw new ForbiddenException("Esta carga está asignada a otro chofer.", "load.not_your_load");
        }

        var orderIds = load.Orders.Select(item => item.OrderId).ToList();
        var orders = await db.DeliveryOrders.AsNoTracking()
            .Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, cancellationToken);

        var warehouseIds = new[] { load.OriginWarehouseId, load.ReturnWarehouseId }
            .Where(value => value.HasValue).Select(value => value!.Value).ToList();

        var warehouses = await db.Warehouses.AsNoTracking()
            .Where(item => warehouseIds.Contains(item.Id))
            .Select(item => new WarehouseSummary(item.Id, item.Code, item.Name, item.Address, item.Type, item.Latitude, item.Longitude))
            .ToListAsync(cancellationToken);

        var returnDestination = warehouses.FirstOrDefault(item => item.Id == load.ReturnWarehouseId);
        var origin = warehouses.FirstOrDefault(item => item.Id == load.OriginWarehouseId) ?? returnDestination;

        var vehicle = await db.Vehicles.AsNoTracking()
            .Where(item => item.Id == load.VehicleId)
            .Select(item => new { item.Name, item.LicensePlate })
            .FirstOrDefaultAsync(cancellationToken);

        var stops = load.Orders
            .OrderBy(item => item.Sequence)
            .Where(item => orders.ContainsKey(item.OrderId))
            .Select(item =>
            {
                var order = orders[item.OrderId];
                return new LoadRouteStop(item.Sequence, order.Id, order.Customer, order.DeliveryAddress,
                    item.AssignedWeight, order.DeliveryLatitude, order.DeliveryLongitude, order.Status,
                    WorkflowDefinitions.StatusLabel(order.Status));
            })
            .ToList();

        return Ok(new LoadRouteResponse(load.Id, load.Status, load.RouteDate, load.VehicleId,
            vehicle?.Name ?? "Unidad", vehicle?.LicensePlate ?? string.Empty, load.DriverUserId,
            load.PlannedPolyline, origin, returnDestination, stops));
    }

    [HttpPost("assign")]
    public async Task<ActionResult<Load>> Assign([FromBody] AssignLoadRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        var duplicatedSequences = request.Orders.GroupBy(item => item.Sequence).Any(group => group.Count() > 1);
        var duplicatedOrders = request.Orders.GroupBy(item => item.OrderId).Any(group => group.Count() > 1);

        if (duplicatedOrders || duplicatedSequences)
        {
            throw new BadRequestException("Cada pedido y cada número de parada deben aparecer una sola vez.", "load.duplicated_stops");
        }

        // Día operativo en la zona de negocio (America/Merida), no en la del servidor.
        var routeDate = clock.ToBusinessDate(request.RouteDate);

        if (routeDate < clock.Today)
        {
            throw new BadRequestException("La fecha de ruta no puede estar en el pasado.", "load.route_date_in_past");
        }

        var returnWarehouse = await db.Warehouses.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == request.ReturnWarehouseId && item.IsActive, cancellationToken)
            ?? throw new BadRequestException("Selecciona una sucursal o almacén de retorno válido y activo.", "warehouse.invalid");

        if (request.OriginWarehouseId is { } originId &&
            !await db.Warehouses.AnyAsync(item => item.Id == originId && item.IsActive, cancellationToken))
        {
            throw new BadRequestException("La sucursal o almacén de salida no existe o está inactivo.", "warehouse.invalid");
        }

        if (!string.IsNullOrWhiteSpace(request.DriverUserId) &&
            !await db.AuthUsers.AnyAsync(user => user.Id == request.DriverUserId && user.IsActive && user.Role == AppRoles.Driver, cancellationToken))
        {
            throw new BadRequestException("El chofer seleccionado no existe, está inactivo o no tiene rol de chofer.", "load.invalid_driver");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var vehicle = await db.Vehicles.FirstOrDefaultAsync(item => item.Id == request.VehicleId, cancellationToken)
            ?? throw new NotFoundException("El vehículo no existe.", "vehicle.not_found");

        if (!vehicle.IsActive)
        {
            throw new ConflictException("La unidad está dada de baja; reactívala antes de asignarle una carga.", "vehicle.inactive");
        }

        if (!vehicle.IsAvailable || vehicle.CurrentLoadId is not null)
        {
            throw new ConflictException("El vehículo no está disponible: tiene otra carga activa o fue bloqueado.", "vehicle.not_available");
        }

        var requestedIds = request.Orders.Select(item => item.OrderId).ToList();
        var orders = await db.DeliveryOrders.Where(order => requestedIds.Contains(order.Id)).ToListAsync(cancellationToken);

        if (orders.Count != requestedIds.Count)
        {
            throw new NotFoundException("Uno o más pedidos no existen.", "order.not_found");
        }

        if (orders.Any(order => order.Status != OrderStatus.PendingRouting))
        {
            throw new ConflictException("Solo puedes asignar pedidos que estén pendientes de ruteo.", "load.invalid_order_status");
        }

        var alreadyAssigned = await loads.FindOrdersInBlockingLoadsAsync(requestedIds, cancellationToken);

        if (alreadyAssigned.Count > 0)
        {
            throw new ConflictException(
                $"Los pedidos {string.Join(", ", alreadyAssigned.Select(id => $"#{id}"))} ya están en una carga activa.",
                "load.order_already_assigned");
        }

        var delivered = await db.PartialDeliveries
            .Where(item => requestedIds.Contains(item.OrderId))
            .GroupBy(item => item.OrderId)
            .Select(group => new { OrderId = group.Key, Weight = group.Sum(item => item.DeliveredWeight) })
            .ToDictionaryAsync(item => item.OrderId, item => item.Weight, cancellationToken);

        var remaining = orders.ToDictionary(order => order.Id, order => order.Weight - delivered.GetValueOrDefault(order.Id));

        if (remaining.Any(item => item.Value <= 0))
        {
            throw new BusinessRuleException("Uno de los pedidos no tiene peso pendiente por entregar.", "load.no_pending_weight");
        }

        var totalWeight = remaining.Values.Sum();

        if (totalWeight > vehicle.Capacity)
        {
            throw new BusinessRuleException(
                $"El peso total ({totalWeight:0.##} kg) supera la capacidad del vehículo ({vehicle.Capacity:0.##} kg).",
                "load.over_capacity");
        }

        var load = new Load
        {
            VehicleId = vehicle.Id,
            RouteDate = routeDate,
            TotalWeight = totalWeight,
            CreatedByUserId = userId,
            Status = LoadStatus.Planned,
            RouteMode = "Manual",
            ReturnWarehouseId = returnWarehouse.Id,
            OriginWarehouseId = request.OriginWarehouseId,
            DriverUserId = string.IsNullOrWhiteSpace(request.DriverUserId) ? null : request.DriverUserId,
            Orders = request.Orders
                .OrderBy(item => item.Sequence)
                .Select(item => new LoadOrder
                {
                    OrderId = item.OrderId,
                    Sequence = item.Sequence,
                    AssignedWeight = remaining[item.OrderId]
                })
                .ToList()
        };

        db.Loads.Add(load);
        await db.SaveChangesAsync(cancellationToken);

        loads.LockVehicle(vehicle, load, userId);

        foreach (var order in orders)
        {
            order.ScheduledDate = routeDate;
            await transitions.ApplyAsync(order, OrderStatus.Routed, userId,
                $"Asignación manual · carga #{load.Id} · {vehicle.Name} · retorno a {returnWarehouse.Name}", cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        return CreatedAtAction(nameof(GetRoute), new { id = load.Id }, load);
    }

    /// <summary>
    /// Registra la llegada de la unidad a la sucursal/almacén de retorno y la libera.
    /// </summary>
    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<Load>> ReturnVehicle(int id, [FromBody] ReturnVehicleRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var (load, onBoard) = await loads.RegisterReturnAsync(id, request, userId, cancellationToken);

        foreach (var order in onBoard)
        {
            await transitions.ApplyAsync(order, OrderStatus.Returned, userId,
                "La unidad regresó sin completar la entrega; el pedido vuelve a Logística para reprogramarse.", cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        return Ok(load);
    }
}

public sealed record LoadRouteStop(
    int Sequence,
    int OrderId,
    string Customer,
    string DeliveryAddress,
    decimal Weight,
    decimal? Latitude,
    decimal? Longitude,
    OrderStatus Status,
    string StatusLabel);

public sealed record LoadRouteResponse(
    int LoadId,
    LoadStatus Status,
    DateTime RouteDate,
    int VehicleId,
    string VehicleName,
    string LicensePlate,
    string? DriverUserId,
    string? Polyline,
    WarehouseSummary? Origin,
    WarehouseSummary? ReturnDestination,
    IReadOnlyList<LoadRouteStop> Stops);
