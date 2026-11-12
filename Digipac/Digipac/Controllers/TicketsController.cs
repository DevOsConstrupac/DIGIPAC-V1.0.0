using Digipac.DTOs;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<TicketListResponse>> List(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] string? category,
        [FromQuery] string? assignedTo,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
        => Ok(await tickets.ListAsync(status, priority, category, assignedTo, search, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketResponse>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await tickets.GetAsync(id, cancellationToken));

    [HttpGet("catalogs")]
    public ActionResult<object> Catalogs() => Ok(new
    {
        priorities = Enum.GetNames<TicketPriority>(),
        statuses = Enum.GetNames<TicketStatus>(),
        categories = TicketCategories.All,
    });

    [HttpGet("assignees")]
    [Authorize(Policy = AppPolicies.ItSupport)]
    public async Task<ActionResult<IReadOnlyList<TicketAssignee>>> Assignees(CancellationToken cancellationToken)
        => Ok(await tickets.GetAssigneesAsync(cancellationToken));

    [HttpPost]
    [AllowReadOnlyRoles("Reportar un problema a IT (Soporte técnico) es una solicitud personal, no un registro operativo.")]
    public async Task<ActionResult<TicketResponse>> Create([FromBody] CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var created = await tickets.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}/assignment")]
    [Authorize(Policy = AppPolicies.ItSupportManage)]
    public async Task<ActionResult<TicketResponse>> Assign(int id, [FromBody] AssignTicketRequest request, CancellationToken cancellationToken)
        => Ok(await tickets.AssignAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/advance")]
    [Authorize(Policy = AppPolicies.ItSupportManage)]
    public async Task<ActionResult<TicketResponse>> Advance(int id, [FromBody] AdvanceTicketRequest request, CancellationToken cancellationToken)
        => Ok(await tickets.AdvanceAsync(id, request.Notes, cancellationToken));

    [HttpPut("{id:int}/status")]
    [Authorize(Policy = AppPolicies.ItSupportManage)]
    public async Task<ActionResult<TicketResponse>> UpdateStatus(int id, [FromBody] UpdateTicketStatusRequest request, CancellationToken cancellationToken)
        => Ok(await tickets.UpdateStatusAsync(id, request, cancellationToken));
}
