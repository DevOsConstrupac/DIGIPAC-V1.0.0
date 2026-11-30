using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

[ApiController]
[Route("api/warehouses")]
[Authorize]
public sealed class WarehousesController(AppDbContext db) : ControllerBase
{
    private const string Viewers = AppRoles.OversightCsv + "," + AppRoles.Inventory + "," + AppRoles.Logistics;
    private const string Editors = AppRoles.IT + "," + AppRoles.Inventory + "," + AppRoles.Logistics;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarehouseSummary>>> GetAll(
        [FromQuery] string? type,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = db.Warehouses.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(item => item.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(item => item.Type == type);
        }

        return Ok(await query
            .OrderBy(item => item.Type).ThenBy(item => item.Name)
            .Select(item => new WarehouseSummary(item.Id, item.Code, item.Name, item.Address, item.Type, item.Latitude, item.Longitude, item.FolioPrefix))
            .ToListAsync(cancellationToken));
    }

    [HttpGet("admin")]
    [Authorize(Roles = Viewers)]
    public async Task<ActionResult<IReadOnlyList<WarehouseDetail>>> GetAdminList(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = db.Warehouses.AsNoTracking();

        if (isActive is { } active)
        {
            query = query.Where(item => item.IsActive == active);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Code.Contains(term) || item.Name.Contains(term) || item.Address.Contains(term));
        }

        return Ok(await ProjectDetails(query.OrderByDescending(item => item.IsActive).ThenBy(item => item.Name))
            .ToListAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = Viewers)]
    public async Task<ActionResult<WarehouseDetail>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await ProjectDetails(db.Warehouses.AsNoTracking().Where(item => item.Id == id)).FirstOrDefaultAsync(cancellationToken)
              ?? throw new NotFoundException("El almacén o sucursal no existe.", "warehouse.not_found"));

    private IQueryable<WarehouseDetail> ProjectDetails(IQueryable<Warehouse> query) =>
        query.Select(item => new WarehouseDetail(
            item.Id, item.Code, item.Name, item.Address, item.City, item.State, item.PostalCode, item.Description, item.Type, item.Latitude, item.Longitude, item.IsActive,
            db.WarehouseStocks.Count(stock => stock.WarehouseId == item.Id && stock.QuantityOnHand > 0),
            db.Loads.Count(load => load.ReturnWarehouseId == item.Id &&
                                   load.Status != LoadStatus.Returned && load.Status != LoadStatus.Cancelled),
            item.FolioPrefix));

    /// <summary>Prefijo libre sugerido para una clave (el usuario lo confirma o lo cambia antes de guardar).</summary>
    [HttpGet("prefix-suggestion")]
    [Authorize(Roles = Viewers)]
    public async Task<ActionResult<FolioPrefixSuggestion>> SuggestPrefix(
        [FromQuery] string code, [FromQuery] int? excludeId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new BadRequestException("Indica la clave del almacén.", "warehouse.code_required");
        }

        var prefix = await db.SuggestFolioPrefixAsync(code, excludeId, cancellationToken);
        return Ok(new FolioPrefixSuggestion(code.Trim().ToUpperInvariant(), prefix, Folios.Build(prefix, FolioTypes.Sale, 123)));
    }

    [HttpPost]
    [Authorize(Roles = Editors)]
    public async Task<ActionResult<WarehouseDetail>> Create([FromBody] SaveWarehouseRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (await db.Warehouses.AnyAsync(item => item.Code == code, cancellationToken))
        {
            throw new ConflictException("Ya existe un almacén o sucursal con esa clave.", "warehouse.duplicate_code");
        }

        var warehouse = new Warehouse();
        Apply(warehouse, request, code);
        warehouse.FolioPrefix = await db.ResolveFolioPrefixAsync(request.FolioPrefix, code, null, null, cancellationToken);
        db.Warehouses.Add(warehouse);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = warehouse.Id }, await LoadDetail(warehouse.Id, cancellationToken));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Editors)]
    public async Task<ActionResult<WarehouseDetail>> Update(int id, [FromBody] SaveWarehouseRequest request, CancellationToken cancellationToken)
    {
        var warehouse = await db.Warehouses.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new NotFoundException("El almacén o sucursal no existe.", "warehouse.not_found");

        var code = request.Code.Trim().ToUpperInvariant();

        if (await db.Warehouses.AnyAsync(item => item.Id != id && item.Code == code, cancellationToken))
        {
            throw new ConflictException("Ya existe otro almacén o sucursal con esa clave.", "warehouse.duplicate_code");
        }

        if (!request.IsActive && warehouse.IsActive)
        {
            var pendingReturns = await db.Loads.AnyAsync(load =>
                load.ReturnWarehouseId == id &&
                load.Status != LoadStatus.Returned && load.Status != LoadStatus.Cancelled, cancellationToken);

            if (pendingReturns)
            {
                throw new BusinessRuleException(
                    "No puedes desactivarlo: hay unidades en ruta que deben regresar a esta ubicación.",
                    "warehouse.has_pending_returns");
            }
        }

        Apply(warehouse, request, code);
        // Cambiar el prefijo solo afecta los folios nuevos: los emitidos y el kárdex conservan el anterior.
        warehouse.FolioPrefix = await db.ResolveFolioPrefixAsync(request.FolioPrefix, code, id, warehouse.FolioPrefix, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(await LoadDetail(warehouse.Id, cancellationToken));
    }

    private async Task<WarehouseDetail> LoadDetail(int id, CancellationToken cancellationToken) =>
        await ProjectDetails(db.Warehouses.AsNoTracking().Where(item => item.Id == id)).FirstAsync(cancellationToken);

    private static void Apply(Warehouse warehouse, SaveWarehouseRequest request, string code)
    {
        warehouse.Code = code;
        warehouse.Name = request.Name.Trim();
        warehouse.Address = request.Address.Trim();
        warehouse.City = Clean(request.City);
        warehouse.State = Clean(request.State);
        warehouse.PostalCode = Clean(request.PostalCode);
        warehouse.Description = Clean(request.Description);
        warehouse.Type = request.Type;
        // 8 decimales ≈ 1.1 mm: lo que entrega Google Places sin pérdida.
        warehouse.Latitude = request.Latitude is { } lat ? Math.Round(lat, 8, MidpointRounding.AwayFromZero) : null;
        warehouse.Longitude = request.Longitude is { } lng ? Math.Round(lng, 8, MidpointRounding.AwayFromZero) : null;
        warehouse.IsActive = request.IsActive;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
