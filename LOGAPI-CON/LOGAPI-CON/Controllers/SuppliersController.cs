using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

/// <summary>Catálogo de proveedores (para elegirlos en Ventas y Compras en lugar de teclear su Id).</summary>
[ApiController]
[Route("api/suppliers")]
[Authorize(Roles =
    AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT + "," +
    AppRoles.Sales + "," + AppRoles.Purchasing + "," + AppRoles.Inventory + "," + AppRoles.Warehouse)]
public sealed class SuppliersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplierSummary>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = db.Suppliers.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(item => item.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item =>
                item.LegalName.Contains(term) || item.SupplierCode.Contains(term) || item.TaxId.Contains(term));
        }

        return Ok(await query
            .OrderBy(item => item.LegalName)
            .Select(item => new SupplierSummary(
                item.Id, item.SupplierCode, item.LegalName, item.TaxId,
                item.ContactName, item.Phone, item.Email, item.IsActive))
            .ToListAsync(cancellationToken));
    }
}
