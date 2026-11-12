using System.Diagnostics;
using System.Security.Claims;

namespace Digipac.Errors;

public static class RequestTrace
{
    public const string HeaderName = "X-Trace-Id";

    public const string CorrelationHeaderName = "X-Correlation-Id";

    private const string CorrelationItemKey = "digipac:correlation-id";
    private const int MaxCorrelationLength = 64;

    public static string For(HttpContext context) => Activity.Current?.Id ?? context.TraceIdentifier;

    /// <summary>Se acepta el X-Correlation-Id entrante solo si es seguro (alfanumérico, -, _, .; máx. 64).</summary>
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

    public static string ShortId(string traceId)
    {
        var parts = traceId.Split('-');
        return parts.Length == 4 && parts[1].Length == 32 ? parts[1] : traceId;
    }

    /// <summary>Sin valores sensibles: el token de SignalR viaja como access_token.</summary>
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

        // Los 5xx que no vienen de una excepción (p. ej. un 503 de un servicio) también se registran.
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
