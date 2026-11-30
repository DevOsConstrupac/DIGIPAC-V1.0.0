using Digipac.DTOs;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

/// <summary>Consolidación de pedidos en paradas únicas y propuesta de cargas por zona (Etapa 1 de Logística avanzada).</summary>
[ApiController]
[Route("api/logistics/consolidations")]
[Authorize(Roles = LoadsController.Viewers)]
public sealed class ConsolidationsController(ConsolidationService consolidations) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ConsolidationResponse>> List(
        [FromQuery] DateTime? date, [FromQuery] string? stage, [FromQuery] int? warehouseId, CancellationToken cancellationToken) =>
        consolidations.ListAsync(date, stage, warehouseId, cancellationToken);

    [HttpGet("{id:int}")]
    public Task<ConsolidationResponse> Get(int id, CancellationToken cancellationToken) => consolidations.GetAsync(id, cancellationToken);

    [HttpGet("by-order/{orderId:int}")]
    public Task<IReadOnlyList<ConsolidationResponse>> ForOrder(int orderId, CancellationToken cancellationToken) =>
        consolidations.ForOrderAsync(orderId, cancellationToken);

    /// <summary>Paradas consolidadas sugeridas y cargas propuestas por zona; no guarda nada.</summary>
    [HttpGet("suggestions")]
    public Task<ConsolidationSuggestionResponse> Suggest(
        [FromQuery] DateTime? date, [FromQuery] int? warehouseId, [FromQuery] string? zone, CancellationToken cancellationToken) =>
        consolidations.SuggestAsync(date, warehouseId, zone, cancellationToken);

    [HttpPost("suggestions/apply")]
    [Authorize(Roles = LoadsController.Operators)]
    public Task<IReadOnlyList<ConsolidationResponse>> ApplySuggestion(
        [FromBody] ApplyConsolidationSuggestionRequest request, CancellationToken cancellationToken) =>
        consolidations.ApplySuggestionAsync(request, cancellationToken);

    [HttpPost]
    [Authorize(Roles = LoadsController.Operators)]
    public Task<ConsolidationResponse> Create([FromBody] CreateConsolidationRequest request, CancellationToken cancellationToken) =>
        consolidations.CreateAsync(request, cancellationToken);

    [HttpPost("{id:int}/orders/{orderId:int}/remove")]
    [Authorize(Roles = LoadsController.Operators)]
    public Task<ConsolidationResponse> RemoveOrder(int id, int orderId, [FromBody] ConsolidationDecisionRequest request, CancellationToken cancellationToken) =>
        consolidations.RemoveOrderAsync(id, orderId, request, cancellationToken);

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = LoadsController.Operators)]
    public Task<ConsolidationResponse> Cancel(int id, [FromBody] ConsolidationDecisionRequest request, CancellationToken cancellationToken) =>
        consolidations.CancelAsync(id, request, cancellationToken);
}
