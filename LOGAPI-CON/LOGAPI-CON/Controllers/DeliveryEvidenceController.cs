using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using LOGAPI_CON.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Controllers;

[ApiController]
[Route("api/orders/{orderId:int}/evidence")]
[Authorize(Roles =
    AppRoles.Driver + "," +
    AppRoles.Supervisor + "," +
    AppRoles.Logistics + "," +
    AppRoles.Administrator + "," +
    AppRoles.Owner + "," +
    AppRoles.IT + "," +
    AppRoles.Sales)]
public sealed class DeliveryEvidenceController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _environment;
    private readonly ICurrentUser _currentUser;

    private const long MaxFileSize = 10 * 1024 * 1024;

    public DeliveryEvidenceController(
        AppDbContext db,
        IWebHostEnvironment environment,
        ICurrentUser currentUser)
    {
        _db = db;
        _environment = environment;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeliveryEvidence>>>
        GetAll(
            int orderId,
            CancellationToken cancellationToken)
    {
        var exists = await _db.DeliveryOrders
            .AnyAsync(
                order => order.Id == orderId,
                cancellationToken);

        if (!exists)
        {
            throw new NotFoundException("El pedido no existe.", "order.not_found");
        }

        var evidence = await _db.DeliveryEvidences
            .AsNoTracking()
            .Where(item => item.OrderId == orderId)
            .OrderByDescending(item => item.UploadedAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(evidence);
    }

    [HttpPost]
    [RequestSizeLimit(MaxFileSize + 1024 * 1024)] // margen para el envoltorio multipart
    public async Task<ActionResult<DeliveryEvidence>> Upload(
        int orderId,
        IFormFile file,
        [FromForm] string? evidenceType,
        [FromForm] string? comments,
        CancellationToken cancellationToken)
    {
        var order = await _db.DeliveryOrders
            .FirstOrDefaultAsync(
                item => item.Id == orderId,
                cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("El pedido no existe.", "order.not_found");
        }

        if (file is null || file.Length == 0)
        {
            throw new BadRequestException("Debes seleccionar una fotografía.", "evidence.file_required");
        }

        if (file.Length > MaxFileSize)
        {
            throw new BadRequestException("La fotografía no puede superar 10 MB.", "evidence.file_too_large");
        }

        // El Content-Type lo decide el cliente: se valida la firma real del archivo (magic bytes).
        var detected = await DetectImageTypeAsync(file, cancellationToken);

        if (detected is null)
        {
            throw new BadRequestException("Solo se permiten fotografías JPG, PNG o WEBP válidas.", "evidence.invalid_type");
        }

        var userId = _currentUser.RequireId();
        await EnsureDriverOwnsOrderAsync(orderId, cancellationToken);

        var folder = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "Evidence",
            orderId.ToString());

        Directory.CreateDirectory(folder);

        var storedFileName = $"{Guid.NewGuid():N}{detected.Value.Extension}";
        var fullPath = Path.Combine(folder, storedFileName);

        await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var originalName = Path.GetFileNameWithoutExtension(Path.GetFileName(file.FileName));
        originalName = string.IsNullOrWhiteSpace(originalName) ? "evidencia" : originalName;
        originalName = originalName.Length > 200 ? originalName[..200] : originalName;

        var evidence = new DeliveryEvidence
        {
            OrderId = orderId,
            EvidenceType =
                string.IsNullOrWhiteSpace(evidenceType)
                    ? "Delivery"
                    : evidenceType.Trim()[..Math.Min(evidenceType.Trim().Length, 50)],
            OriginalFileName = originalName + detected.Value.Extension,
            StoredFileName = storedFileName,
            ContentType = detected.Value.ContentType,
            FileSize = file.Length,
            Comments = string.IsNullOrWhiteSpace(comments)
                ? null
                : comments.Trim()[..Math.Min(comments.Trim().Length, 1000)],
            UploadedByUserId = userId,
            UploadedAtUtc = DateTime.UtcNow
        };

        _db.DeliveryEvidences.Add(evidence);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Sin registro en BD el archivo quedaría huérfano en disco.
            TryDelete(fullPath);
            throw;
        }

        return CreatedAtAction(
            nameof(GetAll),
            new { orderId },
            evidence);
    }

    [HttpGet("{evidenceId:int}/file")]
    public async Task<IActionResult> Download(
        int orderId,
        int evidenceId,
        CancellationToken cancellationToken)
    {
        var evidence = await _db.DeliveryEvidences
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item =>
                    item.Id == evidenceId &&
                    item.OrderId == orderId,
                cancellationToken);

        if (evidence is null)
        {
            throw new NotFoundException("La evidencia no existe.", "evidence.not_found");
        }

        var path = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "Evidence",
            orderId.ToString(),
            evidence.StoredFileName);

        if (!System.IO.File.Exists(path))
        {
            throw new NotFoundException("El archivo de la evidencia ya no existe en el servidor.", "evidence.file_missing");
        }

        var stream = System.IO.File.OpenRead(path);

        return File(
            stream,
            evidence.ContentType,
            evidence.OriginalFileName);
    }

    private async Task EnsureDriverOwnsOrderAsync(int orderId, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(AppRoles.Driver))
        {
            return;
        }

        var driverId = await _db.LoadOrders.AsNoTracking()
            .Where(item => item.OrderId == orderId && LoadLifecycleService.ActiveStatuses.Contains(item.Load.Status))
            .OrderByDescending(item => item.LoadId)
            .Select(item => item.Load.DriverUserId)
            .FirstOrDefaultAsync(cancellationToken);

        if (driverId is not null && driverId != _currentUser.Id)
        {
            throw new ForbiddenException("Este pedido pertenece a la carga de otro chofer.", "evidence.not_your_load");
        }
    }

    private static async Task<(string ContentType, string Extension)?> DetectImageTypeAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);

        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ("image/jpeg", ".jpg");

        if (read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            return ("image/png", ".png");

        if (read >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
            header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            return ("image/webp", ".webp");

        return null;
    }

    private static void TryDelete(string path)
    {
        try
        {
            System.IO.File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
