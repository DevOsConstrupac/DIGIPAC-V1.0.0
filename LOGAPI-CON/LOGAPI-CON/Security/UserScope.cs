using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Security;

/// <summary>
/// Alcance de datos del usuario autenticado. Administración, Dirección e IT tienen vista global;
/// cualquier otro rol trabaja solo con su almacén o sucursal (<c>AuthUser.WarehouseId</c>).
/// Un usuario operativo sin sucursal asignada queda bloqueado hasta que IT o Dirección se la asigne.
/// </summary>
public sealed record WarehouseScope(bool IsGlobal, int? WarehouseId)
{
    public static readonly WarehouseScope Global = new(true, null);

    public bool IsUnassigned => !IsGlobal && WarehouseId is null;

    /// <summary>
    /// ¿Puede ver un registro de este almacén? Los registros sin almacén (p. ej. pedidos importados
    /// sin sucursal o unidades de flota compartida) son visibles para cualquier usuario con sucursal.
    /// </summary>
    public bool Allows(int? warehouseId) => IsGlobal || (!IsUnassigned && (warehouseId is null || warehouseId == WarehouseId));
}

public interface IUserScope
{
    Task<WarehouseScope> GetAsync(CancellationToken cancellationToken);

    /// <summary>Igual que <see cref="GetAsync"/> pero rechaza (403 scope.unassigned) a un usuario operativo sin sucursal.</summary>
    Task<WarehouseScope> RequireAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Almacén con el que opera la petición: global → el solicitado; con sucursal → el suyo
    /// (403 scope.foreign_warehouse si pide otro).
    /// </summary>
    Task<int?> ResolveWarehouseAsync(int? requested, CancellationToken cancellationToken);
}

public sealed class UserScope(AppDbContext db, ICurrentUser currentUser) : IUserScope
{
    public const string UnassignedCode = "scope.unassigned";
    private WarehouseScope? _cached;

    public async Task<WarehouseScope> GetAsync(CancellationToken cancellationToken)
    {
        if (_cached is not null)
            return _cached;

        if (currentUser.IsInAnyRole([.. AppRoles.FullAccess]))
            return _cached = WarehouseScope.Global;

        var userId = currentUser.Id;
        var warehouseId = userId is null
            ? null
            : await db.AuthUsers.AsNoTracking().Where(user => user.Id == userId).Select(user => user.WarehouseId).FirstOrDefaultAsync(cancellationToken);

        return _cached = new WarehouseScope(false, warehouseId);
    }

    public async Task<WarehouseScope> RequireAsync(CancellationToken cancellationToken)
    {
        var scope = await GetAsync(cancellationToken);
        return scope.IsUnassigned
            ? throw new ForbiddenException(
                "Tu usuario no tiene un almacén o sucursal asignado. Pide a IT o a Dirección que te lo asignen para empezar a operar.",
                UnassignedCode)
            : scope;
    }

    public async Task<int?> ResolveWarehouseAsync(int? requested, CancellationToken cancellationToken)
    {
        var scope = await RequireAsync(cancellationToken);
        if (scope.IsGlobal)
            return requested;

        if (requested is not null && requested != scope.WarehouseId)
            throw new ForbiddenException("Solo puedes operar con tu almacén o sucursal.", "scope.foreign_warehouse");

        return scope.WarehouseId;
    }
}
