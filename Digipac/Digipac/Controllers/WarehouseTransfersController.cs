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

/// <summary>Traspasos de mercancía e insumos: solicitar → aprobar → despachar (en tránsito) → confirmar entrada.</summary>
[ApiController]
[Route("api/transfers")]
[Authorize(Roles = AppRoles.OversightCsv + "," + AppRoles.Inventory + "," + AppRoles.Warehouse)]
public sealed class WarehouseTransfersController(WarehouseTransferService transfers, IUserScope scope, AppDbContext db) : ControllerBase
{
    private const string Approvers = AppRoles.IT + "," + AppRoles.Inventory;
    private const string Operators = AppRoles.IT + "," + AppRoles.Inventory + "," + AppRoles.Warehouse;

    /// <param name="direction">incoming (llega a mis almacenes), outgoing (sale de ellos) o vacío (ambos).</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarehouseTransferResponse>>> GetAll(
        [FromQuery] WarehouseTransferStatus? status, [FromQuery] string? kind, [FromQuery] string? direction, CancellationToken cancellationToken)
    {
        var mine = await MyWarehousesAsync(cancellationToken);
        var all = await transfers.ListAsync(status, cancellationToken, kind);

        return Ok(all.Where(item => direction switch
        {
            "incoming" => Allows(mine, item.DestinationWarehouseId),
            "outgoing" => Allows(mine, item.SourceWarehouseId),
            _ => Allows(mine, item.SourceWarehouseId) || Allows(mine, item.DestinationWarehouseId),
        }).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WarehouseTransferResponse>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await EnsureAsync(await transfers.GetAsync(id, cancellationToken), Side.Either, cancellationToken));

    /// <summary>Solicitud manual de traspaso (mercancía o insumos); la puede levantar el origen o el destino.</summary>
    [HttpPost]
    [Authorize(Roles = Operators)]
    public async Task<ActionResult<WarehouseTransferResponse>> Create([FromBody] CreateWarehouseTransferRequest request, CancellationToken cancellationToken)
    {
        var mine = await MyWarehousesAsync(cancellationToken);
        if (!Allows(mine, request.SourceWarehouseId) && !Allows(mine, request.DestinationWarehouseId))
        {
            throw new ForbiddenException("Solo puedes solicitar traspasos que salgan o lleguen a tu sucursal.", "scope.foreign_warehouse");
        }

        var created = await transfers.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Aprueba la sucursal que entrega el material (valida su existencia disponible).</summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<WarehouseTransferResponse>> Approve(int id, CancellationToken cancellationToken)
    {
        await EnsureAsync(await transfers.GetAsync(id, cancellationToken), Side.Source, cancellationToken);
        return Ok(await transfers.ApproveAsync(id, cancellationToken));
    }

    /// <summary>Salida del origen: desde aquí el material es inventario del destino en tránsito.</summary>
    [HttpPost("{id:int}/ship")]
    [Authorize(Roles = Operators)]
    public async Task<ActionResult<WarehouseTransferResponse>> Ship(int id, [FromBody] ProcurementNotesRequest? request, CancellationToken cancellationToken)
    {
        await EnsureAsync(await transfers.GetAsync(id, cancellationToken), Side.Source, cancellationToken);
        return Ok(await transfers.ShipAsync(id, request ?? new ProcurementNotesRequest(), cancellationToken));
    }

    /// <summary>Confirma la entrada en el destino con lo que realmente llegó (diferencias → hallazgo).</summary>
    [HttpPost("{id:int}/receive")]
    [Authorize(Roles = Operators)]
    public async Task<ActionResult<WarehouseTransferResponse>> Receive(
        int id, [FromBody] ReceiveWarehouseTransferRequest? request, CancellationToken cancellationToken)
    {
        await EnsureAsync(await transfers.GetAsync(id, cancellationToken), Side.Destination, cancellationToken);
        return Ok(await transfers.ReceiveAsync(id, request ?? new ReceiveWarehouseTransferRequest(), cancellationToken));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<WarehouseTransferResponse>> Cancel(
        int id, [FromBody] CancelWarehouseTransferRequest request, CancellationToken cancellationToken)
    {
        await EnsureAsync(await transfers.GetAsync(id, cancellationToken), Side.Either, cancellationToken);
        return Ok(await transfers.CancelAsync(id, request, cancellationToken));
    }

    private enum Side { Source, Destination, Either }

    /// <summary>Null = alcance global. Sucursal: la propia y su almacén principal.</summary>
    private async Task<IReadOnlyCollection<int>?> MyWarehousesAsync(CancellationToken cancellationToken)
    {
        var current = await scope.RequireAsync(cancellationToken);
        if (current.IsGlobal) return null;

        var own = current.WarehouseId!.Value;
        var main = await db.Warehouses.AsNoTracking().Where(item => item.Id == own)
            .Select(item => item.MainWarehouseId).FirstOrDefaultAsync(cancellationToken);
        return main is { } mainId && mainId != own ? [own, mainId] : [own];
    }

    private static bool Allows(IReadOnlyCollection<int>? mine, int warehouseId) => mine is null || mine.Contains(warehouseId);

    private async Task<WarehouseTransferResponse> EnsureAsync(WarehouseTransferResponse transfer, Side side, CancellationToken cancellationToken)
    {
        var mine = await MyWarehousesAsync(cancellationToken);
        var allowed = side switch
        {
            Side.Source => Allows(mine, transfer.SourceWarehouseId),
            Side.Destination => Allows(mine, transfer.DestinationWarehouseId),
            _ => Allows(mine, transfer.SourceWarehouseId) || Allows(mine, transfer.DestinationWarehouseId),
        };

        return allowed ? transfer : throw new ForbiddenException(
            side switch
            {
                Side.Source => "Esta acción la realiza el almacén que entrega el material.",
                Side.Destination => "La entrada la confirma el almacén que recibe el material.",
                _ => "El traspaso no corresponde a tu sucursal.",
            }, "scope.foreign_warehouse");
    }
}
