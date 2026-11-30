using System.ComponentModel.DataAnnotations;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>Incidencias de logística: excepciones autorizadas (entrega sin foto, retornos) para revisión y cierre.</summary>
[ApiController]
[Route("api/logistics/incidents")]
[Authorize(Roles = LoadsController.Viewers)]
public sealed class LogisticsIncidentsController(LogisticsIncidentService incidents) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<LogisticsIncidentResponse>> List([FromQuery] string? status, [FromQuery] int? orderId, CancellationToken cancellationToken) =>
        incidents.ListAsync(status, orderId, cancellationToken);

    [HttpPost("{id:int}/resolve")]
    [Authorize(Roles = ExtraordinaryRoutesController.Approvers)]
    public Task<LogisticsIncidentResponse> Resolve(int id, [FromBody] ResolveIncidentRequest request, CancellationToken cancellationToken) =>
        incidents.ResolveAsync(id, request.Notes, cancellationToken);
}

public sealed class ResolveIncidentRequest
{
    [Required(ErrorMessage = "Describe la revisión."), MinLength(5), MaxLength(1000)]
    public string Notes { get; set; } = string.Empty;
}
