using LOGAPI_CON.DTOs;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LOGAPI_CON.Controllers;

/// <summary>Listas de precios por sucursal, cliente y temporada, y cotización del precio aplicable.</summary>
[ApiController]
[Route("api/price-lists")]
[Authorize(Roles = Managers)]
public sealed class PriceListsController(PriceListService priceLists) : ControllerBase
{
    /// <summary>
    /// Módulo restringido a Administrador, Dueño e IT: consulta, cotización, alta y edición.
    /// Ningún otro rol (Ventas, Inventario, Compras…) puede leer ni modificar listas de precios.
    /// </summary>
    private const string Managers = AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT;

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

    /// <summary>Precio aplicable a un material para una sucursal, cliente, fecha y cantidad.</summary>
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
    public async Task<ActionResult<PriceListDetail>> Create([FromBody] SavePriceListRequest request, CancellationToken cancellationToken)
    {
        var created = await priceLists.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Summary.Id }, created);
    }

    /// <summary>Edición completa (encabezado y partidas). Para desactivar, enviar IsActive = false.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<PriceListDetail>> Update(int id, [FromBody] SavePriceListRequest request, CancellationToken cancellationToken)
        => Ok(await priceLists.UpdateAsync(id, request, cancellationToken));
}
