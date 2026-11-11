using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

/// <summary>Catálogo de clientes (consulta), usado por listas de precios y ventas.</summary>
[ApiController]
[Route("api/customers")]
[Authorize(Roles =
    AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT + "," +
    AppRoles.Sales + "," + AppRoles.Logistics + "," + AppRoles.Purchasing)]
public sealed class CustomersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerSummary>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = db.Customers.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(item => item.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.LegalName.Contains(term) || item.CustomerCode.Contains(term) ||
                                        (item.TaxId != null && item.TaxId.Contains(term)));
        }

        return Ok(await query
            .OrderBy(item => item.LegalName)
            .Take(500)
            .Select(item => new CustomerSummary(item.Id, item.CustomerCode, item.LegalName, item.TaxId, item.ContactName,
                item.Phone, item.DefaultDeliveryAddress, item.DefaultSector, item.IsActive))
            .ToListAsync(cancellationToken));
    }
}
