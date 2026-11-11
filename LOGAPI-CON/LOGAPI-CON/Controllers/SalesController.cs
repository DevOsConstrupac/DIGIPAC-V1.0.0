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
    public async Task<ActionResult<SalesAvailabilityResponse>> Availability([FromBody] CheckSalesAvailabilityRequest request, [FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        // Un vendedor consulta y vende solo desde su sucursal; Administración, Dirección e IT, desde cualquiera.
        await scope.ResolveWarehouseAsync(request.WarehouseId, cancellationToken);
        var material = await _db.Materials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.MaterialId && x.IsActive && x.IsInventoryTracked, cancellationToken);
        if (material is null) throw new NotFoundException("El material no existe o no controla inventario.", "material.not_found");
        if (material.IsObsolete) throw new BusinessRuleException("El material está obsoleto y ya no se vende.", "material.obsolete");

        var local = await _db.WarehouseStocks.AsNoTracking().Where(x => x.MaterialId == request.MaterialId && x.WarehouseId == request.WarehouseId).Select(x => x.QuantityOnHand - x.QuantityReserved).FirstOrDefaultAsync(cancellationToken);
        var transferStocks = await _db.WarehouseStocks.AsNoTracking().Where(x => x.MaterialId == request.MaterialId && x.WarehouseId != request.WarehouseId).Select(x => new { x.QuantityOnHand, x.QuantityReserved }).ToListAsync(cancellationToken);
        var transfer = transferStocks.Sum(x => Math.Max(0m, x.QuantityOnHand - x.QuantityReserved));
        return Ok(BuildAvailability(material, request.Quantity, local, transfer));
    }

    /// <summary>
    /// Venta multi-producto: celular obligatorio, partidas con su forma de surtido y forma de pago
    /// (efectivo con validación de caja, tarjeta con autorización o crédito con saldo pendiente).
    /// </summary>
    [HttpPost("orders")]
    public async Task<ActionResult<SalesOrderResponse>> Create(
        [FromBody] CreateSalesOrderRequest request, [FromServices] SalesOrderService sales, [FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        await scope.ResolveWarehouseAsync(request.WarehouseId, cancellationToken);
        var created = await sales.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetSale), new { id = created.Id }, created);
    }

    /// <summary>Detalle de la venta: partidas, abonos y saldo.</summary>
    [HttpGet("orders/{id:int}")]
    public async Task<ActionResult<SalesOrderResponse>> GetSale(int id, [FromServices] SalesOrderService sales, CancellationToken cancellationToken)
        => Ok(await sales.GetAsync(id, cancellationToken));

    /// <summary>Abono a una venta a crédito o con pagos parciales (hasta liquidar el saldo).</summary>
    [HttpPost("orders/{id:int}/payments")]
    public async Task<ActionResult<SalesOrderResponse>> RegisterPayment(
        int id, [FromBody] RegisterSalesPaymentRequest request, [FromServices] SalesOrderService sales, CancellationToken cancellationToken)
        => Ok(await sales.RegisterPaymentAsync(id, request, cancellationToken));

    // ------------------------------------------------------------------ Analítica (BI)

    /// <summary>Materiales más vendidos por volumen y por monto (fechas = días de negocio, por defecto últimos 30).</summary>
    [HttpGet("analytics/top-materials")]
    public async Task<ActionResult<TopMaterialsResponse>> TopMaterials(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromServices] SalesAnalyticsService analytics, CancellationToken cancellationToken, [FromQuery] int take = 10)
        => Ok(await analytics.TopMaterialsAsync(from, to, take, warehouseId, cancellationToken));

    /// <summary>Ventas por día de la semana × hora (zona de negocio) para el mapa de calor.</summary>
    [HttpGet("analytics/heatmap")]
    public async Task<ActionResult<SalesHeatmapResponse>> Heatmap(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromServices] SalesAnalyticsService analytics, CancellationToken cancellationToken)
        => Ok(await analytics.HeatmapAsync(from, to, warehouseId, cancellationToken));

    /// <summary>Comparativo por sucursal y materiales con poca cobertura (candidatos a traspaso).</summary>
    [HttpGet("analytics/warehouses")]
    public async Task<ActionResult<WarehouseComparisonResponse>> Warehouses(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromServices] SalesAnalyticsService analytics, CancellationToken cancellationToken, [FromQuery] int coverageDays = 7)
        => Ok(await analytics.WarehouseComparisonAsync(from, to, coverageDays, cancellationToken));

    private static SalesAvailabilityResponse BuildAvailability(Material material, decimal requested, decimal local, decimal transfer)
        => new(material.Id, material.Description, requested, local, transfer, local >= requested, transfer >= requested, material.IsPurchasable, local >= requested ? "Disponible para reservar." : transfer >= requested ? "No hay existencia local; existe disponibilidad para traspaso." : material.IsPurchasable ? "No hay existencia suficiente; puede generar compra directa." : "No existe disponibilidad suficiente.");
}
