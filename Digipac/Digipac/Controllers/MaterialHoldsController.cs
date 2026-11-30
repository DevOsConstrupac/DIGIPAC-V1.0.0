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

/// <summary>Apartado físico de material en almacén (Etapa 2). Las cantidades las concilia el kárdex; aquí solo se opera.</summary>
[ApiController]
[Route("api/inventory/holds")]
[Authorize(Policy = AppPolicies.InventoryRead)]
public sealed class MaterialHoldsController(MaterialHoldService holds, IUserScope scope, AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MaterialHoldListResponse>> GetAll(
        [FromQuery] int? warehouseId,
        [FromQuery] MaterialHoldStatus? status,
        [FromQuery] int? orderId,
        [FromQuery] string? search,
        CancellationToken cancellationToken,
        [FromQuery] bool openOnly = true)
        => Ok(await holds.ListAsync(await VisibleWarehousesAsync(cancellationToken), warehouseId, status, openOnly, orderId, search, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MaterialHoldResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        await EnsureAsync(id, cancellationToken);
        return Ok(await holds.GetAsync(id, cancellationToken));
    }

    /// <summary>Separar el material: ubicación/zona y responsable.</summary>
    [HttpPost("{id:int}/place")]
    [Authorize(Policy = AppPolicies.MaterialHoldsWrite)]
    public async Task<ActionResult<MaterialHoldResponse>> Place(int id, [FromBody] PlaceMaterialHoldRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(id, cancellationToken);
        return Ok(await holds.PlaceAsync(id, request, cancellationToken));
    }

    /// <summary>Listo para revisión o conteo de material.</summary>
    [HttpPost("{id:int}/ready")]
    [Authorize(Policy = AppPolicies.MaterialHoldsWrite)]
    public async Task<ActionResult<MaterialHoldResponse>> Ready(int id, [FromBody] MaterialHoldNotesRequest? request, CancellationToken cancellationToken)
    {
        await EnsureAsync(id, cancellationToken);
        return Ok(await holds.ReadyAsync(id, request ?? new MaterialHoldNotesRequest(), cancellationToken));
    }

    /// <summary>Conteo del apartado: conforme → Verificado; con diferencia → regresa a Apartado.</summary>
    [HttpPost("{id:int}/verify")]
    [Authorize(Policy = AppPolicies.MaterialHoldsWrite)]
    public async Task<ActionResult<MaterialHoldResponse>> Verify(int id, [FromBody] VerifyMaterialHoldRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(id, cancellationToken);
        return Ok(await holds.VerifyAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/relocate")]
    [Authorize(Policy = AppPolicies.MaterialHoldsWrite)]
    public async Task<ActionResult<MaterialHoldResponse>> Relocate(int id, [FromBody] PlaceMaterialHoldRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(id, cancellationToken);
        return Ok(await holds.RelocateAsync(id, request, cancellationToken));
    }

    /// <summary>Global: todos (null). Sucursal: la propia y su almacén principal, donde físicamente se aparta.</summary>
    private async Task<IReadOnlyCollection<int>?> VisibleWarehousesAsync(CancellationToken cancellationToken)
    {
        var current = await scope.RequireAsync(cancellationToken);
        if (current.IsGlobal) return null;

        var own = current.WarehouseId!.Value;
        var main = await db.Warehouses.AsNoTracking().Where(item => item.Id == own)
            .Select(item => item.MainWarehouseId).FirstOrDefaultAsync(cancellationToken);
        return main is { } mainId && mainId != own ? [own, mainId] : [own];
    }

    private async Task EnsureAsync(int id, CancellationToken cancellationToken)
    {
        var visible = await VisibleWarehousesAsync(cancellationToken);
        if (visible is null) return;

        var warehouseId = await holds.WarehouseOfAsync(id, cancellationToken);
        if (!visible.Contains(warehouseId))
        {
            throw new ForbiddenException("El apartado no corresponde a tu sucursal.", "scope.foreign_warehouse");
        }
    }
}
