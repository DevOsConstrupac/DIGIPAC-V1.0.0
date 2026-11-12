namespace Digipac.Errors;

public abstract class AppException : Exception
{
    protected AppException(int statusCode, string errorCode, string title, string message)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        Title = title;
    }

    public int StatusCode { get; }

    public string ErrorCode { get; }

    public string Title { get; }
}

public sealed class NotFoundException(string message, string errorCode = "resource.not_found")
    : AppException(StatusCodes.Status404NotFound, errorCode, "Recurso no encontrado", message);

public sealed class ConflictException(string message, string errorCode = "resource.conflict")
    : AppException(StatusCodes.Status409Conflict, errorCode, "Conflicto con el estado actual", message);

public sealed class BusinessRuleException(string message, string errorCode = "business.rule_violation")
    : AppException(StatusCodes.Status422UnprocessableEntity, errorCode, "Regla de negocio no cumplida", message);

public sealed class BadRequestException(string message, string errorCode = "request.invalid")
    : AppException(StatusCodes.Status400BadRequest, errorCode, "Solicitud inválida", message);

public sealed class ForbiddenException(string message, string errorCode = "auth.forbidden")
    : AppException(StatusCodes.Status403Forbidden, errorCode, "Acceso denegado", message);

public sealed class UnauthorizedAppException(string message, string errorCode = "auth.unauthorized")
    : AppException(StatusCodes.Status401Unauthorized, errorCode, "No autenticado", message);

public sealed class ExternalServiceException(string message, string errorCode = "external.unavailable")
    : AppException(StatusCodes.Status502BadGateway, errorCode, "Servicio externo no disponible", message);
