using LOGAPI_CON.Errors;
using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

[ApiController]
[Route("api/materials")]
[Authorize(Policy = AppPolicies.MaterialCatalogRead)]
public sealed class MaterialsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly MaterialLifecycleService _lifecycle;

    public MaterialsController(AppDbContext db, MaterialLifecycleService lifecycle)
    {
        _db = db;
        _lifecycle = lifecycle;
    }

    /// <param name="status">
    /// <c>Current</c> (por defecto: sin obsoletos, es lo que ve Ventas), <c>Obsolete</c> o <c>All</c> (administración de catálogo).
    /// </param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Material>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool? purchasable,
        [FromQuery] bool? active,
        [FromQuery] MaterialCatalogStatus status,
        CancellationToken cancellationToken)
    {
        var query = MaterialLifecycleService.Filter(_db.Materials.AsNoTracking(), status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Description.Contains(term) || x.SourceKey.Contains(term) || (x.PartNumber != null && x.PartNumber.Contains(term)));
        }
        if (purchasable.HasValue) query = query.Where(x => x.IsPurchasable == purchasable.Value);
        if (active.HasValue) query = query.Where(x => x.IsActive == active.Value);
        return Ok(await query.OrderBy(x => x.Group).ThenBy(x => x.Description).ToListAsync(cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.InventoryWrite)]
    public async Task<ActionResult<Material>> Create([FromBody] CreateMaterialRequest request, CancellationToken cancellationToken)
    {
        var sourceKey = request.SourceKey.Trim();
        if (await _db.Materials.AnyAsync(x => x.SourceKey == sourceKey, cancellationToken))
            throw new ConflictException("Ya existe un material con esa clave de origen.", "material.duplicate_source_key");

        var material = new Material
        {
            SourceKey = sourceKey,
            PartNumber = request.PartNumber?.Trim() ?? string.Empty,
            Barcode = string.IsNullOrWhiteSpace(request.Barcode) ? null : request.Barcode.Trim(),
            Group = request.Group.Trim(), Brand = request.Brand?.Trim(), Description = request.Description.Trim(),
            UnitOfMeasure = request.UnitOfMeasure.Trim(), Currency = request.Currency.Trim().ToUpperInvariant(),
            UnitCost = request.UnitCost, SuggestedPrice = request.SuggestedPrice, TaxRate = request.TaxRate,
            SatCode = request.SatCode?.Trim(), WeightKg = request.WeightKg, IsActive = request.IsActive,
            IsService = request.IsService, IsFinishedProduct = request.IsFinishedProduct,
            IsPurchasable = request.IsPurchasable, IsSellable = request.IsSellable,
            IsInventoryTracked = request.IsInventoryTracked && !request.IsService,
            MinimumStock = request.MinimumStock, ReorderPoint = request.ReorderPoint, MaximumStock = request.MaximumStock
        };
        _db.Materials.Add(material);
        await _db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { id = material.Id }, material);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.InventoryWrite)]
    public async Task<ActionResult<Material>> Update(int id, [FromBody] CreateMaterialRequest request, CancellationToken cancellationToken)
    {
        var material = await _db.Materials.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (material is null) throw new NotFoundException("Material no encontrado.", "material.not_found");
        var sourceKey = request.SourceKey.Trim();
        if (await _db.Materials.AnyAsync(x => x.Id != id && x.SourceKey == sourceKey, cancellationToken))
            throw new ConflictException("Ya existe otro material con esa clave de origen.", "material.duplicate_source_key");

        material.SourceKey = sourceKey;
        material.PartNumber = request.PartNumber?.Trim() ?? string.Empty;
        material.Barcode = string.IsNullOrWhiteSpace(request.Barcode) ? null : request.Barcode.Trim();
        material.Group = request.Group.Trim();
        material.Brand = request.Brand?.Trim();
        material.Description = request.Description.Trim();
        material.UnitOfMeasure = request.UnitOfMeasure.Trim();
        material.Currency = request.Currency.Trim().ToUpperInvariant();
        material.UnitCost = request.UnitCost;
        material.SuggestedPrice = request.SuggestedPrice;
        material.TaxRate = request.TaxRate;
        material.SatCode = request.SatCode?.Trim();
        material.WeightKg = request.WeightKg;
        material.IsActive = request.IsActive;
        material.IsService = request.IsService;
        material.IsFinishedProduct = request.IsFinishedProduct;
        material.IsPurchasable = request.IsPurchasable;
        material.IsSellable = request.IsSellable;
        material.IsInventoryTracked = request.IsInventoryTracked && !request.IsService;
        material.MinimumStock = request.MinimumStock;
        material.ReorderPoint = request.ReorderPoint;
        material.MaximumStock = request.MaximumStock;
        material.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(material);
    }

    /// <summary>
    /// Baja lógica: el material deja de venderse y comprarse, pero conserva existencias, kardex y precios.
    /// Se rechaza si tiene compras abiertas.
    /// </summary>
    [HttpPost("{id:int}/obsolete")]
    [Authorize(Policy = AppPolicies.InventoryWrite)]
    public async Task<ActionResult<Material>> MarkObsolete(int id, [FromBody] MarkMaterialObsoleteRequest request, CancellationToken cancellationToken)
        => Ok(await _lifecycle.MarkObsoleteAsync(id, request.Reason, cancellationToken));

    /// <summary>Reincorpora al catálogo un material obsoleto.</summary>
    [HttpPost("{id:int}/reactivate")]
    [Authorize(Policy = AppPolicies.InventoryWrite)]
    public async Task<ActionResult<Material>> Reactivate(int id, CancellationToken cancellationToken)
        => Ok(await _lifecycle.ReactivateAsync(id, cancellationToken));
}
