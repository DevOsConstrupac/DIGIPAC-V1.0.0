using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>Rutas extraordinarias y urgentes (Etapa 2 de Logística avanzada): solicitud, aprobación con cuatro ojos y reporte.</summary>
[ApiController]
[Route("api/logistics/extraordinary-routes")]
[Authorize(Roles = LoadsController.Viewers)]
public sealed class ExtraordinaryRoutesController(ExtraordinaryRouteService routes) : ControllerBase
{
    /// <summary>Quién puede solicitar: Logística, Supervisión, TI y la sucursal (Almacén) para su propia salida.</summary>
    internal const string Requesters = LoadsController.Operators + "," + AppRoles.Warehouse;

    /// <summary>Quién decide: Supervisión o Logística (el servicio impide que sea quien la solicitó).</summary>
    internal const string Approvers = AppRoles.Supervisor + "," + AppRoles.Logistics;

    [HttpGet]
    public Task<IReadOnlyList<ExtraordinaryRouteResponse>> List(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] bool pendingOnly, CancellationToken cancellationToken) =>
        routes.ListAsync(from, to, pendingOnly, cancellationToken);

    [HttpGet("{id:int}")]
    public Task<ExtraordinaryRouteResponse> Get(int id, CancellationToken cancellationToken) => routes.GetAsync(id, cancellationToken);

    /// <summary>Rutas del periodo por motivo, con kilómetros estimados y recorridos (telemetría).</summary>
    [HttpGet("report")]
    public Task<ExtraordinaryRouteReport> Report([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken) =>
        routes.ReportAsync(from, to, cancellationToken);

    [HttpPost]
    [Authorize(Roles = Requesters)]
    public Task<ExtraordinaryRouteResponse> Create([FromBody] CreateExtraordinaryRouteRequest request, CancellationToken cancellationToken) =>
        routes.CreateAsync(request, cancellationToken);

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Approvers)]
    public Task<ExtraordinaryRouteResponse> Approve(int id, [FromBody] ApproveExtraordinaryRouteRequest request, CancellationToken cancellationToken) =>
        routes.ApproveAsync(id, request, cancellationToken);

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = Approvers)]
    public Task<ExtraordinaryRouteResponse> Reject(int id, [FromBody] RejectExtraordinaryRouteRequest request, CancellationToken cancellationToken) =>
        routes.RejectAsync(id, request, cancellationToken);
}
