using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using LOGAPI_CON.Data;
using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>Origen técnico del error registrado en el Health Dashboard.</summary>
public static class ErrorSources
{
    public const string Api = "Api";               // excepción no controlada o servicio externo caído en la API
    public const string Ui = "Ui";                 // excepción de la interfaz (Angular)
    public const string Realtime = "Realtime";     // desconexión de SignalR (servidor o navegador)
    public const string Network = "Network";       // el navegador no alcanzó la API (sin conexión, CORS, caída)

    public static readonly IReadOnlySet<string> All = new HashSet<string>([Api, Ui, Realtime, Network], StringComparer.OrdinalIgnoreCase);
}

public sealed record ErrorLogInput(
    string Source,
    string Location,
    string Message,
    string? ExceptionType,
    string? StackTrace,
    string? CorrelationId,
    string? AppVersion,
    string? UserId,
    string? Username,
    string? UserAgent,
    string? Url,
    int? StatusCode);

public sealed record ErrorLogItem(
    long Id,
    DateTime OccurredAtUtc,
    DateTime LastOccurredAtUtc,
    int OccurrenceCount,
    string Source,
    string Location,
    string Message,
    string? ExceptionType,
    string? StackTrace,
    string? CorrelationId,
    string AppVersion,
    string? Username,
    string? Url,
    int? StatusCode);

public sealed record ErrorLogPage(IReadOnlyList<ErrorLogItem> Items, int Total, int Page, int PageSize, IReadOnlyDictionary<string, int> Last24hBySource);

/// <summary>
/// Bitácora técnica para el desarrollador: cada error lleva hora exacta, ubicación (endpoint, servicio o
/// componente), CorrelationId, stack trace y versión de la aplicación. Las repeticiones del mismo error
/// (misma huella) dentro de una hora se agrupan sumando el contador, para no inundar la tabla.
/// </summary>
public sealed class ErrorLogService(AppDbContext db, IBusinessClock clock)
{
    public const int StackTraceMax = 8000;
    public const int MessageMax = 2000;
    private static readonly TimeSpan GroupWindow = TimeSpan.FromHours(1);

    /// <summary>Versión de la API (InformationalVersion del ensamblado, sin el hash de compilación).</summary>
    public static readonly string ApiVersion =
        (typeof(ErrorLogService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];

    public async Task<long> RecordAsync(ErrorLogInput input, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var source = ErrorSources.All.FirstOrDefault(item => item.Equals(input.Source, StringComparison.OrdinalIgnoreCase)) ?? ErrorSources.Ui;
        var location = Truncate(input.Location, 300) ?? "desconocido";
        var message = Truncate(input.Message, MessageMax) ?? "(sin mensaje)";
        var version = Truncate(input.AppVersion, 40) ?? ApiVersion;
        var fingerprint = Fingerprint(source, location, input.ExceptionType, message, version);
        var since = now - GroupWindow;

        var open = await db.ErrorLogs
            .Where(item => item.Fingerprint == fingerprint && item.LastOccurredAtUtc >= since)
            .OrderByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (open is not null)
        {
            open.OccurrenceCount++;
            open.LastOccurredAtUtc = now;
            open.CorrelationId = Truncate(input.CorrelationId, 64) ?? open.CorrelationId; // el más reciente es el que el usuario cita
            await db.SaveChangesAsync(cancellationToken);
            return open.Id;
        }

        var entry = new ErrorLogEntry
        {
            OccurredAtUtc = now,
            LastOccurredAtUtc = now,
            OccurrenceCount = 1,
            Source = source,
            Location = location,
            Message = message,
            ExceptionType = Truncate(input.ExceptionType, 200),
            StackTrace = Truncate(input.StackTrace, StackTraceMax),
            CorrelationId = Truncate(input.CorrelationId, 64),
            AppVersion = version,
            UserId = Truncate(input.UserId, 50),
            Username = Truncate(input.Username, 50),
            UserAgent = Truncate(input.UserAgent, 300),
            Url = Truncate(input.Url, 500),
            StatusCode = input.StatusCode,
            Fingerprint = fingerprint,
        };

        db.ErrorLogs.Add(entry);
        await db.SaveChangesAsync(cancellationToken);
        return entry.Id;
    }

    public async Task<ErrorLogPage> ListAsync(string? source, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 200);
        var query = db.ErrorLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(source))
            query = query.Where(item => item.Source == source);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Message.Contains(term) || item.Location.Contains(term) ||
                                        (item.CorrelationId != null && item.CorrelationId.Contains(term)) ||
                                        (item.ExceptionType != null && item.ExceptionType.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(item => item.LastOccurredAtUtc).ThenByDescending(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new ErrorLogItem(item.Id, item.OccurredAtUtc, item.LastOccurredAtUtc, item.OccurrenceCount, item.Source,
                item.Location, item.Message, item.ExceptionType, item.StackTrace, item.CorrelationId, item.AppVersion, item.Username,
                item.Url, item.StatusCode))
            .ToListAsync(cancellationToken);

        var dayAgo = clock.UtcNow.AddDays(-1);
        var bySource = await db.ErrorLogs.AsNoTracking().Where(item => item.LastOccurredAtUtc >= dayAgo)
            .GroupBy(item => item.Source)
            .Select(group => new { group.Key, Count = group.Sum(item => item.OccurrenceCount) })
            .ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);

        return new ErrorLogPage(rows, total, page, pageSize, bySource);
    }

    private static string Fingerprint(string source, string location, string? type, string message, string version)
    {
        // Sin dígitos: ids, tiempos y números de línea variables no separan el mismo error en filas distintas.
        var normalized = new string($"{source}|{location}|{type}|{message}|{version}".Where(ch => !char.IsDigit(ch)).ToArray());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..40];
    }

    private static string? Truncate(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= max ? trimmed : trimmed[..max];
    }
}

/// <summary>Escritura desde singletons (manejador global, hub): ámbito propio y nunca lanza.</summary>
public interface IErrorLogWriter
{
    Task WriteAsync(ErrorLogInput input);
}

public sealed class ScopedErrorLogWriter(IServiceScopeFactory scopeFactory, ILogger<ScopedErrorLogWriter> logger) : IErrorLogWriter
{
    public async Task WriteAsync(ErrorLogInput input)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ErrorLogService>().RecordAsync(input, timeout.Token);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "No se pudo registrar el error en la bitácora técnica ({Location}).", input.Location);
        }
    }
}
