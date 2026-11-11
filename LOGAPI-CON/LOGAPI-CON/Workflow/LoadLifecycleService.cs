using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Workflow;

/// <summary>
/// Mantiene coherentes la carga y la unidad con el estatus de sus pedidos:
/// <list type="bullet">
/// <item>Planned → Loaded cuando todos sus pedidos están cargados.</item>
/// <item>→ InTransit cuando el primer pedido sale a ruta (despacho).</item>
/// <item>InTransit → Finished cuando todos los pedidos concluyen (entregado, parcial, devuelto…).
/// La unidad SIGUE bloqueada hasta que se registre su retorno.</item>
/// <item>Finished/InTransit → Returned al registrar la llegada a la sucursal/almacén de retorno.</item>
/// </list>
/// No guarda cambios: el llamador hace un único SaveChanges dentro de su transacción.
/// </summary>
public sealed class LoadLifecycleService(AppDbContext db, INotificationService notifications)
{
    /// <summary>Cargas que todavía retienen a sus pedidos y a la unidad.</summary>
    public static readonly LoadStatus[] ActiveStatuses =
        [LoadStatus.Planned, LoadStatus.ReadyToLoad, LoadStatus.Loaded, LoadStatus.InTransit, LoadStatus.Finished];

    /// <summary>Cargas que impiden asignar sus pedidos a otra carga.</summary>
    public static readonly LoadStatus[] BlockingStatuses =
        [LoadStatus.Planned, LoadStatus.ReadyToLoad, LoadStatus.Loaded, LoadStatus.InTransit];

    private static readonly LoadStatus[] NotDispatched =
        [LoadStatus.Planned, LoadStatus.ReadyToLoad, LoadStatus.Loaded];

    /// <summary>Estatus de pedido compatibles con permanecer en una carga que aún no sale.</summary>
    private static readonly OrderStatus[] PreDispatchOrderStatuses =
        [OrderStatus.Routed, OrderStatus.ReadyToLoad, OrderStatus.Loaded, OrderStatus.SupervisorValidated, OrderStatus.InTransit];

    private static readonly OrderStatus[] LoadedOrderStatuses =
        [OrderStatus.Loaded, OrderStatus.SupervisorValidated];

    /// <summary>Estatus con los que un pedido ya no requiere a la unidad en ruta.</summary>
    private static readonly OrderStatus[] ConcludedInRouteStatuses =
    [
        OrderStatus.ClientValidated, OrderStatus.Delivered, OrderStatus.Finished, OrderStatus.PartiallyDelivered,
        OrderStatus.Rescheduled, OrderStatus.Returned, OrderStatus.Cancelled, OrderStatus.PendingRouting
    ];

    /// <summary>Estatus de pedidos que siguen arriba de la unidad cuando ésta regresa.</summary>
    private static readonly OrderStatus[] StillOnBoardStatuses =
        [OrderStatus.Loaded, OrderStatus.SupervisorValidated, OrderStatus.InTransit];

    public Task<Load?> FindActiveLoadForOrderAsync(int orderId, CancellationToken cancellationToken) =>
        db.Loads
            .Include(load => load.Orders)
            .Where(load => ActiveStatuses.Contains(load.Status) && load.Orders.Any(item => item.OrderId == orderId))
            .OrderByDescending(load => load.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<int>> FindOrdersInBlockingLoadsAsync(IReadOnlyCollection<int> orderIds, CancellationToken cancellationToken) =>
        db.LoadOrders
            .Where(item => orderIds.Contains(item.OrderId) && BlockingStatuses.Contains(item.Load.Status))
            .Select(item => item.OrderId)
            .Distinct()
            .ToListAsync(cancellationToken);

    /// <summary>Aplica los efectos del cambio de estatus de un pedido sobre su carga y la unidad.</summary>
    public async Task OnOrderStatusChangedAsync(DeliveryOrder order, string userId, CancellationToken cancellationToken)
    {
        var load = await FindActiveLoadForOrderAsync(order.Id, cancellationToken);

        if (load is null)
        {
            return;
        }

        if (NotDispatched.Contains(load.Status))
        {
            if (!PreDispatchOrderStatuses.Contains(order.Status))
            {
                await DetachAsync(load, order, userId, cancellationToken);
                return;
            }

            if (order.Status == OrderStatus.InTransit)
            {
                load.Status = LoadStatus.InTransit;
                load.DispatchedAtUtc ??= DateTime.UtcNow;
                return;
            }

            var statuses = await GetOrderStatusesAsync(load, cancellationToken);

            if (statuses.Count > 0 && statuses.All(LoadedOrderStatuses.Contains))
            {
                load.Status = LoadStatus.Loaded;
            }

            return;
        }

        if (load.Status == LoadStatus.InTransit)
        {
            var statuses = await GetOrderStatusesAsync(load, cancellationToken);

            if (statuses.Count > 0 && statuses.All(ConcludedInRouteStatuses.Contains))
            {
                load.Status = LoadStatus.Finished;
                load.CompletedAtUtc = DateTime.UtcNow;
                await notifications.QueueLoadReturnNotificationAsync(load, userId, cancellationToken);
            }
        }
    }

    /// <summary>
    /// Registra la llegada de la unidad. El destino es el planeado al rutear; si llega a otro,
    /// se exige motivo. Los pedidos que siguen arriba se marcan como devueltos para que Logística
    /// los reprograme.
    /// </summary>
    public async Task<(Load Load, List<DeliveryOrder> ReturnedOrders)> RegisterReturnAsync(
        int loadId,
        ReturnVehicleRequest request,
        string userId,
        CancellationToken cancellationToken)
    {
        var load = await db.Loads.Include(item => item.Orders)
            .FirstOrDefaultAsync(item => item.Id == loadId, cancellationToken)
            ?? throw new NotFoundException("La carga no existe.", "load.not_found");

        if (load.Status == LoadStatus.Returned)
        {
            throw new ConflictException("El retorno de esta carga ya fue registrado.", "load.already_returned");
        }

        if (load.Status is not (LoadStatus.InTransit or LoadStatus.Finished))
        {
            throw new BusinessRuleException(
                "Solo se puede registrar el retorno de una carga que ya salió a ruta. " +
                "Si la unidad no salió, saca los pedidos de la ruta para liberar la carga.",
                "load.not_dispatched");
        }

        var targetWarehouseId = request.ReturnWarehouseId ?? load.ReturnWarehouseId
            ?? throw new BadRequestException(
                "Esta carga no tiene destino de retorno planeado; indica la sucursal o almacén de llegada.",
                "load.return_destination_required");

        var warehouse = await db.Warehouses.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == targetWarehouseId && item.IsActive, cancellationToken)
            ?? throw new BadRequestException("La sucursal o almacén de retorno no existe o está inactivo.", "warehouse.invalid");

        var deviates = load.ReturnWarehouseId.HasValue && load.ReturnWarehouseId != targetWarehouseId;
        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        if (deviates && (notes is null || notes.Length < 5))
        {
            throw new BadRequestException(
                "La unidad llegó a un destino distinto al planeado: explica el motivo (mínimo 5 caracteres).",
                "load.return_deviation_reason_required");
        }

        var vehicle = await db.Vehicles.FirstOrDefaultAsync(item => item.Id == load.VehicleId, cancellationToken)
            ?? throw new NotFoundException("El vehículo asociado a la carga no existe.", "vehicle.not_found");

        var now = DateTime.UtcNow;

        var orderIds = load.Orders.Select(item => item.OrderId).ToList();
        var onBoard = await db.DeliveryOrders
            .Where(order => orderIds.Contains(order.Id) && StillOnBoardStatuses.Contains(order.Status))
            .ToListAsync(cancellationToken);

        load.Status = LoadStatus.Returned;
        load.ActualReturnWarehouseId = warehouse.Id;
        load.ReturnLocation = notes ?? $"{warehouse.Name} · {warehouse.Address}";
        load.ReturnLatitude = request.ReturnLatitude ?? warehouse.Latitude;
        load.ReturnLongitude = request.ReturnLongitude ?? warehouse.Longitude;
        load.ReturnedAtUtc = now;
        load.ReturnedByUserId = userId;
        load.CompletedAtUtc ??= now;

        ReleaseVehicle(vehicle, load, userId, $"Retorno registrado en {warehouse.Name}" + (deviates ? $" (desvío: {notes})" : string.Empty));

        await notifications.CompleteOpenForEntityAsync(NotificationService.LoadEntity, load.Id, cancellationToken);

        return (load, onBoard);
    }

    private async Task DetachAsync(Load load, DeliveryOrder order, string userId, CancellationToken cancellationToken)
    {
        var assignment = load.Orders.First(item => item.OrderId == order.Id);
        load.Orders.Remove(assignment);
        db.LoadOrders.Remove(assignment);

        load.TotalWeight = load.Orders.Sum(item => item.AssignedWeight);

        if (load.Orders.Count > 0)
        {
            return;
        }

        load.Status = LoadStatus.Cancelled;
        load.CompletedAtUtc = DateTime.UtcNow;

        var vehicle = await db.Vehicles.FirstOrDefaultAsync(item => item.Id == load.VehicleId, cancellationToken);

        if (vehicle is not null && vehicle.CurrentLoadId == load.Id)
        {
            ReleaseVehicle(vehicle, load, userId, "Carga cancelada antes de salir: se retiraron todos sus pedidos.");
        }
    }

    private void ReleaseVehicle(Vehicle vehicle, Load load, string userId, string reason)
    {
        if (vehicle.CurrentLoadId is not null && vehicle.CurrentLoadId != load.Id)
        {
            // La unidad ya tiene otra carga; no se toca su disponibilidad.
            return;
        }

        db.VehicleHistories.Add(new VehicleHistory
        {
            VehicleId = vehicle.Id,
            PropertyName = nameof(Vehicle.IsAvailable),
            OldValue = vehicle.IsAvailable.ToString(),
            NewValue = bool.TrueString,
            ChangeByUser = userId,
            ChangedAt = DateTime.UtcNow,
            Reason = reason.Length <= 500 ? reason : reason[..500]
        });

        // Compatibilidad: el candado anterior también apagaba IsActive. Hoy no se permite dar de baja
        // una unidad con carga activa (VehiclesController), así que IsActive = false junto con
        // CurrentLoadId = esta carga solo puede venir de ese candado: se restaura el alta.
        // Una baja administrativa real (sin carga) NO se toca.
        if (!vehicle.IsActive && vehicle.CurrentLoadId == load.Id)
        {
            vehicle.IsActive = true;
        }

        // IsActive (alta/baja administrativa) es independiente del candado operativo.
        vehicle.IsAvailable = true;
        vehicle.CurrentLoadId = null;
        vehicle.AvailabilityReason = null;
        vehicle.UnavailableSinceUtc = null;
    }

    private async Task<List<OrderStatus>> GetOrderStatusesAsync(Load load, CancellationToken cancellationToken)
    {
        var ids = load.Orders.Select(item => item.OrderId).ToList();

        // Consulta con tracking: el pedido que se está modificando devuelve su valor en memoria.
        var orders = await db.DeliveryOrders.Where(order => ids.Contains(order.Id)).ToListAsync(cancellationToken);
        return orders.Select(order => order.Status).ToList();
    }

    /// <summary>Bloquea la unidad para una carga nueva y deja rastro en su historial.</summary>
    public void LockVehicle(Vehicle vehicle, Load load, string userId)
    {
        if (!vehicle.IsActive)
        {
            throw new ConflictException(
                $"La unidad {vehicle.Name} está dada de baja; reactívala antes de asignarle una carga.",
                "vehicle.inactive");
        }

        db.VehicleHistories.Add(new VehicleHistory
        {
            VehicleId = vehicle.Id,
            PropertyName = nameof(Vehicle.IsAvailable),
            OldValue = vehicle.IsAvailable.ToString(),
            NewValue = bool.FalseString,
            ChangeByUser = userId,
            ChangedAt = DateTime.UtcNow,
            Reason = $"Unidad asignada a la carga del {load.RouteDate:yyyy-MM-dd}."
        });

        // Solo el candado operativo; IsActive no se toca.
        vehicle.IsAvailable = false;
        vehicle.CurrentLoadId = load.Id;
        vehicle.AvailabilityReason = $"En ruta para la carga del {load.RouteDate:yyyy-MM-dd}";
        vehicle.UnavailableSinceUtc = DateTime.UtcNow;
    }
}
