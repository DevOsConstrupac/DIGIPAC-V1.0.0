using System.Security.Claims;

namespace LOGAPI_CON.Security;

/// <summary>
/// Jerarquía de administración de cuentas (una sola regla para alta, cambio de rol y enlaces de restablecimiento):
/// IT gestiona a todos salvo al Dueño; el Dueño a todos salvo Dueño e IT; el Administrador solo roles operativos.
/// </summary>
public static class RoleHierarchy
{
    public static bool CanAssign(ClaimsPrincipal actor, string role)
    {
        if (actor.IsInRole(AppRoles.IT))
            return role != AppRoles.Owner;

        if (actor.IsInRole(AppRoles.Owner))
            return role != AppRoles.Owner && role != AppRoles.IT;

        return actor.IsInRole(AppRoles.Administrator)
            && role != AppRoles.IT
            && role != AppRoles.Administrator
            && role != AppRoles.Owner;
    }
}
