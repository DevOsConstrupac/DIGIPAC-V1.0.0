using Digipac.DTOs;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Digipac.Controllers;

[ApiController]
[Route("api/suppliers")]
[Authorize(Roles =
    AppRoles.Administrator + "," + AppRoles.Direction + "," + AppRoles.IT + "," + AppRoles.Accounting + "," +
    AppRoles.Sales + "," + AppRoles.Purchasing + "," + AppRoles.Inventory + "," + AppRoles.Warehouse)]
public sealed class SuppliersController(SupplierService suppliers) : ControllerBase
{
    /// <summary>Administración y Dirección solo consultan (ReadOnlyRoleFilter).</summary>
    private const string Editors = AppRoles.IT + "," + AppRoles.Purchasing;

    /// <summary>La ficha trae crédito y banco (enmascarado): solo quien compra, paga o supervisa.</summary>
    private const string DetailReaders = AppRoles.OversightCsv + "," + AppRoles.Purchasing + "," + AppRoles.Accounting + "," + AppRoles.Inventory;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplierSummary>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
        => Ok(await suppliers.ListAsync(search, includeInactive, cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Roles = DetailReaders)]
    public async Task<ActionResult<SupplierDetail>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await suppliers.GetAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Editors)]
    public async Task<ActionResult<SupplierDetail>> Create([FromBody] UpsertSupplierRequest request, CancellationToken cancellationToken)
    {
        var created = await suppliers.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Editors)]
    public async Task<ActionResult<SupplierDetail>> Update(int id, [FromBody] UpsertSupplierRequest request, CancellationToken cancellationToken)
        => Ok(await suppliers.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/deactivate")]
    [Authorize(Roles = Editors)]
    public async Task<ActionResult<SupplierDetail>> Deactivate(int id, [FromBody] DeactivateSupplierRequest request, CancellationToken cancellationToken)
        => Ok(await suppliers.DeactivateAsync(id, request.Reason, cancellationToken));

    [HttpPost("{id:int}/activate")]
    [Authorize(Roles = Editors)]
    public async Task<ActionResult<SupplierDetail>> Activate(int id, CancellationToken cancellationToken)
        => Ok(await suppliers.ActivateAsync(id, cancellationToken));
}
