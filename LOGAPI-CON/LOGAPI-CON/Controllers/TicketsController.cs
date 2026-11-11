using LOGAPI_CON.DTOs;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LOGAPI_CON.Controllers;

/// <summary>
/// Mesa de ayuda de IT. Cualquier usuario autenticado levanta tickets y ve los suyos;
/// asignar y cambiar el estatus es exclusivo de Administración e IT (<see cref="AppPolicies.ItSupport"/>).
/// </summary>
[ApiController]
[Route("api/tickets")]
[Authorize]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    /// <summary>Tickets visibles para el usuario (todos para IT/Administración) con conteos del tablero.</summary>
    /// <param name="assignedTo">Id de usuario, <c>me</c> o <c>unassigned</c>.</param>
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

    /// <summary>Catálogos de prioridad, estatus y categoría (para formularios y filtros).</summary>
    [HttpGet("catalogs")]
    public ActionResult<object> Catalogs() => Ok(new
    {
        priorities = Enum.GetNames<TicketPriority>(),
        statuses = Enum.GetNames<TicketStatus>(),
        categories = TicketCategories.All,
    });

    /// <summary>Personal de IT y Administración que puede recibir tickets.</summary>
    [HttpGet("assignees")]
    [Authorize(Policy = AppPolicies.ItSupport)]
    public async Task<ActionResult<IReadOnlyList<TicketAssignee>>> Assignees(CancellationToken cancellationToken)
        => Ok(await tickets.GetAssigneesAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Create([FromBody] CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var created = await tickets.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}/assignment")]
    [Authorize(Policy = AppPolicies.ItSupport)]
    public async Task<ActionResult<TicketResponse>> Assign(int id, [FromBody] AssignTicketRequest request, CancellationToken cancellationToken)
        => Ok(await tickets.AssignAsync(id, request, cancellationToken));

    /// <summary>Cerrar la etapa actual: el ticket pasa a la siguiente (Nuevo → Diagnóstico → En atención → Validación → Cerrado).</summary>
    [HttpPost("{id:int}/advance")]
    [Authorize(Policy = AppPolicies.ItSupport)]
    public async Task<ActionResult<TicketResponse>> Advance(int id, [FromBody] AdvanceTicketRequest request, CancellationToken cancellationToken)
        => Ok(await tickets.AdvanceAsync(id, request.Notes, cancellationToken));

    /// <summary>Compatibilidad: solo acepta la etapa inmediata siguiente (sin saltos ni retrocesos).</summary>
    [HttpPut("{id:int}/status")]
    [Authorize(Policy = AppPolicies.ItSupport)]
    public async Task<ActionResult<TicketResponse>> UpdateStatus(int id, [FromBody] UpdateTicketStatusRequest request, CancellationToken cancellationToken)
        => Ok(await tickets.UpdateStatusAsync(id, request, cancellationToken));
}
