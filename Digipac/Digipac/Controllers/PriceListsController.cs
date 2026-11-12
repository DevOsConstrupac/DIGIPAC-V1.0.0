using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/price-lists")]
[Authorize(Policy = AppPolicies.PriceListRead)]
public sealed class PriceListsController(PriceListService priceLists) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PriceListSummary>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? warehouseId,
        [FromQuery] int? customerId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
        => Ok(await priceLists.ListAsync(search, warehouseId, customerId, includeInactive, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PriceListDetail>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await priceLists.GetAsync(id, cancellationToken));

    [HttpGet("quote")]
    public async Task<ActionResult<PriceQuote>> Quote(
        [FromQuery] int materialId,
        [FromQuery] decimal quantity = 1m,
        [FromQuery] int? warehouseId = null,
        [FromQuery] int? customerId = null,
        [FromQuery] DateTime? date = null,
        CancellationToken cancellationToken = default)
        => Ok(await priceLists.QuoteAsync(materialId, quantity, warehouseId, customerId, date, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AppPolicies.PriceListWrite)]
    public async Task<ActionResult<PriceListDetail>> Create([FromBody] SavePriceListRequest request, CancellationToken cancellationToken)
    {
        var created = await priceLists.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Summary.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.PriceListWrite)]
    public async Task<ActionResult<PriceListDetail>> Update(int id, [FromBody] SavePriceListRequest request, CancellationToken cancellationToken)
        => Ok(await priceLists.UpdateAsync(id, request, cancellationToken));
}
