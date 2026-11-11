using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LOGAPI_CON.Errors;

namespace LOGAPI_CON.Security;

/// <summary>
/// Acceso tipado al usuario autenticado de la petición en curso.
/// Centraliza la lectura de claims que antes se repetía en cada controlador.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    string? Id { get; }
    string? Username { get; }
    string? Role { get; }

    /// <summary>Id del usuario o <see cref="UnauthorizedAppException"/> si no se puede identificar.</summary>
    string RequireId();

    bool IsInRole(string role);
    bool IsInAnyRole(params string[] roles);
}

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? Id =>
        Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

    public string? Username =>
        Principal?.FindFirstValue(JwtRegisteredClaimNames.UniqueName)
        ?? Principal?.FindFirstValue(ClaimTypes.Name)
        ?? Principal?.Identity?.Name;

    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role);

    public string RequireId()
    {
        var id = Id;
        return string.IsNullOrWhiteSpace(id)
            ? throw new UnauthorizedAppException("No se pudo identificar al usuario autenticado.")
            : id;
    }

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    public bool IsInAnyRole(params string[] roles) => roles.Any(IsInRole);
}
