using Digipac.Data;
using Digipac.Errors;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Security;

public sealed record WarehouseScope(bool IsGlobal, int? WarehouseId)
{
    public static readonly WarehouseScope Global = new(true, null);

    public bool IsUnassigned => !IsGlobal && WarehouseId is null;

    /// <summary>Los registros sin almacén (pedidos importados sin sucursal, flota compartida) son visibles para todos.</summary>
    public bool Allows(int? warehouseId) => IsGlobal || (!IsUnassigned && (warehouseId is null || warehouseId == WarehouseId));
}

public interface IUserScope
{
    Task<WarehouseScope> GetAsync(CancellationToken cancellationToken);

    Task<WarehouseScope> RequireAsync(CancellationToken cancellationToken);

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

        if (currentUser.IsInAnyRole([.. AppRoles.Oversight]))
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
