using Digipac.Errors;
using System.Security.Claims;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Models;
using Digipac.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Policy = AppPolicies.InventoryRead)]
public sealed class InventoryController : ControllerBase
{
    private readonly AppDbContext _db;
    public InventoryController(AppDbContext db) => _db = db;

    private bool HidesCosts => RoleDataVisibility.HidesInventoryCosts(User.FindFirstValue(ClaimTypes.Role));

    [HttpGet("stocks")]
    public async Task<ActionResult<IReadOnlyList<WarehouseStockResponse>>> GetStocks([FromQuery] int? warehouseId, [FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        warehouseId = (await scope.GetAsync(cancellationToken)).IsGlobal ? warehouseId : await scope.ResolveWarehouseAsync(null, cancellationToken);
        var query = _db.WarehouseStocks.AsNoTracking().Include(x => x.Material).AsQueryable();
        if (warehouseId.HasValue) query = query.Where(x => x.WarehouseId == warehouseId.Value);
        var result = await query.OrderBy(x => x.Material!.Description)
            .Select(x => new WarehouseStockResponse(x.Id, x.WarehouseId, x.MaterialId, x.Material!.Description, x.Material.UnitOfMeasure, x.QuantityOnHand, x.QuantityReserved, x.QuantityOnHand - x.QuantityReserved, x.AverageUnitCost, x.UpdatedAtUtc, x.QuantityInTransit))
            .ToListAsync(cancellationToken);
        return Ok(HidesCosts ? result.Select(item => item with { AverageUnitCost = 0m }).ToList() : result);
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<InventoryDashboardResponse>> GetDashboard([FromQuery] int? warehouseId, CancellationToken cancellationToken)
    {
        var materials = await _db.Materials.AsNoTracking()
            .Where(x => x.IsActive && x.IsInventoryTracked && !x.IsObsolete)
            .OrderBy(x => x.Description)
            .ToListAsync(cancellationToken);

        var stocksQuery = _db.WarehouseStocks.AsNoTracking().AsQueryable();
        if (warehouseId.HasValue) stocksQuery = stocksQuery.Where(x => x.WarehouseId == warehouseId.Value);
        var stocks = await stocksQuery.ToListAsync(cancellationToken);

        var stockByMaterial = stocks.GroupBy(x => x.MaterialId).ToDictionary(
            group => group.Key,
            group => new
            {
                QuantityOnHand = group.Sum(x => x.QuantityOnHand),
                QuantityReserved = group.Sum(x => x.QuantityReserved),
                AverageUnitCost = group.Sum(x => x.QuantityOnHand) == 0
                    ? group.Select(x => x.AverageUnitCost).DefaultIfEmpty().Average()
                    : group.Sum(x => x.QuantityOnHand * x.AverageUnitCost) / group.Sum(x => x.QuantityOnHand)
            });

        var dashboardMaterials = materials.Select(material =>
        {
            var stock = stockByMaterial.GetValueOrDefault(material.Id);
            var onHand = stock?.QuantityOnHand ?? 0m;
            var reserved = stock?.QuantityReserved ?? 0m;
            var available = onHand - reserved;
            var hasThresholds = material.MinimumStock > 0 || material.ReorderPoint > 0 || material.MaximumStock > 0;
            var status = !hasThresholds
                ? "Healthy"
                : available <= material.MinimumStock
                    ? "BelowMinimum"
                    : available <= material.ReorderPoint
                        ? "NearMinimum"
                        : material.MaximumStock > 0 && available > material.MaximumStock
                            ? "AboveMaximum"
                            : "Healthy";
            var averageCost = HidesCosts ? 0m : stock?.AverageUnitCost ?? material.UnitCost;

            return new InventoryDashboardMaterialResponse(
                material.Id,
                material.SourceKey,
                material.Description,
                material.UnitOfMeasure,
                available,
                onHand,
                reserved,
                material.MinimumStock,
                material.ReorderPoint,
                material.MaximumStock,
                averageCost,
                available * averageCost,
                status);
        }).ToList();

        return Ok(new InventoryDashboardResponse(
            dashboardMaterials,
            dashboardMaterials.Count,
            dashboardMaterials.Count(x => x.Status == "BelowMinimum"),
            dashboardMaterials.Count(x => x.Status == "NearMinimum"),
            dashboardMaterials.Count(x => x.Status == "AboveMaximum"),
            dashboardMaterials.Sum(x => x.InventoryValue)));
    }

    [HttpGet("kardex/{materialId:int}")]
    public async Task<ActionResult<IReadOnlyList<InventoryMovement>>> GetKardex(int materialId, CancellationToken cancellationToken)
        => HidesCosts
            ? throw new ForbiddenException("El kárdex (movimientos valuados) no está disponible para tu rol.", "inventory.kardex_forbidden")
            : Ok(await _db.InventoryMovements.AsNoTracking().Where(x => x.MaterialId == materialId).OrderByDescending(x => x.CreatedAtUtc).Take(500).ToListAsync(cancellationToken));

    /// <summary>
    /// Trazabilidad para auditoría: todos los movimientos de kárdex de un documento (MER-VENTA-000123, MER-TR-000045,
    /// MER-OC-000010…) o un movimiento puntual por su folio propio (MER-MOV-000981). Limitado a las sucursales del usuario.
    /// </summary>
    [HttpGet("trace")]
    public async Task<ActionResult<IReadOnlyList<InventoryMovement>>> Trace([FromQuery] string folio, [FromServices] IUserScope scope, CancellationToken cancellationToken)
    {
        if (HidesCosts) throw new ForbiddenException("El kárdex (movimientos valuados) no está disponible para tu rol.", "inventory.kardex_forbidden");

        var clean = (folio ?? string.Empty).Trim().ToUpperInvariant();
        if (clean.Length is < 3 or > 100) throw new BadRequestException("Indica un folio válido.", "inventory.trace_folio_required");

        var query = _db.InventoryMovements.AsNoTracking();
        var movement = System.Text.RegularExpressions.Regex.Match(clean, @"^(?:([A-Z][A-Z0-9]{1,4})-)?MOV-0*(\d{1,18})$");
        query = movement.Success && long.TryParse(movement.Groups[2].Value, out var movementId)
            ? query.Where(x => x.Id == movementId)
            : query.Where(x => x.DocumentFolio == clean || x.DocumentFolio!.StartsWith(clean + "-"));

        var current = await scope.RequireAsync(cancellationToken);
        var rows = await query.OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).Take(1000).ToListAsync(cancellationToken);
        return Ok(rows.Where(x => current.Allows(x.WarehouseId)).ToList());
    }

    [HttpPost("adjustments")]
    [Authorize(Policy = AppPolicies.InventoryWrite)]
    public async Task<ActionResult<WarehouseStockResponse>> Adjust([FromBody] InventoryAdjustmentRequest request, CancellationToken cancellationToken)
    {
        if (request.MovementType is not (InventoryMovementType.AdjustmentIncrease or InventoryMovementType.AdjustmentDecrease))
            throw new BadRequestException("Solo se permiten ajustes de aumento o disminución.", "inventory.invalid_adjustment_type");
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(userId)) throw new UnauthorizedAppException("No se pudo identificar al usuario autenticado.");
        var warehouseExists = await _db.Warehouses.AnyAsync(x => x.Id == request.WarehouseId && x.IsActive, cancellationToken);
        var material = await _db.Materials.FirstOrDefaultAsync(x => x.Id == request.MaterialId && x.IsActive && x.IsInventoryTracked, cancellationToken);
        if (!warehouseExists || material is null) throw new NotFoundException("Almacén o material no válido para inventario.", "inventory.invalid_target");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var stock = await _db.WarehouseStocks.FirstOrDefaultAsync(x => x.WarehouseId == request.WarehouseId && x.MaterialId == request.MaterialId, cancellationToken);
        if (stock is null)
        {
            stock = new WarehouseStock { WarehouseId = request.WarehouseId, MaterialId = request.MaterialId };
            _db.WarehouseStocks.Add(stock);
        }
        var previous = stock.QuantityOnHand;
        var signedQuantity = request.MovementType == InventoryMovementType.AdjustmentIncrease ? request.Quantity : -request.Quantity;
        if (stock.QuantityOnHand + signedQuantity < stock.QuantityReserved) throw new ConflictException("El ajuste dejaría la existencia por debajo de la cantidad reservada.", "inventory.below_reserved");
        // Costo promedio ponderado: solo las entradas lo modifican; las salidas se valúan al promedio vigente.
        if (signedQuantity > 0)
        {
            var newOnHand = stock.QuantityOnHand + signedQuantity;
            stock.AverageUnitCost = newOnHand <= 0
                ? request.UnitCost
                : Math.Round(((Math.Max(stock.QuantityOnHand, 0m) * stock.AverageUnitCost) + (signedQuantity * request.UnitCost)) / newOnHand, 4);
        }

        var movementCost = signedQuantity > 0 ? request.UnitCost : stock.AverageUnitCost;
        stock.QuantityOnHand += signedQuantity;
        stock.UpdatedAtUtc = DateTime.UtcNow;
        _db.InventoryMovements.Add(new InventoryMovement { WarehouseId = request.WarehouseId, MaterialId = request.MaterialId, MovementType = request.MovementType, Quantity = signedQuantity, UnitCost = movementCost, PreviousBalance = previous, NewBalance = stock.QuantityOnHand, UserId = userId, Notes = request.Notes?.Trim() });
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new WarehouseStockResponse(stock.Id, stock.WarehouseId, stock.MaterialId, material.Description, material.UnitOfMeasure, stock.QuantityOnHand, stock.QuantityReserved, stock.AvailableQuantity, stock.AverageUnitCost, stock.UpdatedAtUtc, stock.QuantityInTransit));
    }
}
