using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

/// <summary>
/// Arma una carga manual (unidad, chofer, pedidos en secuencia) con todas sus validaciones: fecha, almacenes, chofer,
/// disponibilidad y capacidad de la unidad, pedidos pendientes de ruteo y sin otra carga, consolidados juntos.
/// La usan la asignación manual de cargas y las rutas extraordinarias. La transacción la abre quien llama.
/// </summary>
public sealed class LoadAssignmentService(
    AppDbContext db,
    LoadLifecycleService loads,
    OrderTransitionService transitions,
    IBusinessClock clock)
{
    public async Task<Load> AssignAsync(
        AssignLoadRequest request, string userId, string routeKind, string historyNote, CancellationToken cancellationToken)
    {
        var duplicatedSequences = request.Orders.GroupBy(item => item.Sequence).Any(group => group.Count() > 1);
        var duplicatedOrders = request.Orders.GroupBy(item => item.OrderId).Any(group => group.Count() > 1);

        if (duplicatedOrders || duplicatedSequences)
        {
            throw new BadRequestException("Cada pedido y cada número de parada deben aparecer una sola vez.", "load.duplicated_stops");
        }

        // Día operativo en la zona de negocio, no en la del servidor.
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
        var consolidationOf = await ConsolidationService.OpenMembershipAsync(db, requestedIds, cancellationToken);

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
            RouteKind = routeKind,
            ReturnWarehouseId = returnWarehouse.Id,
            OriginWarehouseId = request.OriginWarehouseId,
            DriverUserId = string.IsNullOrWhiteSpace(request.DriverUserId) ? null : request.DriverUserId,
            // Los pedidos de un consolidado se dejan seguidos (una sola parada) y la secuencia se renumera.
            Orders = ConsolidationService.KeepTogether(request.Orders.OrderBy(item => item.Sequence).ToList(), item => item.OrderId, consolidationOf)
                .Select((item, index) => new LoadOrder
                {
                    OrderId = item.OrderId,
                    Sequence = index + 1,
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
                $"{historyNote} · carga #{load.Id} · {vehicle.Name} · retorno a {returnWarehouse.Name}", cancellationToken);
        }

        return load;
    }
}
