using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

[ApiController]
[Route("api/purchases")]
[Authorize(Roles = AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT + "," + AppRoles.Purchasing + "," + AppRoles.Inventory + "," + AppRoles.Warehouse)]
public sealed class PurchasesController : ControllerBase
{
    private const string Approvers = AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT + "," + AppRoles.Purchasing;
    /// <summary>Quien detecta la necesidad puede levantar la solicitud (también Inventario y Almacén).</summary>
    private const string Requesters = AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT + "," + AppRoles.Purchasing + "," + AppRoles.Inventory + "," + AppRoles.Warehouse;
    private const string Receivers = AppRoles.Administrator + "," + AppRoles.Owner + "," + AppRoles.IT + "," + AppRoles.Warehouse + "," + AppRoles.Inventory;

    private readonly AppDbContext _db;
    private readonly PurchaseOrderService _purchases;

    public PurchasesController(AppDbContext db, PurchaseOrderService purchases)
    {
        _db = db;
        _purchases = purchases;
    }

    /// <summary>Órdenes de compra (las 200 más recientes), opcionalmente filtradas por estatus.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PurchaseOrderResponse>>> GetAll(
        [FromQuery] PurchaseOrderStatus? status, CancellationToken cancellationToken)
        => Ok(await _purchases.ListAsync(status, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PurchaseOrderResponse>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await _purchases.GetAsync(id, cancellationToken));

    /// <summary>Aprueba una orden pendiente (Draft / PendingApproval → Approved).</summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<PurchaseOrderResponse>> Approve(int id, CancellationToken cancellationToken)
        => Ok(await _purchases.ApproveAsync(id, cancellationToken));

    /// <summary>
    /// Recibe material en el almacén destino (total o por líneas). Si la compra nació de una venta,
    /// lo recibido queda reservado para ese pedido.
    /// </summary>
    [HttpPost("{id:int}/receive")]
    [Authorize(Roles = Receivers)]
    public async Task<ActionResult<PurchaseOrderResponse>> Receive(
        int id, [FromBody] ReceivePurchaseOrderRequest? request, CancellationToken cancellationToken)
        => Ok(await _purchases.ReceiveAsync(id, request ?? new ReceivePurchaseOrderRequest(), cancellationToken));

    /// <summary>Nueva solicitud de compra (SOL-…). El proveedor es opcional hasta convertirla.</summary>
    [HttpPost("requests")]
    [Authorize(Roles = Requesters)]
    public async Task<ActionResult<PurchaseOrderResponse>> CreateRequest([FromBody] CreatePurchaseRequestRequest request, CancellationToken cancellationToken)
    {
        var created = await _purchases.CreateRequestAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Vincula o cambia el proveedor de una solicitud u orden pendiente de aprobación.</summary>
    [HttpPut("{id:int}/supplier")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<PurchaseOrderResponse>> LinkSupplier(int id, [FromBody] LinkPurchaseSupplierRequest request, CancellationToken cancellationToken)
        => Ok(await _purchases.LinkSupplierAsync(id, request.SupplierId, cancellationToken));

    /// <summary>Convierte una solicitud en orden de compra (SOL-… → OC-…, pendiente de aprobación).</summary>
    [HttpPost("{id:int}/convert")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<PurchaseOrderResponse>> ConvertToOrder(int id, CancellationToken cancellationToken)
        => Ok(await _purchases.ConvertToOrderAsync(id, cancellationToken));

    /// <summary>Cancela una solicitud u orden sin mercancía recibida.</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Approvers)]
    public async Task<ActionResult<PurchaseOrderResponse>> Cancel(int id, [FromBody] CancelPurchaseOrderRequest request, CancellationToken cancellationToken)
        => Ok(await _purchases.CancelAsync(id, request.Reason, cancellationToken));

    [HttpGet("dashboard")]
    public async Task<ActionResult<PurchaseDashboardResponse>> GetDashboard(CancellationToken cancellationToken)
    {
        var orders = await _db.PurchaseOrders.AsNoTracking().ToListAsync(cancellationToken);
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
            orders.Where(x => x.Status != PurchaseOrderStatus.Cancelled).Sum(x => x.TotalAmount),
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
