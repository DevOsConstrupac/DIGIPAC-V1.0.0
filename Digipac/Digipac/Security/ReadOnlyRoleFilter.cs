using System.Security.Claims;
using Digipac.Errors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Digipac.Security;

/// <summary>Exceptúa del ReadOnlyRoleFilter endpoints que usan POST sin modificar registros operativos. Cada uso debe justificarse.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
public sealed class AllowReadOnlyRolesAttribute(string reason) : Attribute
{
    public string Reason { get; } = reason;
}

/// <summary>Administración y Dirección: cualquier POST/PUT/PATCH/DELETE responde 403, sin importar el [Authorize] del endpoint.</summary>
public sealed class ReadOnlyRoleFilter : IAuthorizationFilter
{
    public const string ErrorCode = "auth.read_only_role";
    public const string Message =
        "Tu rol tiene visibilidad ejecutiva (solo lectura): puedes consultar y descargar reportes, pero no crear, editar ni eliminar registros.";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!IsBlocked(context.HttpContext.Request.Method, context.HttpContext.User, context.ActionDescriptor.EndpointMetadata))
        {
            return;
        }

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Acceso de solo lectura",
            Detail = Message,
            Instance = context.HttpContext.Request.Path,
            Extensions = { ["errorCode"] = ErrorCode, ["message"] = Message }
        };
        RequestTrace.Enrich(problem.Extensions, context.HttpContext);

        context.Result = new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status403Forbidden,
            ContentTypes = { "application/problem+json" }
        };
    }

    public static bool IsBlocked(string method, ClaimsPrincipal user, IEnumerable<object> endpointMetadata)
    {
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method))
        {
            return false;
        }

        if (user.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var isReadOnly = user.FindAll(ClaimTypes.Role).Any(claim => AppRoles.IsReadOnly(claim.Value));
        return isReadOnly && !endpointMetadata.OfType<AllowReadOnlyRolesAttribute>().Any();
    }
}
