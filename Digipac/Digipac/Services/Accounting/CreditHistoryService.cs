using System.Security.Cryptography;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Accounting;

/// <summary>Archivo guardado: ruta relativa a App_Data, tamaño y huella SHA-256 (la calcula el servicio).</summary>
public sealed record StoredCreditDocument(string RelativePath, long SizeBytes, string Sha256);

/// <summary>Dónde se guardan los PDF del historial crediticio (App_Data en el servidor; carpeta temporal en pruebas).</summary>
public interface ICreditHistoryFileStore
{
    Task<StoredCreditDocument> SaveAsync(int customerId, Stream content, CancellationToken cancellationToken);
    Stream? Open(string relativePath);
}

/// <summary>App_Data/credit-history/{cliente}/{guid}.pdf: en Docker vive en el volumen de evidencias del backend.</summary>
public sealed class AppDataCreditHistoryFileStore(IWebHostEnvironment environment) : ICreditHistoryFileStore
{
    public const string Folder = "credit-history";

    private string Root => Path.Combine(environment.ContentRootPath, "App_Data");

    public async Task<StoredCreditDocument> SaveAsync(int customerId, Stream content, CancellationToken cancellationToken)
    {
        var relative = Path.Combine(Folder, customerId.ToString(), $"{Guid.NewGuid():N}.pdf");
        var full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using (var file = new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await content.CopyToAsync(file, cancellationToken);
        }

        return new StoredCreditDocument(relative.Replace('\\', '/'), new FileInfo(full).Length, string.Empty);
    }

    public Stream? Open(string relativePath)
    {
        // Nunca se sale de App_Data/credit-history aunque la ruta guardada fuera manipulada.
        var root = Path.GetFullPath(Path.Combine(Root, Folder)) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(Root, relativePath));
        return full.StartsWith(root, StringComparison.Ordinal) && File.Exists(full) ? File.OpenRead(full) : null;
    }
}

/// <summary>
/// Historial crediticio ENTREGADO por el cliente (reporte de buró que él mismo obtuvo, Círculo de Crédito, referencias
/// comerciales o estados de cuenta). Ya no se consulta el buró automáticamente: Contabilidad o Ventas revisan el
/// documento, capturan el score si lo trae (opcional), la deuda mensual externa y su dictamen, y adjuntan el PDF si lo
/// tienen. La evaluación de crédito usa el historial vigente más reciente; la línea la autoriza Dirección.
/// </summary>
public sealed class CreditHistoryService(
    AppDbContext db, IBusinessClock clock, ICurrentUser currentUser, IConfiguration configuration, ICreditHistoryFileStore files,
    ILogger<CreditHistoryService> logger)
{
    public const long MaxAttachmentBytes = 10 * 1024 * 1024;
    public const int MinimumScore = 300;
    public const int MaximumScore = 850;

    /// <summary>Días que un historial revisado respalda evaluaciones (Credit:HistoryValidityDays, por omisión 90).</summary>
    public int ValidityDays => Math.Clamp(configuration.GetValue("Credit:HistoryValidityDays", 90), 1, 730);

    /// <summary>Antigüedad máxima del documento al registrarlo (Credit:HistoryMaxReportAgeDays, por omisión 90).</summary>
    public int MaxReportAgeDays => Math.Clamp(configuration.GetValue("Credit:HistoryMaxReportAgeDays", 90), 1, 730);

    /// <summary>Fecha de negocio (Mérida) con la que se validan las fechas de los documentos.</summary>
    public DateTime Today => clock.Today;

    public static string Label(CreditHistoryDocumentType type) => type switch
    {
        CreditHistoryDocumentType.CustomerReport => "Reporte de Buró de Crédito entregado por el cliente",
        CreditHistoryDocumentType.CirculoReport => "Reporte de Círculo de Crédito entregado por el cliente",
        CreditHistoryDocumentType.CommercialReferences => "Referencias comerciales",
        CreditHistoryDocumentType.BankStatements => "Estados de cuenta bancarios",
        _ => "Otro documento",
    };

    public static string VerdictLabel(CreditHistoryVerdict verdict) => verdict == CreditHistoryVerdict.Favorable ? "Favorable" : "Desfavorable";

    public async Task<CreditHistoryResponse> RecordAsync(
        int customerId, RecordCreditHistoryRequest request, Stream? attachment, string? attachmentName, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var customer = await db.Customers.FirstOrDefaultAsync(item => item.Id == customerId && item.IsActive, cancellationToken)
                       ?? throw new NotFoundException("El cliente no existe o está inactivo.", "customer.not_found");

        if (request.DocumentType is not { } type || !Enum.IsDefined(type))
            throw new BadRequestException("Indica qué documento entregó el cliente.", "credit_history.document_type_required");

        var reference = request.DocumentReference?.Trim() ?? string.Empty;
        if (reference.Length is < 3 or > 100)
            throw new BadRequestException("Captura el folio o referencia del documento (3 a 100 caracteres).", "credit_history.reference_required");

        if (request.ReportDate is not { } reportDate)
            throw new BadRequestException("Indica la fecha del reporte o documento.", "credit_history.report_date_required");
        var today = clock.Today;
        if (reportDate.Date > today)
            throw new BadRequestException("La fecha del documento no puede ser futura.", "credit_history.report_date_future");
        if (reportDate.Date < today.AddDays(-MaxReportAgeDays))
            throw new BusinessRuleException(
                $"El documento tiene más de {MaxReportAgeDays} días; pide al cliente uno reciente.", "credit_history.report_too_old");

        if (request.Score is { } score && score is < MinimumScore or > MaximumScore)
            throw new BadRequestException($"El score debe estar entre {MinimumScore} y {MaximumScore}, o dejarse vacío si el documento no lo trae.",
                "credit_history.score_out_of_range");

        var debt = Math.Round(request.ExternalMonthlyDebt ?? 0m, 2);
        if (debt < 0) throw new BadRequestException("La deuda mensual externa no puede ser negativa.", "credit_history.debt_negative");

        if (request.Verdict is not { } verdict || !Enum.IsDefined(verdict))
            throw new BadRequestException("Indica el dictamen de la revisión (favorable o desfavorable).", "credit_history.verdict_required");

        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        if (notes?.Length > 1000) throw new BadRequestException("Las notas admiten hasta 1000 caracteres.", "credit_history.notes_too_long");
        if (verdict == CreditHistoryVerdict.Unfavorable && (notes?.Length ?? 0) < 10)
            throw new BadRequestException("Explica en las notas por qué el dictamen es desfavorable.", "credit_history.notes_required");

        StoredCreditDocument? stored = null;
        string? originalName = null;
        if (attachment is not null)
        {
            (stored, originalName) = await SaveAttachmentAsync(customer.Id, attachment, attachmentName, cancellationToken);
        }

        var now = clock.UtcNow;
        var review = new CreditHistoryReview
        {
            CustomerId = customer.Id, DocumentType = type, DocumentReference = reference, ReportDate = reportDate.Date, Score = request.Score,
            ExternalMonthlyDebt = debt, Verdict = verdict, Notes = notes, AttachmentPath = stored?.RelativePath, AttachmentFileName = originalName,
            AttachmentSizeBytes = stored?.SizeBytes, AttachmentSha256 = stored?.Sha256, ReviewedByUserId = userId, ReviewedAtUtc = now,
            ExpiresAtUtc = now.AddDays(ValidityDays),
        };
        db.CreditHistoryReviews.Add(review);

        if (request.Score is { } captured)
        {
            customer.LastBureauScore = captured; // Columna «último score» del catálogo de clientes.
            customer.LastBureauAtUtc = now;
        }

        customer.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Historial crediticio {Id} del cliente {CustomerId}: {Type}, score {Score}, dictamen {Verdict}, PDF {HasFile}, por {UserId}",
            review.Id, customer.Id, type, request.Score?.ToString() ?? "sin score", verdict, stored is not null, userId);
        return ToResponse(review, now, null, currentUser.Username);
    }

    public async Task<IReadOnlyList<CreditHistoryResponse>> ListAsync(int customerId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var items = await db.CreditHistoryReviews.AsNoTracking().Where(item => item.CustomerId == customerId)
            .OrderByDescending(item => item.ReviewedAtUtc).ThenByDescending(item => item.Id).Take(50).ToListAsync(cancellationToken);
        var currentId = items.FirstOrDefault(item => IsCurrent(item, now))?.Id;
        var reviewerIds = items.Select(item => item.ReviewedByUserId).Distinct().ToList();
        var usernames = await db.AuthUsers.AsNoTracking().Where(user => reviewerIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.Username, cancellationToken);
        return items.Select(item => ToResponse(item, now, item.Id == currentId, usernames.GetValueOrDefault(item.ReviewedByUserId))).ToList();
    }

    /// <summary>El historial más reciente que sigue vigente (no vencido ni revocado), o null.</summary>
    public Task<CreditHistoryReview?> CurrentAsync(int customerId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        return db.CreditHistoryReviews.AsNoTracking()
            .Where(item => item.CustomerId == customerId && item.RevokedAtUtc == null && item.ExpiresAtUtc > now)
            .OrderByDescending(item => item.ReviewedAtUtc).ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<(Stream Content, string FileName)> OpenAttachmentAsync(int customerId, int reviewId, CancellationToken cancellationToken)
    {
        var review = await db.CreditHistoryReviews.AsNoTracking().FirstOrDefaultAsync(item => item.Id == reviewId && item.CustomerId == customerId, cancellationToken)
                     ?? throw new NotFoundException("El historial crediticio no existe.", "credit_history.not_found");
        if (review.AttachmentPath is null) throw new NotFoundException("Este historial no tiene PDF adjunto.", "credit_history.no_attachment");
        var stream = files.Open(review.AttachmentPath)
                     ?? throw new NotFoundException("El PDF del historial ya no existe en el servidor.", "credit_history.file_missing");
        return (stream, review.AttachmentFileName ?? $"historial-{review.Id}.pdf");
    }

    public static bool IsCurrent(CreditHistoryReview review, DateTime now) => review.RevokedAtUtc is null && review.ExpiresAtUtc > now;

    public static CreditHistoryResponse ToResponse(CreditHistoryReview item, DateTime now, bool? isCurrent = null, string? reviewedByUsername = null) => new(
        item.Id, item.CustomerId, item.DocumentType.ToString(), Label(item.DocumentType), item.DocumentReference, item.ReportDate, item.Score,
        item.Score is { } score ? CreditEvaluationService.ScoreBand(score) : null, item.ExternalMonthlyDebt, item.Verdict.ToString(),
        VerdictLabel(item.Verdict), item.Notes, item.AttachmentPath is not null, item.AttachmentFileName, item.AttachmentSizeBytes,
        item.ReviewedByUserId, item.ReviewedAtUtc, item.ExpiresAtUtc, isCurrent ?? IsCurrent(item, now), reviewedByUsername);

    /// <summary>Solo PDF real (firma %PDF-), hasta 10 MB. Se valida antes de escribir nada en disco.</summary>
    private async Task<(StoredCreditDocument Stored, string OriginalName)> SaveAttachmentAsync(
        int customerId, Stream attachment, string? attachmentName, CancellationToken cancellationToken)
    {
        await using var buffer = new MemoryStream();
        await attachment.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0) throw new BadRequestException("El PDF está vacío.", "credit_history.file_empty");
        if (buffer.Length > MaxAttachmentBytes) throw new BadRequestException("El PDF excede el tamaño máximo de 10 MB.", "credit_history.file_too_large");

        var header = new byte[5];
        buffer.Position = 0;
        _ = await buffer.ReadAsync(header, cancellationToken);
        if (!header.AsSpan().SequenceEqual("%PDF-"u8))
            throw new BadRequestException("El adjunto debe ser un archivo PDF válido.", "credit_history.file_not_pdf");

        // Algunos navegadores envían la ruta completa de Windows; en Linux Path.GetFileName no corta en «\».
        var raw = attachmentName ?? string.Empty;
        var name = raw[(raw.LastIndexOfAny(['/', '\\']) + 1)..].Trim();
        name = string.IsNullOrWhiteSpace(name) ? "historial-crediticio.pdf" : name;
        if (!name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) name += ".pdf";
        if (name.Length > 255) name = name[^255..];

        var sha256 = Convert.ToHexString(SHA256.HashData(buffer.ToArray())).ToLowerInvariant();
        buffer.Position = 0;
        var stored = await files.SaveAsync(customerId, buffer, cancellationToken);
        return (stored with { Sha256 = sha256 }, name);
    }
}
