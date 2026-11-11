using LOGAPI_CON.DTOs;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LOGAPI_CON.Controllers;

/// <summary>Traspasos entre almacenes: consulta, aprobación y recepción.</summary>
[ApiController]
[Route("api/transfers")]
[Authorize(Roles = AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT + "," + AppRoles.Inventory + "," + AppRoles.Warehouse)]
public sealed class WarehouseTransfersController(WarehouseTransferService transfers) : ControllerBase
{
    private const string Approvers = AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT + "," + AppRoles.Inventory;

    /// <summary>Traspasos (los 200 más recientes), opcionalmente filtrados por estatus.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarehouseTransferResponse>>> GetAll(
        [FromQuery] WarehouseTransferStatus? status, CancellationToken cancellationToken)
        => Ok(await transfers.ListAsync(status, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WarehouseTransferResponse>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await transfers.GetAsync(id, cancellationToken));

    /// <summary>Aprueba un traspaso solicitado (Requested → Approved).</summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<WarehouseTransferResponse>> Approve(int id, CancellationToken cancellationToken)
        => Ok(await transfers.ApproveAsync(id, cancellationToken));

    /// <summary>
    /// Registra la llegada al almacén destino: salida del origen, entrada al destino y, si el traspaso
    /// nació de una venta, traslado de la reserva del pedido.
    /// </summary>
    [HttpPost("{id:int}/receive")]
    public async Task<ActionResult<WarehouseTransferResponse>> Receive(
        int id, [FromBody] ProcurementNotesRequest? request, CancellationToken cancellationToken)
        => Ok(await transfers.ReceiveAsync(id, request ?? new ProcurementNotesRequest(), cancellationToken));
}
