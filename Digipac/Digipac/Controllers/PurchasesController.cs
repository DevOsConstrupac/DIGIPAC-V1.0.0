using System.Security.Claims;
using Digipac.Data;
using Digipac.Errors;
using Digipac.DTOs;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

[ApiController]
[Route("api/purchases")]
[Authorize(Roles = AppRoles.OversightCsv + "," + AppRoles.Purchasing + "," + AppRoles.Inventory + "," + AppRoles.Warehouse)]
public sealed class PurchasesController : ControllerBase
{
    // Administración y Dirección solo consultan (ReadOnlyRoleFilter); ninguna lista de escritura los incluye.
    private const string Approvers = AppRoles.IT + "," + AppRoles.Purchasing;
    private const string Requesters = AppRoles.IT + "," + AppRoles.Purchasing + "," + AppRoles.Inventory;
    private const string Receivers = AppRoles.IT + "," + AppRoles.Warehouse + "," + AppRoles.Inventory;
    /// <summary>El tablero muestra montos comprometidos; Almacén no lo ve.</summary>
    private const string DashboardViewers = AppRoles.OversightCsv + "," + AppRoles.Purchasing + "," + AppRoles.Inventory;

    private readonly AppDbContext _db;
    private readonly PurchaseOrderService _purchases;
    private readonly IUserScope _scope;

    public PurchasesController(AppDbContext db, PurchaseOrderService purchases, IUserScope scope)
    {
        _db = db;
        _purchases = purchases;
        _scope = scope;
    }

    /// <summary>Aislamiento por sucursal: solo se consultan y operan las compras con destino a la sucursal propia.</summary>
    private async Task EnsureScopeAsync(int id, CancellationToken cancellationToken)
    {
        var destination = await _db.PurchaseOrders.AsNoTracking().Where(item => item.Id == id).Select(item => (int?)item.DestinationWarehouseId)
            .FirstOrDefaultAsync(cancellationToken);
        if (destination is not null && !(await _scope.RequireAsync(cancellationToken)).Allows(destination))
        {
            throw new ForbiddenException("La orden de compra pertenece a otra sucursal.", "scope.foreign_warehouse");
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PurchaseOrderResponse>>> GetAll(
        [FromQuery] PurchaseOrderStatus? status, CancellationToken cancellationToken)
    {
        var role = CurrentRole;
        var scope = await _scope.RequireAsync(cancellationToken);
        var orders = await _purchases.ListAsync(status, cancellationToken);
        return Ok(orders
            .Where(order => scope.Allows(order.DestinationWarehouseId))
            .Where(order => RoleDataVisibility.CanSeePurchase(role, order.Status))
            .Select(order => RoleDataVisibility.ForRole(order, role))
            .ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PurchaseOrderResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        await EnsureScopeAsync(id, cancellationToken);
        var order = await _purchases.GetAsync(id, cancellationToken);
        if (!RoleDataVisibility.CanSeePurchase(CurrentRole, order.Status))
        {
            throw new NotFoundException("La orden de compra no existe.", "purchase.not_found");
        }

        return Ok(RoleDataVisibility.ForRole(order, CurrentRole));
    }

    private string? CurrentRole => User.FindFirstValue(ClaimTypes.Role);

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<PurchaseOrderResponse>> Approve(int id, CancellationToken cancellationToken)
    {
        await EnsureScopeAsync(id, cancellationToken);
        return Ok(await _purchases.ApproveAsync(id, cancellationToken));
    }

    [HttpPost("{id:int}/receive")]
    [Authorize(Roles = Receivers)]
    public async Task<ActionResult<PurchaseOrderResponse>> Receive(
        int id, [FromBody] ReceivePurchaseOrderRequest? request, CancellationToken cancellationToken)
    {
        await EnsureScopeAsync(id, cancellationToken);
        return Ok(RoleDataVisibility.ForRole(await _purchases.ReceiveAsync(id, request ?? new ReceivePurchaseOrderRequest(), cancellationToken), CurrentRole));
    }

    [HttpPost("requests")]
    [Authorize(Roles = Requesters)]
    public async Task<ActionResult<PurchaseOrderResponse>> CreateRequest([FromBody] CreatePurchaseRequestRequest request, CancellationToken cancellationToken)
    {
        await _scope.ResolveWarehouseAsync(request.DestinationWarehouseId, cancellationToken);
        var created = await _purchases.CreateRequestAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}/supplier")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<PurchaseOrderResponse>> LinkSupplier(int id, [FromBody] LinkPurchaseSupplierRequest request, CancellationToken cancellationToken)
    {
        await EnsureScopeAsync(id, cancellationToken);
        return Ok(await _purchases.LinkSupplierAsync(id, request.SupplierId, cancellationToken));
    }

    [HttpPost("{id:int}/convert")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<PurchaseOrderResponse>> ConvertToOrder(int id, CancellationToken cancellationToken)
    {
        await EnsureScopeAsync(id, cancellationToken);
        return Ok(await _purchases.ConvertToOrderAsync(id, cancellationToken));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<PurchaseOrderResponse>> Cancel(int id, [FromBody] CancelPurchaseOrderRequest request, CancellationToken cancellationToken)
    {
        await EnsureScopeAsync(id, cancellationToken);
        return Ok(await _purchases.CancelAsync(id, request.Reason, cancellationToken));
    }

    /// <summary>Recepciones (REC) con filtros; aisladas por sucursal y sin costos para Almacén.</summary>
    [HttpGet("receipts")]
    public async Task<ActionResult<IReadOnlyList<PurchaseReceiptResponse>>> GetReceipts(
        [FromQuery] int? purchaseOrderId, [FromQuery] int? supplierId, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        var scope = await _scope.RequireAsync(cancellationToken);
        var receipts = await _purchases.ListReceiptsAsync(purchaseOrderId, supplierId, scope.IsGlobal ? null : scope.WarehouseId ?? -1,
            from, to, cancellationToken);
        return Ok(receipts.Select(receipt => RoleDataVisibility.ForRole(receipt, CurrentRole)).ToList());
    }

    [HttpGet("receipts/{receiptId:int}")]
    public async Task<ActionResult<PurchaseReceiptResponse>> GetReceipt(int receiptId, CancellationToken cancellationToken)
    {
        var receipt = await _purchases.GetReceiptAsync(receiptId, cancellationToken);
        if (!(await _scope.RequireAsync(cancellationToken)).Allows(receipt.WarehouseId))
        {
            throw new ForbiddenException("La recepción pertenece a otra sucursal.", "scope.foreign_warehouse");
        }

        return Ok(RoleDataVisibility.ForRole(receipt, CurrentRole));
    }

    [HttpGet("{id:int}/receipts")]
    public async Task<ActionResult<IReadOnlyList<PurchaseReceiptResponse>>> GetOrderReceipts(int id, CancellationToken cancellationToken)
    {
        await EnsureScopeAsync(id, cancellationToken);
        var receipts = await _purchases.ListReceiptsAsync(id, null, null, null, null, cancellationToken);
        return Ok(receipts.Select(receipt => RoleDataVisibility.ForRole(receipt, CurrentRole)).ToList());
    }

    /// <summary>Historial de costos de un material por proveedor (no lo ve Almacén).</summary>
    [HttpGet("cost-history")]
    [Authorize(Roles = DashboardViewers + "," + AppRoles.Accounting)]
    public async Task<ActionResult<MaterialCostHistoryResponse>> GetCostHistory(
        [FromQuery] int materialId, [FromQuery] int? supplierId, CancellationToken cancellationToken)
    {
        if (materialId <= 0) throw new BadRequestException("Indica el material.", "purchase.material_required");
        var scope = await _scope.RequireAsync(cancellationToken);
        return Ok(await _purchases.CostHistoryAsync(materialId, supplierId, scope.IsGlobal ? null : scope.WarehouseId ?? -1, cancellationToken));
    }

    [HttpGet("dashboard")]
    [Authorize(Roles = DashboardViewers)]
    public async Task<ActionResult<PurchaseDashboardResponse>> GetDashboard(CancellationToken cancellationToken)
    {
        var scope = await _scope.RequireAsync(cancellationToken);
        var query = _db.PurchaseOrders.AsNoTracking();
        if (!scope.IsGlobal) query = query.Where(item => item.DestinationWarehouseId == scope.WarehouseId);
        var orders = await query.ToListAsync(cancellationToken);
        var catalogMaterials = await _db.Materials.AsNoTracking().CountAsync(x => x.IsActive && x.IsPurchasable && !x.IsObsolete, cancellationToken);
        var requests = orders.Count(x => x.Status == PurchaseOrderStatus.Draft);
        var pending = orders.Count(x => x.Status == PurchaseOrderStatus.PendingApproval);
        var active = orders.Count(x => x.Status is PurchaseOrderStatus.Approved or PurchaseOrderStatus.PartiallyReceived);
        var received = orders.Count(x => x.Status == PurchaseOrderStatus.Received);
        var cancelled = orders.Count(x => x.Status == PurchaseOrderStatus.Cancelled);

        return Ok(new PurchaseDashboardResponse(
            orders.Count,
            pending,
            active,
            received,
            cancelled,
            // En MXN: las órdenes en USD se convierten con su tipo de cambio estimado.
            orders.Where(x => x.Status != PurchaseOrderStatus.Cancelled).Sum(x => Math.Round(x.TotalAmount * x.ExchangeRate, 2)),
            catalogMaterials,
            orders.OrderByDescending(x => x.CreatedAtUtc).Take(10).Select(x => new PurchaseDashboardOrderResponse(
                x.Id, x.Folio, x.Status.ToString(), x.TotalAmount, x.CreatedAtUtc)).ToList(),
            requests));
    }
}

public sealed record PurchaseDashboardResponse(
    int TotalOrders,
    int PendingOrders,
    int ActiveOrders,
    int ReceivedOrders,
    int CancelledOrders,
    decimal TotalCommittedAmount,
    int CatalogMaterials,
    IReadOnlyList<PurchaseDashboardOrderResponse> RecentOrders,
    int RequestOrders = 0);

public sealed record PurchaseDashboardOrderResponse(
    int Id,
    string Folio,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAtUtc);
