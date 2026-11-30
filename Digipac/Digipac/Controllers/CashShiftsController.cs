using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services.Accounting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>Caja por turno: el cajero abre su turno, registra ingresos/retiros y hace su arqueo ciego; Supervisión aprueba diferencias.</summary>
[ApiController]
[Route("api/cash-shifts")]
[Authorize(Policy = AppPolicies.CashShiftRead)]
public sealed class CashShiftsController(CashShiftService shifts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CashShiftResponse>>> List([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? warehouseId,
        [FromQuery] string? status, CancellationToken cancellationToken)
        => Ok(await shifts.ListAsync(from, to, warehouseId, status, cancellationToken));

    /// <summary>Turno abierto del usuario (204 si no tiene).</summary>
    [HttpGet("current")]
    public async Task<ActionResult<CashShiftResponse>> Current(CancellationToken cancellationToken)
        => await shifts.CurrentAsync(cancellationToken) is { } shift ? Ok(shift) : NoContent();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CashShiftResponse>> Get(int id, CancellationToken cancellationToken)
        => Ok(await shifts.GetAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AppPolicies.CashShiftOperate)]
    public async Task<ActionResult<CashShiftResponse>> Open([FromBody] OpenCashShiftRequest request, CancellationToken cancellationToken)
    {
        var created = await shifts.OpenAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/movements")]
    [Authorize(Policy = AppPolicies.CashShiftOperate)]
    public async Task<ActionResult<CashShiftResponse>> Movement(int id, [FromBody] CashMovementRequest request, CancellationToken cancellationToken)
        => Ok(await shifts.AddMovementAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/close")]
    [Authorize(Policy = AppPolicies.CashShiftOperate)]
    public async Task<ActionResult<CashShiftResponse>> Close(int id, [FromBody] CloseCashShiftRequest request, CancellationToken cancellationToken)
        => Ok(await shifts.CloseAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/approve")]
    [AllowReadOnlyRoles("Aprobar diferencias de corte de caja es función de Supervisión, Dirección y Administración.")]
    public async Task<ActionResult<CashShiftResponse>> Approve(int id, [FromBody] ApproveCashShiftRequest request, CancellationToken cancellationToken)
        => Ok(await shifts.ApproveAsync(id, request, cancellationToken));
}
