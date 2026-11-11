using System.Diagnostics;
using System.Security.Claims;

namespace LOGAPI_CON.Errors;

/// <summary>
/// Identificador de correlación de una petición. Es el mismo valor en la respuesta JSON
/// (<c>traceId</c>), en el encabezado <c>X-Trace-Id</c> y en cada línea de la bitácora del servidor.
/// </summary>
/// <remarks>
/// Formato W3C traceparent (<c>00-{trace-id}-{span-id}-{flags}</c>, p. ej. <c>00-568c85a…-…-00</c>),
/// que es el que ASP.NET Core pone por defecto en ProblemDetails. Antes la validación de DTOs usaba
/// <c>HttpContext.TraceIdentifier</c> (otro formato), y el folio mostrado al usuario no se encontraba en los logs.
/// </remarks>
public static class RequestTrace
{
    public const string HeaderName = "X-Trace-Id";

    /// <summary>Folio corto de correlación: se respeta el que mande el cliente o un proxy.</summary>
    public const string CorrelationHeaderName = "X-Correlation-Id";

    private const string CorrelationItemKey = "logapi:correlation-id";
    private const int MaxCorrelationLength = 64;

    public static string For(HttpContext context) => Activity.Current?.Id ?? context.TraceIdentifier;

    /// <summary>
    /// Folio legible para el usuario y soporte: el <c>X-Correlation-Id</c> entrante si es seguro
    /// (alfanumérico, <c>-</c>, <c>_</c>, <c>.</c>; máx. 64), o los 32 hex del trace-id W3C.
    /// Se calcula una vez por petición.
    /// </summary>
    public static string CorrelationIdFor(HttpContext context)
    {
        if (context.Items.TryGetValue(CorrelationItemKey, out var cached) && cached is string existing)
        {
            return existing;
        }

        var inbound = context.Request.Headers[CorrelationHeaderName].ToString().Trim();
        var correlationId = IsSafeCorrelationId(inbound) ? inbound : ShortId(For(context));
        context.Items[CorrelationItemKey] = correlationId;
        return correlationId;
    }

    /// <summary>
    /// Campos estándar de toda respuesta de error: <c>traceId</c>, <c>correlationId</c>, <c>timestamp</c>
    /// (ISO-8601 UTC) y <c>timestampUtc</c> (alias que ya consumía el frontend).
    /// </summary>
    public static void Enrich(IDictionary<string, object?> extensions, HttpContext context, DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        extensions["traceId"] = For(context);
        extensions["correlationId"] = CorrelationIdFor(context);
        extensions["timestamp"] = now;
        extensions["timestampUtc"] = now;
    }

    public static bool IsSafeCorrelationId(string? value) =>
        !string.IsNullOrEmpty(value) &&
        value.Length <= MaxCorrelationLength &&
        value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.');

    /// <summary>Solo el trace-id (32 hex) del traceparent, útil para buscar en la bitácora.</summary>
    public static string ShortId(string traceId)
    {
        var parts = traceId.Split('-');
        return parts.Length == 4 && parts[1].Length == 32 ? parts[1] : traceId;
    }

    /// <summary>Query string sin valores sensibles (el token de SignalR viaja como access_token).</summary>
    public static string SafeQuery(HttpRequest request)
    {
        if (!request.QueryString.HasValue)
        {
            return string.Empty;
        }

        var pairs = request.Query.Select(pair =>
            IsSensitive(pair.Key) ? $"{pair.Key}=***" : $"{pair.Key}={pair.Value}");
        return "?" + string.Join('&', pairs);
    }

    private static bool IsSensitive(string key) =>
        key.Contains("token", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("key", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("password", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("secret", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Primer middleware del pipeline: agrega <c>X-Trace-Id</c> a toda respuesta y abre un ámbito de
/// bitácora (TraceId, usuario, método y ruta) para que cualquier log de la petición —incluido el del
/// <see cref="GlobalExceptionHandler"/>— quede correlacionado.
/// </summary>
public sealed class RequestTracingMiddleware(RequestDelegate next, ILogger<RequestTracingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = RequestTrace.For(context);
        var correlationId = RequestTrace.CorrelationIdFor(context);

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[RequestTrace.HeaderName] = traceId;
            context.Response.Headers[RequestTrace.CorrelationHeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["TraceId"] = traceId,
            ["CorrelationId"] = correlationId,
            ["RequestMethod"] = context.Request.Method,
            ["RequestPath"] = context.Request.Path.Value,
        });

        var watch = Stopwatch.StartNew();
        await next(context);
        watch.Stop();

        // Los 5xx que no vienen de una excepción (p. ej. un servicio que devuelve 503) también quedan registrados.
        if (context.Response.StatusCode >= 500 && !context.Items.ContainsKey(GlobalExceptionHandler.HandledItemKey))
        {
            logger.LogError(
                "Respuesta {StatusCode} sin excepción en {Method} {Path} · CorrelationId {CorrelationId} · TraceId {TraceId} · usuario {UserId} · {ElapsedMs} ms",
                context.Response.StatusCode,
                context.Request.Method,
                context.Request.Path.Value,
                correlationId,
                traceId,
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anónimo",
                watch.ElapsedMilliseconds);
        }
    }
}
