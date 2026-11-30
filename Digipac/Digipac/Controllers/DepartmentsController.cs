using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

/// <summary>
/// Departamentos con encargado e insumos por departamento (Etapa 4). El encargado (de cualquier rol) ve y opera su
/// departamento; IT e Inventario los administran; Inventario y Almacén surten desde la existencia general de la sucursal.
/// </summary>
[ApiController]
[Route("api/departments")]
[Authorize]
public sealed class DepartmentsController(DepartmentSupplyService departments, IUserScope scope, ICurrentUser currentUser, AppDbContext db) : ControllerBase
{
    private const string Managers = AppRoles.IT + "," + AppRoles.Inventory;
    private const string Suppliers = AppRoles.IT + "," + AppRoles.Inventory + "," + AppRoles.Warehouse;

    private static readonly string[] StaffRoles =
        [AppRoles.IT, AppRoles.Administrator, AppRoles.Direction, AppRoles.Inventory, AppRoles.Warehouse, AppRoles.Purchasing];

    private static readonly string[] SupplierRoles = [AppRoles.IT, AppRoles.Inventory, AppRoles.Warehouse];

    /// <summary>Personal de inventario: los de sus sucursales. Cualquier otro usuario: los que tiene a su cargo.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DepartmentResponse>>> GetAll(CancellationToken cancellationToken, [FromQuery] bool includeInactive = false)
        => Ok(currentUser.IsInAnyRole(StaffRoles)
            ? await departments.ListAsync(await MyWarehousesAsync(cancellationToken), includeInactive, cancellationToken)
            : await departments.ManagedByAsync(currentUser.RequireId(), cancellationToken));

    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<DepartmentResponse>>> Mine(CancellationToken cancellationToken)
        => Ok(await departments.ManagedByAsync(currentUser.RequireId(), cancellationToken));

    [HttpGet("manager-candidates")]
    [Authorize(Roles = Managers)]
    public async Task<ActionResult<IReadOnlyList<DepartmentManagerCandidate>>> Candidates([FromQuery] int? warehouseId, CancellationToken cancellationToken)
        => Ok(await departments.CandidatesAsync(warehouseId, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Managers)]
    public async Task<ActionResult<DepartmentResponse>> Create([FromBody] SaveDepartmentRequest request, CancellationToken cancellationToken)
    {
        await EnsureWarehouseAsync(request.WarehouseId, cancellationToken);
        return Ok(await departments.SaveAsync(null, request, cancellationToken));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Managers)]
    public async Task<ActionResult<DepartmentResponse>> Update(int id, [FromBody] SaveDepartmentRequest request, CancellationToken cancellationToken)
    {
        await EnsureDepartmentAsync(id, allowManager: false, cancellationToken);
        await EnsureWarehouseAsync(request.WarehouseId, cancellationToken);
        return Ok(await departments.SaveAsync(id, request, cancellationToken));
    }

    [HttpGet("{id:int}/supplies")]
    public async Task<ActionResult<DepartmentSupplyResponse>> Supplies(int id, CancellationToken cancellationToken)
    {
        await EnsureDepartmentAsync(id, allowManager: true, cancellationToken);
        return Ok(await departments.StockAsync(id, cancellationToken));
    }

    /// <summary>Mínimo («hace falta»), punto de reorden («por agotarse»), nivel objetivo y ubicación de un insumo del departamento.</summary>
    [HttpPut("{id:int}/supplies/levels")]
    public async Task<ActionResult<DepartmentSupplyResponse>> SaveLevels(int id, [FromBody] SaveDepartmentSupplyLevelsRequest request, CancellationToken cancellationToken)
    {
        await EnsureDepartmentAsync(id, allowManager: true, cancellationToken, staffRoles: [AppRoles.IT, AppRoles.Inventory]);
        return Ok(await departments.SaveLevelsAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/supplies/consume")]
    public async Task<ActionResult<DepartmentSupplyResponse>> Consume(int id, [FromBody] ConsumeDepartmentSupplyRequest request, CancellationToken cancellationToken)
    {
        await EnsureDepartmentAsync(id, allowManager: true, cancellationToken, staffRoles: SupplierRoles);
        return Ok(await departments.ConsumeAsync(id, request, cancellationToken));
    }

    // ---- Solicitudes de resurtimiento

    [HttpGet("requests")]
    public async Task<ActionResult<IReadOnlyList<OfficeSupplyRequestResponse>>> Requests(
        [FromQuery] int? departmentId, CancellationToken cancellationToken, [FromQuery] bool openOnly = false)
    {
        if (departmentId is { } id)
        {
            await EnsureDepartmentAsync(id, allowManager: true, cancellationToken);
            return Ok(await departments.ListRequestsAsync(null, id, openOnly, cancellationToken));
        }

        if (!currentUser.IsInAnyRole(StaffRoles))
        {
            var managed = (await departments.ManagedByAsync(currentUser.RequireId(), cancellationToken)).Select(item => item.Id).ToList();
            var all = new List<OfficeSupplyRequestResponse>();
            foreach (var managedId in managed) all.AddRange(await departments.ListRequestsAsync(null, managedId, openOnly, cancellationToken));
            return Ok(all.OrderByDescending(item => item.CreatedAtUtc).ToList());
        }

        return Ok(await departments.ListRequestsAsync(await MyWarehousesAsync(cancellationToken), null, openOnly, cancellationToken));
    }

    [HttpPost("requests")]
    public async Task<ActionResult<OfficeSupplyRequestResponse>> CreateRequest([FromBody] CreateOfficeSupplyRequest request, CancellationToken cancellationToken)
    {
        await EnsureDepartmentAsync(request.DepartmentId, allowManager: true, cancellationToken, staffRoles: SupplierRoles);
        return Ok(await departments.CreateRequestAsync(request, cancellationToken));
    }

    [HttpPost("requests/{id:int}/approve")]
    [Authorize(Roles = Suppliers)]
    public async Task<ActionResult<OfficeSupplyRequestResponse>> Approve(int id, [FromBody] OfficeSupplyRequestDecision? decision, CancellationToken cancellationToken)
    {
        await EnsureRequestAsync(id, allowManager: false, cancellationToken);
        return Ok(await departments.ApproveRequestAsync(id, decision ?? new OfficeSupplyRequestDecision(), cancellationToken));
    }

    [HttpPost("requests/{id:int}/reject")]
    [Authorize(Roles = Suppliers)]
    public async Task<ActionResult<OfficeSupplyRequestResponse>> Reject(int id, [FromBody] OfficeSupplyRequestDecision decision, CancellationToken cancellationToken)
    {
        await EnsureRequestAsync(id, allowManager: false, cancellationToken);
        return Ok(await departments.RejectRequestAsync(id, decision, cancellationToken));
    }

    /// <summary>Surte desde la existencia general de la sucursal al departamento.</summary>
    [HttpPost("requests/{id:int}/fulfill")]
    [Authorize(Roles = Suppliers)]
    public async Task<ActionResult<OfficeSupplyRequestResponse>> Fulfill(int id, [FromBody] FulfillOfficeSupplyRequest? request, CancellationToken cancellationToken)
    {
        await EnsureRequestAsync(id, allowManager: false, cancellationToken);
        return Ok(await departments.FulfillRequestAsync(id, request ?? new FulfillOfficeSupplyRequest(), cancellationToken));
    }

    [HttpPost("requests/{id:int}/cancel")]
    public async Task<ActionResult<OfficeSupplyRequestResponse>> Cancel(int id, [FromBody] OfficeSupplyRequestDecision? decision, CancellationToken cancellationToken)
    {
        await EnsureRequestAsync(id, allowManager: true, cancellationToken);
        return Ok(await departments.CancelRequestAsync(id, decision ?? new OfficeSupplyRequestDecision(), cancellationToken));
    }

    /// <summary>Corre ahora la revisión diaria (avisos al encargado y solicitudes automáticas).</summary>
    [HttpPost("replenishment/run")]
    [Authorize(Roles = Managers)]
    public async Task<ActionResult<SupplyReplenishmentRunResult>> RunReplenishment(CancellationToken cancellationToken)
        => Ok(await departments.RunReplenishmentAsync(cancellationToken));

    // ---- Alcance

    private async Task<IReadOnlyCollection<int>?> MyWarehousesAsync(CancellationToken cancellationToken)
    {
        var current = await scope.RequireAsync(cancellationToken);
        if (current.IsGlobal) return null;

        var own = current.WarehouseId!.Value;
        var main = await db.Warehouses.AsNoTracking().Where(item => item.Id == own)
            .Select(item => item.MainWarehouseId).FirstOrDefaultAsync(cancellationToken);
        return main is { } mainId && mainId != own ? [own, mainId] : [own];
    }

    private async Task EnsureWarehouseAsync(int warehouseId, CancellationToken cancellationToken)
    {
        var mine = await MyWarehousesAsync(cancellationToken);
        if (mine is not null && !mine.Contains(warehouseId))
        {
            throw new ForbiddenException("Solo puedes administrar departamentos de tu sucursal.", "scope.foreign_warehouse");
        }
    }

    /// <summary>El encargado del departamento, o personal con alguno de <paramref name="staffRoles"/> en su sucursal.</summary>
    private async Task EnsureDepartmentAsync(int departmentId, bool allowManager, CancellationToken cancellationToken, string[]? staffRoles = null)
    {
        var department = await departments.FindAsync(departmentId, cancellationToken);
        if (allowManager && department.ManagerUserId == currentUser.Id) return;

        if (currentUser.IsInAnyRole(staffRoles ?? StaffRoles))
        {
            var mine = await MyWarehousesAsync(cancellationToken);
            if (mine is null || mine.Contains(department.WarehouseId)) return;
        }

        throw new ForbiddenException("Este departamento no está a tu cargo ni en tu sucursal.", "department.forbidden");
    }

    private async Task EnsureRequestAsync(int requestId, bool allowManager, CancellationToken cancellationToken)
    {
        var request = await departments.GetRequestAsync(requestId, cancellationToken);
        await EnsureDepartmentAsync(request.DepartmentId, allowManager, cancellationToken, SupplierRoles);
    }
}
