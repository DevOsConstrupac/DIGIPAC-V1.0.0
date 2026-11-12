using System.Security.Claims;

namespace Digipac.Security;

public static class RoleHierarchy
{
    public static bool CanAssign(ClaimsPrincipal actor, string role) =>
        actor.IsInRole(AppRoles.IT) && AppRoles.All.Contains(role, StringComparer.Ordinal);
}
