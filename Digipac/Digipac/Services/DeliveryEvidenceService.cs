using System.Security.Cryptography;
using Digipac.Data;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

/// <summary>Dónde viven los archivos de evidencia. En producción, fuera de la web: App_Data/Evidence/{pedido}/.</summary>
public interface IEvidenceStorage
{
    Task SaveAsync(int orderId, string storedFileName, byte[] content, CancellationToken cancellationToken);
    Stream? OpenRead(int orderId, string storedFileName);
    void TryDelete(int orderId, string storedFileName);
}

public sealed class FileSystemEvidenceStorage(IWebHostEnvironment environment) : IEvidenceStorage
{
    private string Folder(int orderId) => Path.Combine(environment.ContentRootPath, "App_Data", "Evidence", orderId.ToString());

    public async Task SaveAsync(int orderId, string storedFileName, byte[] content, CancellationToken cancellationToken)
    {
        var folder = Folder(orderId);
        Directory.CreateDirectory(folder);
        await using var stream = new FileStream(Path.Combine(folder, storedFileName), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await stream.WriteAsync(content, cancellationToken);
    }

    public Stream? OpenRead(int orderId, string storedFileName)
    {
        var path = Path.Combine(Folder(orderId), Path.GetFileName(storedFileName));
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    public void TryDelete(int orderId, string storedFileName)
    {
        try { File.Delete(Path.Combine(Folder(orderId), Path.GetFileName(storedFileName))); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

/// <summary>Datos de captura que envía el dispositivo junto con la foto (todos opcionales).</summary>
public sealed record EvidenceCapture(decimal? Latitude, decimal? Longitude, decimal? AccuracyMeters, DateTime? CapturedAtUtc);

public sealed record EvidenceWaiverResponse(int IncidentId, string Folio, int OrderId, string Reason, DateTime RaisedAtUtc);

/// <summary>
/// Evidencia fotográfica de entrega (Logística avanzada · Etapa 3): valida que el archivo sea de verdad una imagen
/// JPEG/PNG/WebP (por su contenido), con tamaño máximo; guarda huella SHA-256, posición y hora de captura, quién la
/// subió y la carga/parada/consolidado del pedido; rechaza la misma foto en otra entrega (salvo pedidos del mismo
/// consolidado, que son una sola parada). El supervisor puede autorizar cerrar sin foto, con motivo e incidencia.
/// </summary>
public sealed class DeliveryEvidenceService(
    AppDbContext db,
    IEvidenceStorage storage,
    ICurrentUser currentUser,
    IBusinessClock clock,
    INotificationService notifications)
{
    public const long MaxFileSize = 10 * 1024 * 1024;
    public const string Module = "Loads";
    public const string NotificationEntity = "LogisticsIncident";

    private static readonly OrderStatus[] WaivableStatuses = [OrderStatus.InTransit, OrderStatus.ClientValidated];

    public async Task<DeliveryEvidence> UploadAsync(
        int orderId, Stream content, long length, string? fileName, string? evidenceType, string? comments, EvidenceCapture capture,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var order = await db.DeliveryOrders.AsNoTracking().FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
                    ?? throw new NotFoundException("El pedido no existe.", "order.not_found");

        if (length <= 0) throw new BadRequestException("Debes seleccionar una fotografía.", "evidence.file_required");
        if (length > MaxFileSize) throw new BadRequestException("La fotografía no puede superar 10 MB.", "evidence.file_too_large");

        var type = string.IsNullOrWhiteSpace(evidenceType) ? EvidenceTypes.Delivery : evidenceType.Trim();
        if (!EvidenceTypes.All.Contains(type))
        {
            throw new BadRequestException("Tipo de evidencia inválido (Entrega, Material, Firma, Fachada u Otra).", "evidence.invalid_evidence_type");
        }

        ValidateCapture(capture);

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length > MaxFileSize) throw new BadRequestException("La fotografía no puede superar 10 MB.", "evidence.file_too_large");
        var bytes = buffer.ToArray();
        if (bytes.Length == 0) throw new BadRequestException("Debes seleccionar una fotografía.", "evidence.file_required");

        // El Content-Type lo decide el cliente; se valida la firma real del archivo (magic bytes).
        var detected = DetectImageType(bytes)
                       ?? throw new BadRequestException("Solo se permiten fotografías JPG, PNG o WEBP válidas.", "evidence.invalid_type");
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));

        var membership = await ConsolidationService.OpenMembershipAsync(db, [orderId], cancellationToken);
        var consolidationId = membership.TryGetValue(orderId, out var group) ? group : (int?)null;
        await EnsureNotDuplicatedAsync(orderId, hash, consolidationId, cancellationToken);

        var stop = await db.LoadOrders.AsNoTracking()
            .Where(item => item.OrderId == orderId && LoadLifecycleService.ActiveStatuses.Contains(item.Load.Status))
            .OrderByDescending(item => item.LoadId)
            .Select(item => new { item.LoadId, item.Sequence })
            .FirstOrDefaultAsync(cancellationToken);

        var original = Path.GetFileNameWithoutExtension(Path.GetFileName(fileName ?? string.Empty));
        original = string.IsNullOrWhiteSpace(original) ? "evidencia" : original;
        original = original.Length > 200 ? original[..200] : original;
        var storedFileName = $"{Guid.NewGuid():N}{detected.Extension}";
        var note = comments?.Trim();

        var evidence = new DeliveryEvidence
        {
            OrderId = orderId,
            EvidenceType = type,
            OriginalFileName = original + detected.Extension,
            StoredFileName = storedFileName,
            ContentType = detected.ContentType,
            FileSize = bytes.Length,
            Comments = string.IsNullOrEmpty(note) ? null : note[..Math.Min(note.Length, 1000)],
            UploadedByUserId = userId,
            UploadedAtUtc = clock.UtcNow,
            Sha256 = hash,
            Latitude = capture.Latitude is { } lat ? Math.Round(lat, 6) : null,
            Longitude = capture.Longitude is { } lng ? Math.Round(lng, 6) : null,
            AccuracyMeters = capture.AccuracyMeters is { } accuracy ? Math.Round(accuracy, 2) : null,
            DeviceCapturedAtUtc = capture.CapturedAtUtc?.ToUniversalTime(),
            LoadId = stop?.LoadId,
            StopSequence = stop?.Sequence,
            ConsolidationId = consolidationId,
            OrderStatusAtUpload = order.Status.ToString(),
        };

        await storage.SaveAsync(orderId, storedFileName, bytes, cancellationToken);
        db.DeliveryEvidences.Add(evidence);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Sin la fila en BD el archivo quedaría huérfano en disco.
            storage.TryDelete(orderId, storedFileName);
            throw;
        }

        return evidence;
    }

    /// <summary>
    /// El supervisor autoriza cerrar la entrega en curso sin foto: motivo obligatorio y una incidencia abierta que
    /// Logística o Supervisión revisan después. Solo aplica a entregas a domicilio u obra que aún no tienen foto.
    /// </summary>
    public async Task<EvidenceWaiverResponse> WaiveAsync(int orderId, string? reason, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!currentUser.IsInRole(AppRoles.Supervisor))
        {
            throw new ForbiddenException("Solo el supervisor puede autorizar una entrega sin evidencia fotográfica.", "evidence.waiver_role");
        }

        var text = (reason ?? string.Empty).Trim();
        if (text.Length < 10) throw new BadRequestException("Explica por qué no hay foto (mínimo 10 caracteres).", "evidence.waiver_reason_required");

        var order = await db.DeliveryOrders.AsNoTracking().FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
                    ?? throw new NotFoundException("El pedido no existe.", "order.not_found");
        if (!WaivableStatuses.Contains(order.Status))
        {
            throw new BusinessRuleException("Solo se autoriza cerrar sin foto una entrega que está en ruta.", "evidence.waiver_not_in_route");
        }

        var status = await DeliveryEvidencePolicy.EvaluateAsync(db, order, cancellationToken);
        if (!status.Required) throw new ConflictException("La recogida en sucursal no requiere evidencia fotográfica.", "evidence.waiver_not_needed");
        if (status.HasDeliveryPhoto) throw new ConflictException("La entrega ya tiene foto de entrega; no hace falta autorización.", "evidence.waiver_not_needed");
        if (status.WaiverFolio is not null)
        {
            throw new ConflictException($"Esta entrega ya tiene la autorización {status.WaiverFolio}.", "evidence.waiver_exists");
        }

        var load = await db.LoadOrders.AsNoTracking()
            .Where(item => item.OrderId == orderId && LoadLifecycleService.ActiveStatuses.Contains(item.Load.Status))
            .OrderByDescending(item => item.LoadId)
            .Select(item => new { item.LoadId, item.Load.OriginWarehouseId })
            .FirstOrDefaultAsync(cancellationToken);
        var folio = order.ExternalFolio ?? $"#{order.Id}";
        var incident = new LogisticsIncident
        {
            Type = LogisticsIncidentTypes.EvidenceWaived,
            Status = LogisticsIncidentStatus.Open,
            OrderId = order.Id,
            LoadId = load?.LoadId,
            WarehouseId = order.SalesWarehouseId ?? load?.OriginWarehouseId,
            Title = $"Entrega sin foto autorizada · {folio}",
            Description = text.Length <= 1000 ? text : text[..1000],
            RaisedByUserId = userId,
            RaisedAtUtc = clock.UtcNow,
        };
        db.LogisticsIncidents.Add(incident);
        await db.SaveChangesAsync(cancellationToken);

        if (incident.WarehouseId is { } warehouseId)
        {
            await notifications.QueueWarehouseNotificationAsync(warehouseId, [AppRoles.Logistics, AppRoles.Supervisor], Module, NotificationEntity,
                incident.Id, $"Incidencia {incident.Folio}: entrega sin foto", $"{folio}: {incident.Description}",
                $"/routes?incident={incident.Id}", userId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await notifications.PublishPendingAsync(cancellationToken);
        }

        return new EvidenceWaiverResponse(incident.Id, incident.Folio, order.Id, incident.Description, incident.RaisedAtUtc);
    }

    private void ValidateCapture(EvidenceCapture capture)
    {
        if ((capture.Latitude is null) != (capture.Longitude is null))
        {
            throw new BadRequestException("La posición de captura requiere latitud y longitud.", "evidence.invalid_location");
        }

        if (capture.Latitude is not null && !GeoSanity.IsUsable(capture.Latitude, capture.Longitude))
        {
            throw new BadRequestException("La posición de captura no es válida.", "evidence.invalid_location");
        }

        if (capture.AccuracyMeters is { } accuracy && (accuracy <= 0 || accuracy > 100_000))
        {
            throw new BadRequestException("La precisión GPS informada no es válida.", "evidence.invalid_accuracy");
        }

        // La hora del dispositivo puede venir desfasada o de una foto subida tiempo después, pero no del futuro.
        if (capture.CapturedAtUtc is { } captured)
        {
            var utc = captured.ToUniversalTime();
            if (utc > clock.UtcNow.AddMinutes(10) || utc < clock.UtcNow.AddDays(-7))
            {
                throw new BadRequestException("La hora de captura del dispositivo no es válida.", "evidence.invalid_capture_time");
            }
        }
    }

    /// <summary>La misma foto (misma huella) no sirve para dos entregas, salvo pedidos del mismo consolidado.</summary>
    private async Task EnsureNotDuplicatedAsync(int orderId, string hash, int? consolidationId, CancellationToken cancellationToken)
    {
        var others = await db.DeliveryEvidences.AsNoTracking().Where(item => item.Sha256 == hash)
            .Select(item => new { item.OrderId, item.ConsolidationId }).ToListAsync(cancellationToken);
        if (others.Count == 0) return;

        if (others.Any(item => item.OrderId == orderId))
        {
            throw new ConflictException("Esta fotografía ya está registrada en este pedido.", "evidence.duplicate");
        }

        if (consolidationId is not null && others.All(item => item.ConsolidationId == consolidationId)) return;

        var orderIds = others.Select(item => item.OrderId).Distinct().ToList();
        var folios = await db.DeliveryOrders.AsNoTracking().Where(item => orderIds.Contains(item.Id))
            .Select(item => item.ExternalFolio ?? "#" + item.Id).ToListAsync(cancellationToken);
        throw new ConflictException(
            $"Esta fotografía ya se usó como evidencia de {string.Join(", ", folios)}. Toma una foto de esta entrega.",
            "evidence.duplicate");
    }

    public static (string ContentType, string Extension)? DetectImageType(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ("image/jpeg", ".jpg");

        if (header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            return ("image/png", ".png");

        if (header.Length >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
            header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            return ("image/webp", ".webp");

        return null;
    }
}
