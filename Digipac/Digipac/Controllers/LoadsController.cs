using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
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
[Route("api/[controller]")]
[Authorize(Roles = LoadsController.Viewers)]
public sealed class LoadsController(
    AppDbContext db,
    INotificationService notifications,
    ICurrentUser currentUser) : ControllerBase
{
    internal const string Planners =
        AppRoles.OversightCsv + "," + AppRoles.Logistics + "," + AppRoles.Supervisor;

    internal const string Viewers = Planners + "," + AppRoles.Warehouse;

    internal const string Operators = AppRoles.IT + "," + AppRoles.Logistics + "," + AppRoles.Supervisor;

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

    [HttpGet("drivers")]
    public async Task<ActionResult<IReadOnlyList<object>>> GetDrivers(CancellationToken cancellationToken)
        => Ok(await db.AuthUsers.AsNoTracking()
            .Where(user => user.IsActive && user.Role == AppRoles.Driver)
            .OrderBy(user => user.Username)
            .Select(user => new { user.Id, user.Username })
            .ToListAsync(cancellationToken));

    [HttpGet("{id:int}/route")]
    [Authorize(Roles = Viewers + "," + AppRoles.Driver)]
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
            .Select(item => new WarehouseSummary(item.Id, item.Code, item.Name, item.Address, item.Type, item.Latitude, item.Longitude, item.FolioPrefix))
            .ToListAsync(cancellationToken);

        var returnDestination = warehouses.FirstOrDefault(item => item.Id == load.ReturnWarehouseId);
        var origin = warehouses.FirstOrDefault(item => item.Id == load.OriginWarehouseId) ?? returnDestination;

        var vehicle = await db.Vehicles.AsNoTracking()
            .Where(item => item.Id == load.VehicleId)
            .Select(item => new { item.Name, item.LicensePlate })
            .FirstOrDefaultAsync(cancellationToken);

        var consolidated = await ConsolidationService.FoliosForOrdersAsync(db, orderIds, cancellationToken);
        var stops = load.Orders
            .OrderBy(item => item.Sequence)
            .Where(item => orders.ContainsKey(item.OrderId))
            .Select(item =>
            {
                var order = orders[item.OrderId];
                return new LoadRouteStop(item.Sequence, order.Id, order.Customer, order.DeliveryAddress,
                    item.AssignedWeight, order.DeliveryLatitude, order.DeliveryLongitude, order.Status,
                    WorkflowDefinitions.StatusLabel(order.Status), order.ExternalFolio,
                    consolidated.TryGetValue(order.Id, out var group) ? group.Folio : null);
            })
            .ToList();

        return Ok(new LoadRouteResponse(load.Id, load.Status, load.RouteDate, load.VehicleId,
            vehicle?.Name ?? "Unidad", vehicle?.LicensePlate ?? string.Empty, load.DriverUserId,
            load.PlannedPolyline, origin, returnDestination, stops));
    }

    [HttpPost("assign")]
    [Authorize(Roles = Operators)]
    public async Task<ActionResult<Load>> Assign(
        [FromBody] AssignLoadRequest request, [FromServices] LoadAssignmentService assignment, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var load = await assignment.AssignAsync(request, userId, RouteKinds.Regular, "Asignación manual", cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        return CreatedAtAction(nameof(GetRoute), new { id = load.Id }, load);
    }

    [HttpPost("{id:int}/return")]
    [Authorize(Roles = Operators)]
    public async Task<ActionResult<Load>> ReturnVehicle(
        int id, [FromBody] ReturnVehicleRequest request, [FromServices] LoadReturnService returns, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Etapa 4: cierre previo (paradas, material no entregado) y validación GPS; override del supervisor con incidencia.
        var load = await returns.RegisterAsync(id, request, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        return Ok(load);
    }

    /// <summary>Cierre previo del retorno: qué falta y si la lectura GPS requiere autorización del supervisor. No guarda nada.</summary>
    [HttpPost("{id:int}/return/checklist")]
    [Authorize(Roles = Operators)]
    public async Task<ActionResult<ReturnChecklistResponse>> ReturnChecklist(
        int id, [FromBody] ReturnVehicleRequest request, [FromServices] LoadReturnService returns, CancellationToken cancellationToken) =>
        Ok(await returns.EvaluateAsync(id, request, cancellationToken));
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
    string StatusLabel,
    string? Folio = null,
    string? ConsolidationFolio = null);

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
