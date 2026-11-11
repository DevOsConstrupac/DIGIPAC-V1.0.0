using System.Data.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Services;

namespace LOGAPI_CON.Errors;

/// <summary>
/// Punto único de traducción de excepciones a respuestas HTTP.
/// Nunca expone stack traces ni mensajes internos de SQL/infraestructura al cliente;
/// siempre incluye <c>traceId</c> (formato W3C <c>00-…</c>, ver <see cref="RequestTrace"/>) para correlacionar
/// con la bitácora del servidor, donde cada error queda registrado con ese mismo folio, el usuario,
/// la ruta, el código de error y la excepción completa.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger,
    IIncidentReporter? incidentReporter = null,
    IErrorLogWriter? errorLog = null) : IExceptionHandler
{
    /// <summary>Extensión del ProblemDetails con el folio del ticket de IT abierto automáticamente.</summary>
    public const string IncidentTicketExtension = "incidentTicket";

    /// <summary>Marca en <c>HttpContext.Items</c> de que la respuesta de error ya se registró aquí.</summary>
    public const string HandledItemKey = "logapi:exception-handled";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, code, title, detail, logLevel) = Classify(exception, httpContext);
        var traceId = RequestTrace.For(httpContext);
        var correlationId = RequestTrace.CorrelationIdFor(httpContext);
        var root = exception.GetBaseException();
        httpContext.Items[HandledItemKey] = true;

        // Bitácora detallada: el folio que ve el usuario (traceId) basta para encontrar esta línea.
        logger.Log(
            logLevel,
            exception,
            "Error {ErrorCode} ({StatusCode}) · CorrelationId {CorrelationId} · TraceId {TraceId} · {Method} {Path}{Query} · usuario {UserId} ({UserRole}) · " +
            "{ExceptionType}: {RootMessage}",
            code,
            status,
            correlationId,
            traceId,
            httpContext.Request.Method,
            httpContext.Request.Path.Value,
            RequestTrace.SafeQuery(httpContext.Request),
            httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anónimo",
            httpContext.User.FindFirstValue(ClaimTypes.Role) ?? "-",
            root.GetType().Name,
            root.Message);

        // Error inesperado (500): se abre o se suma a un ticket de IT para que soporte lo atienda sin esperar
        // a que el usuario lo reporte. Los errores de negocio (4xx) y de servicios externos (502/503) no generan ticket.
        string? incidentTicket = null;
        if (status == StatusCodes.Status500InternalServerError && incidentReporter is not null)
        {
            incidentTicket = await incidentReporter.ReportAsync(new IncidentReport(
                correlationId,
                traceId,
                httpContext.Request.Method,
                httpContext.Request.Path.Value ?? "/",
                code,
                status,
                root.GetType().FullName ?? root.GetType().Name,
                root.Message,
                exception.ToString(),
                httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier),
                httpContext.User.FindFirstValue(ClaimTypes.Role)), cancellationToken);
        }

        // Bitácora técnica (Health Dashboard): todo error de servidor, incluidos los servicios externos caídos (502/503).
        if (status >= StatusCodes.Status500InternalServerError && errorLog is not null)
        {
            await errorLog.WriteAsync(new ErrorLogInput(
                ErrorSources.Api,
                $"{httpContext.Request.Method} {httpContext.Request.Path.Value}",
                root.Message,
                root.GetType().FullName,
                exception.ToString(),
                correlationId,
                ErrorLogService.ApiVersion,
                httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier),
                httpContext.User.FindFirstValue("unique_name") ?? httpContext.User.Identity?.Name,
                httpContext.Request.Headers.UserAgent.ToString(),
                $"{httpContext.Request.Path}{RequestTrace.SafeQuery(httpContext.Request)}",
                status));
        }

        if (httpContext.Response.HasStarted)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.io/{status}",
            Instance = httpContext.Request.Path
        };

        problem.Extensions["errorCode"] = code;
        // Compatibilidad con el frontend existente, que lee "message".
        problem.Extensions["message"] = detail;
        RequestTrace.Enrich(problem.Extensions, httpContext);
        if (incidentTicket is not null)
        {
            problem.Extensions[IncidentTicketExtension] = incidentTicket;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static (int Status, string Code, string Title, string Detail, LogLevel Level) Classify(
        Exception exception,
        HttpContext context)
    {
        switch (exception)
        {
            case AppException app:
                return (app.StatusCode, app.ErrorCode, app.Title, app.Message,
                    app.StatusCode >= 500 ? LogLevel.Error : LogLevel.Information);

            case DbUpdateConcurrencyException:
                return (StatusCodes.Status409Conflict, "data.concurrency_conflict",
                    "Conflicto de concurrencia",
                    "Otro usuario modificó este registro mientras lo editabas. Recarga la información e inténtalo de nuevo.",
                    LogLevel.Warning);

            case DbUpdateException { InnerException: SqlException sql }:
                return ClassifySql(sql);

            case SqlException sql:
                return ClassifySql(sql);

            case OperationCanceledException when context.RequestAborted.IsCancellationRequested:
                return (499, "request.cancelled", "Solicitud cancelada",
                    "La solicitud fue cancelada por el cliente.", LogLevel.Debug);

            case TimeoutException or DbException:
                return (StatusCodes.Status503ServiceUnavailable, "data.unavailable",
                    "Servicio temporalmente no disponible",
                    "No fue posible acceder a la base de datos. Inténtalo en unos momentos.",
                    LogLevel.Error);

            case BadHttpRequestException bad:
                return (bad.StatusCode, "request.malformed", "Solicitud inválida",
                    "La solicitud no tiene un formato válido o excede el tamaño permitido.",
                    LogLevel.Information);

            case ArgumentException arg:
                // Validaciones de repositorios/servicios: el mensaje es de negocio, sin nombre de parámetro.
                return (StatusCodes.Status400BadRequest, "request.invalid_argument", "Solicitud inválida",
                    StripParamName(arg), LogLevel.Information);

            case InvalidDataException:
                return (StatusCodes.Status400BadRequest, "file.invalid", "Archivo inválido",
                    "El archivo no tiene el formato esperado.", LogLevel.Information);

            case HttpRequestException:
                return (StatusCodes.Status502BadGateway, "external.unavailable",
                    "Servicio externo no disponible",
                    "Un servicio externo no respondió. Inténtalo más tarde.", LogLevel.Warning);

            default:
                return (StatusCodes.Status500InternalServerError, "server.unexpected",
                    "Error interno",
                    "Ocurrió un error inesperado. Si persiste, comparte el folio (correlationId) con soporte.",
                    LogLevel.Error);
        }
    }

    private static (int, string, string, string, LogLevel) ClassifySql(SqlException sql) => sql.Number switch
    {
        2601 or 2627 => (StatusCodes.Status409Conflict, "data.duplicate", "Registro duplicado",
            "Ya existe un registro con esos datos únicos.", LogLevel.Information),
        547 => (StatusCodes.Status409Conflict, "data.reference_violation", "Referencia inválida",
            "La operación hace referencia a un registro inexistente o que está en uso.", LogLevel.Information),
        1205 => (StatusCodes.Status409Conflict, "data.deadlock", "Operación en conflicto",
            "La operación chocó con otra en curso. Inténtalo de nuevo.", LogLevel.Warning),
        -2 => (StatusCodes.Status503ServiceUnavailable, "data.timeout", "Tiempo de espera agotado",
            "La base de datos tardó demasiado en responder. Inténtalo de nuevo.", LogLevel.Error),
        _ => (StatusCodes.Status500InternalServerError, "data.error", "Error de datos",
            "Ocurrió un error al guardar la información.", LogLevel.Error)
    };

    private static string StripParamName(ArgumentException exception)
    {
        var message = exception.Message;
        var index = message.IndexOf(" (Parameter", StringComparison.Ordinal);
        return index > 0 ? message[..index] : message;
    }
}
