using Digipac.DTOs;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/transfers")]
[Authorize(Roles = AppRoles.OversightCsv + "," + AppRoles.Inventory + "," + AppRoles.Warehouse)]
public sealed class WarehouseTransfersController(WarehouseTransferService transfers) : ControllerBase
{
    private const string Approvers = AppRoles.IT + "," + AppRoles.Inventory;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarehouseTransferResponse>>> GetAll(
        [FromQuery] WarehouseTransferStatus? status, CancellationToken cancellationToken)
        => Ok(await transfers.ListAsync(status, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WarehouseTransferResponse>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await transfers.GetAsync(id, cancellationToken));

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<WarehouseTransferResponse>> Approve(int id, CancellationToken cancellationToken)
        => Ok(await transfers.ApproveAsync(id, cancellationToken));

    [HttpPost("{id:int}/receive")]
    public async Task<ActionResult<WarehouseTransferResponse>> Receive(
        int id, [FromBody] ProcurementNotesRequest? request, CancellationToken cancellationToken)
        => Ok(await transfers.ReceiveAsync(id, request ?? new ProcurementNotesRequest(), cancellationToken));
}
