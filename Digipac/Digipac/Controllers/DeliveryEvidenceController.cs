using System.ComponentModel.DataAnnotations;
using Digipac.Data;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services;
using Digipac.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Controllers;

/// <summary>
/// Evidencia fotográfica de entrega. La validación, la huella SHA-256, los metadatos de captura y la regla de
/// duplicados viven en <see cref="DeliveryEvidenceService"/> (Etapa 3); aquí solo se recibe y se entrega el archivo.
/// </summary>
[ApiController]
[Route("api/orders/{orderId:int}/evidence")]
[Authorize(Roles =
    AppRoles.Driver + "," +
    AppRoles.Supervisor + "," +
    AppRoles.Logistics + "," +
    AppRoles.Administrator + "," +
    AppRoles.Direction + "," +
    AppRoles.IT + "," +
    AppRoles.Sales)]
public sealed class DeliveryEvidenceController(
    AppDbContext db,
    DeliveryEvidenceService evidence,
    IEvidenceStorage storage,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeliveryEvidence>>> GetAll(int orderId, CancellationToken cancellationToken)
    {
        if (!await db.DeliveryOrders.AnyAsync(order => order.Id == orderId, cancellationToken))
        {
            throw new NotFoundException("El pedido no existe.", "order.not_found");
        }

        await EnsureDriverOwnsOrderAsync(orderId, cancellationToken);
        return Ok(await db.DeliveryEvidences.AsNoTracking()
            .Where(item => item.OrderId == orderId)
            .OrderByDescending(item => item.UploadedAtUtc)
            .ToListAsync(cancellationToken));
    }

    [HttpPost]
    [RequestSizeLimit(DeliveryEvidenceService.MaxFileSize + 1024 * 1024)] // margen para el envoltorio multipart
    public async Task<ActionResult<DeliveryEvidence>> Upload(
        int orderId,
        IFormFile file,
        [FromForm] string? evidenceType,
        [FromForm] string? comments,
        [FromForm] decimal? latitude,
        [FromForm] decimal? longitude,
        [FromForm] decimal? accuracyMeters,
        [FromForm] DateTime? capturedAt,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new BadRequestException("Debes seleccionar una fotografía.", "evidence.file_required");
        }

        await EnsureDriverOwnsOrderAsync(orderId, cancellationToken);
        await using var content = file.OpenReadStream();
        var saved = await evidence.UploadAsync(orderId, content, file.Length, file.FileName, evidenceType, comments,
            new EvidenceCapture(latitude, longitude, accuracyMeters, capturedAt), cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { orderId }, saved);
    }

    /// <summary>El supervisor autoriza cerrar la entrega en curso sin foto (motivo obligatorio, levanta incidencia).</summary>
    [HttpPost("waiver")]
    [Authorize(Roles = AppRoles.Supervisor)]
    public Task<EvidenceWaiverResponse> Waive(int orderId, [FromBody] EvidenceWaiverRequest request, CancellationToken cancellationToken) =>
        evidence.WaiveAsync(orderId, request.Reason, cancellationToken);

    [HttpGet("{evidenceId:int}/file")]
    public async Task<IActionResult> Download(int orderId, int evidenceId, CancellationToken cancellationToken)
    {
        var item = await db.DeliveryEvidences.AsNoTracking()
                       .FirstOrDefaultAsync(row => row.Id == evidenceId && row.OrderId == orderId, cancellationToken)
                   ?? throw new NotFoundException("La evidencia no existe.", "evidence.not_found");

        await EnsureDriverOwnsOrderAsync(orderId, cancellationToken);
        var stream = storage.OpenRead(orderId, item.StoredFileName)
                     ?? throw new NotFoundException("El archivo de la evidencia ya no existe en el servidor.", "evidence.file_missing");
        return File(stream, item.ContentType, item.OriginalFileName);
    }

    /// <summary>Un chofer solo ve y sube evidencias de los pedidos de su propia carga.</summary>
    private async Task EnsureDriverOwnsOrderAsync(int orderId, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(AppRoles.Driver))
        {
            return;
        }

        var driverId = await db.LoadOrders.AsNoTracking()
            .Where(item => item.OrderId == orderId && LoadLifecycleService.ActiveStatuses.Contains(item.Load.Status))
            .OrderByDescending(item => item.LoadId)
            .Select(item => item.Load.DriverUserId)
            .FirstOrDefaultAsync(cancellationToken);

        if (driverId is not null && driverId != currentUser.Id)
        {
            throw new ForbiddenException("Este pedido pertenece a la carga de otro chofer.", "evidence.not_your_load");
        }
    }
}

public sealed class EvidenceWaiverRequest
{
    [Required(ErrorMessage = "Explica por qué no hay foto."), MinLength(10, ErrorMessage = "Explica por qué no hay foto (mínimo 10 caracteres)."), MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;
}
