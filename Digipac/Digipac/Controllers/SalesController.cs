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
[Route("api/sales")]
[Authorize(Policy = AppPolicies.SalesModule)]
public sealed class SalesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly OrderTransitionService _transitions;
    private readonly INotificationService _notifications;
    private readonly ICurrentUser _currentUser;
    private readonly SalesReservationService _reservations;

    public SalesController(
        AppDbContext db,
        OrderTransitionService transitions,
        INotificationService notifications,
        ICurrentUser currentUser,
        SalesReservationService reservations)
    {
        _db = db;
        _transitions = transitions;
        _notifications = notifications;
        _currentUser = currentUser;
        _reservations = reservations;
    }

    [HttpPost("availability")]
    [AllowReadOnlyRoles("Consulta de disponibilidad: viaja por POST pero no modifica nada.")]
    public async Task<ActionResult<SalesAvailabilityResponse>> Availability([FromBody] CheckSalesAvailabilityRequest request, [FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        await scope.ResolveWarehouseAsync(request.WarehouseId, cancellationToken);
        var material = await _db.Materials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.MaterialId && x.IsActive && x.IsInventoryTracked, cancellationToken);
        if (material is null) throw new NotFoundException("El material no existe o no controla inventario.", "material.not_found");
        if (material.IsObsolete) throw new BusinessRuleException("El material está obsoleto y ya no se vende.", "material.obsolete");

        var local = await _db.WarehouseStocks.AsNoTracking().Where(x => x.MaterialId == request.MaterialId && x.WarehouseId == request.WarehouseId).Select(x => x.QuantityOnHand - x.QuantityReserved).FirstOrDefaultAsync(cancellationToken);
        var transferStocks = await _db.WarehouseStocks.AsNoTracking().Where(x => x.MaterialId == request.MaterialId && x.WarehouseId != request.WarehouseId).Select(x => new { x.QuantityOnHand, x.QuantityReserved }).ToListAsync(cancellationToken);
        var transfer = transferStocks.Sum(x => Math.Max(0m, x.QuantityOnHand - x.QuantityReserved));
        return Ok(BuildAvailability(material, request.Quantity, local, transfer));
    }

    [HttpPost("orders")]
    public async Task<ActionResult<SalesOrderResponse>> Create(
        [FromBody] CreateSalesOrderRequest request, [FromServices] SalesOrderService sales, [FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        await scope.ResolveWarehouseAsync(request.WarehouseId, cancellationToken);
        var created = await sales.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetSale), new { id = created.Id }, created);
    }

    [HttpGet("orders/{id:int}")]
    public async Task<ActionResult<SalesOrderResponse>> GetSale(
        int id, [FromServices] SalesOrderService sales, [FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        var sale = await sales.GetAsync(id, cancellationToken);
        await EnsureOwnWarehouseAsync(scope, sale.WarehouseId, cancellationToken);
        return Ok(sale);
    }

    /// <summary>Un vendedor solo cobra ventas de su sucursal: el abono genera corte de caja, póliza y REP fiscal.</summary>
    [HttpPost("orders/{id:int}/payments")]
    public async Task<ActionResult<SalesOrderResponse>> RegisterPayment(
        int id, [FromBody] RegisterSalesPaymentRequest request, [FromServices] SalesOrderService sales, [FromServices] IUserScope scope,
        CancellationToken cancellationToken)
    {
        var warehouseId = await _db.DeliveryOrders.AsNoTracking().Where(item => item.Id == id).Select(item => item.SalesWarehouseId).FirstOrDefaultAsync(cancellationToken);
        await EnsureOwnWarehouseAsync(scope, warehouseId, cancellationToken);
        return Ok(await sales.RegisterPaymentAsync(id, request, cancellationToken));
    }

    private static async Task EnsureOwnWarehouseAsync(IUserScope scope, int? warehouseId, CancellationToken cancellationToken)
    {
        if (!(await scope.RequireAsync(cancellationToken)).Allows(warehouseId))
        {
            throw new ForbiddenException("La venta pertenece a otra sucursal.", "scope.foreign_warehouse");
        }
    }

    // ---- Analítica

    [HttpGet("analytics/top-materials")]
    public async Task<ActionResult<TopMaterialsResponse>> TopMaterials(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromServices] SalesAnalyticsService analytics, [FromServices] IUserScope scope, CancellationToken cancellationToken, [FromQuery] int take = 10)
        => Ok(await analytics.TopMaterialsAsync(from, to, take, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    [HttpGet("analytics/heatmap")]
    public async Task<ActionResult<SalesHeatmapResponse>> Heatmap(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromServices] SalesAnalyticsService analytics, [FromServices] IUserScope scope, CancellationToken cancellationToken)
        => Ok(await analytics.HeatmapAsync(from, to, await scope.ResolveWarehouseAsync(warehouseId, cancellationToken), cancellationToken));

    [HttpGet("analytics/warehouses")]
    public async Task<ActionResult<WarehouseComparisonResponse>> Warehouses(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromServices] SalesAnalyticsService analytics, [FromServices] IUserScope scope, CancellationToken cancellationToken, [FromQuery] int coverageDays = 7)
    {
        var result = await analytics.WarehouseComparisonAsync(from, to, coverageDays, cancellationToken);
        var current = await scope.RequireAsync(cancellationToken);
        if (current.IsGlobal) return Ok(result);
        // Fuera de los roles globales el comparativo solo muestra la sucursal propia.
        var own = result.Warehouses.Where(item => current.Allows(item.WarehouseId)).ToList();
        return Ok(result with { Warehouses = own, TotalAmount = own.Sum(item => item.Amount) });
    }

    private static SalesAvailabilityResponse BuildAvailability(Material material, decimal requested, decimal local, decimal transfer)
        => new(material.Id, material.Description, requested, local, transfer, local >= requested, transfer >= requested, material.IsPurchasable, local >= requested ? "Disponible para reservar." : transfer >= requested ? "No hay existencia local; existe disponibilidad para traspaso." : material.IsPurchasable ? "No hay existencia suficiente; puede generar compra directa." : "No existe disponibilidad suficiente.");
}
