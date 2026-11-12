using System.Security.Cryptography;
using System.Text;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public interface IIncidentReporter
{
    Task<string?> ReportAsync(IncidentReport report, CancellationToken cancellationToken);
}

/// <summary>Se usa desde un singleton: abre su propio ámbito de DI.</summary>
public sealed class ScopedIncidentReporter(IServiceScopeFactory scopeFactory, ILogger<ScopedIncidentReporter> logger)
    : IIncidentReporter
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task<string?> ReportAsync(IncidentReport report, CancellationToken cancellationToken)
    {
        try
        {
            // Independiente de la petición: si el cliente se desconecta, el incidente se registra igual.
            using var timeout = new CancellationTokenSource(Timeout);
            await using var scope = scopeFactory.CreateAsyncScope();
            var incidents = scope.ServiceProvider.GetRequiredService<SystemIncidentService>();
            return await incidents.RecordAsync(report, timeout.Token);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception,
                "No se pudo registrar el ticket automático del error {CorrelationId} ({Method} {Path}).",
                report.CorrelationId, report.Method, report.Path);
            return null;
        }
    }
}

public sealed class SystemIncidentService(AppDbContext db, IBusinessClock clock, ILogger<SystemIncidentService> logger)
{
    public const int CriticalAfterOccurrences = 10;

    private const int DescriptionMax = 4000;
    private const int StackTraceMax = 2500;

    public async Task<string> RecordAsync(IncidentReport report, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var path = Truncate($"{report.Method} {report.Path}", 300);
        var fingerprint = Fingerprint(report);

        var open = await db.Tickets
            .Where(ticket => ticket.Source == TicketSource.System &&
                             ticket.ErrorFingerprint == fingerprint &&
                             ticket.Status != TicketStatus.Closed && ticket.Status != TicketStatus.Resolved)
            .OrderByDescending(ticket => ticket.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (open is not null)
        {
            open.OccurrenceCount++;
            open.LastOccurredAtUtc = now;
            open.UpdatedAtUtc = now;
            // El último folio es el que puede citar el usuario más reciente; el primero queda en la descripción.
            open.CorrelationId = Truncate(report.CorrelationId, 64);
            open.TraceId = Truncate(report.TraceId, 128);
            if (open.OccurrenceCount >= CriticalAfterOccurrences)
            {
                open.Priority = TicketPriority.Critical;
            }

            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Error {CorrelationId} agrupado en el ticket {TicketCode} ({Count} repeticiones).",
                report.CorrelationId, open.TicketCode, open.OccurrenceCount);
            return open.TicketCode;
        }

        var reporterId = report.UserId is { Length: > 0 } userId &&
                         await db.AuthUsers.AnyAsync(user => user.Id == userId, cancellationToken)
            ? userId
            : null;

        var ticket = new Ticket
        {
            TicketCode = $"TMP-{Guid.NewGuid():N}"[..20],
            Title = Truncate($"Error del sistema: {report.ExceptionType} en {path}", 150),
            Description = BuildDescription(report, path, now),
            Priority = TicketPriority.High,
            Status = TicketStatus.New,
            Category = TicketCategories.Software,
            ReportedByUserId = reporterId,
            Source = TicketSource.System,
            CorrelationId = Truncate(report.CorrelationId, 64),
            TraceId = Truncate(report.TraceId, 128),
            ErrorPath = path,
            ExceptionType = Truncate(report.ExceptionType, 200),
            ErrorFingerprint = fingerprint,
            OccurrenceCount = 1,
            LastOccurredAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);
        ticket.TicketCode = TicketService.FormatCode(ticket.Id);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Ticket automático {TicketCode} creado para el error {CorrelationId} ({Path}).",
            ticket.TicketCode, report.CorrelationId, path);
        return ticket.TicketCode;
    }

    /// <summary>Huella estable: tipo + método + ruta sin ids + primer marco propio, para agrupar el mismo error.</summary>
    public static string Fingerprint(IncidentReport report)
    {
        var route = string.Join('/', report.Path.Split('/')
            .Select(segment => segment.Length > 0 && segment.All(char.IsDigit) ? "{id}" : segment.ToLowerInvariant()));
        var frame = report.StackTrace?
            .Split('\n')
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.Contains("Digipac", StringComparison.Ordinal)) ?? string.Empty;
        // Sin "in archivo:línea" para que una recompilación no cambie la huella.
        var inIndex = frame.IndexOf(" in ", StringComparison.Ordinal);
        if (inIndex > 0) frame = frame[..inIndex];

        var raw = $"{report.ExceptionType}|{report.Method.ToUpperInvariant()}|{route}|{frame}";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)))[..40];
    }

    private string BuildDescription(IncidentReport report, string path, DateTime nowUtc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), clock.TimeZone);
        var builder = new StringBuilder()
            .AppendLine("Ticket generado automáticamente por el manejador global de excepciones.")
            .AppendLine()
            .AppendLine($"Folio de error (correlationId): {report.CorrelationId}")
            .AppendLine($"TraceId (W3C): {report.TraceId}")
            .AppendLine($"Ruta: {path}")
            .AppendLine($"Respuesta: {report.StatusCode} · {report.ErrorCode}")
            .AppendLine($"Excepción: {report.ExceptionType}: {report.Message}")
            .AppendLine($"Usuario: {report.UserId ?? "anónimo"} ({report.UserRole ?? "-"})")
            .AppendLine($"Fecha: {local:yyyy-MM-dd HH:mm:ss} ({clock.TimeZone.Id})");

        if (!string.IsNullOrWhiteSpace(report.StackTrace))
        {
            builder.AppendLine().AppendLine("Traza:").AppendLine(Truncate(report.StackTrace.Trim(), StackTraceMax));
        }

        return Truncate(builder.ToString().TrimEnd(), DescriptionMax);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
