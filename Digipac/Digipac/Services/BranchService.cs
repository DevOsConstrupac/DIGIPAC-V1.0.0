using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

/// <summary>
/// Gestión centralizada de sucursales (IT, Administración y Dirección): alta y configuración sin tocar la base de
/// datos a mano, y el contexto operativo con el que los roles globales trabajan «dentro» de una sucursal.
/// </summary>
public sealed class BranchService(AppDbContext db, IUserScope scope, IBusinessClock clock, ICurrentUser currentUser, ILogger<BranchService> logger)
{
    public async Task<IReadOnlyList<BranchResponse>> ListAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var query = db.Warehouses.AsNoTracking().Where(item => item.Type == WarehouseTypes.Branch);
        if (!includeInactive) query = query.Where(item => item.IsActive);
        var ids = await query.OrderByDescending(item => item.IsActive).ThenBy(item => item.Name).Select(item => item.Id).ToListAsync(cancellationToken);
        return await ProjectAsync(ids, cancellationToken);
    }

    public async Task<BranchResponse> GetAsync(int id, CancellationToken cancellationToken) =>
        (await ProjectAsync([id], cancellationToken)).FirstOrDefault()
        ?? throw new NotFoundException($"No existe la sucursal #{id}.", "branch.not_found");

    public async Task<BranchResponse> CreateAsync(SaveBranchRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var serie = request.InvoiceSerie.Trim().ToUpperInvariant();
        await EnsureUniqueAsync(null, code, serie, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var branch = new Warehouse { Type = WarehouseTypes.Branch };
        Apply(branch, request, code, serie);
        branch.FolioPrefix = await db.ResolveFolioPrefixAsync(request.FolioPrefix, code, null, null, cancellationToken);
        branch.MainWarehouseId = await ResolveMainWarehouseAsync(request.MainWarehouseId, null, cancellationToken);
        db.Warehouses.Add(branch);

        if (request.CreateMainWarehouse && request.MainWarehouseId is null)
        {
            var warehouseCode = $"{code}-ALM";
            if (await db.Warehouses.AnyAsync(item => item.Code == warehouseCode, cancellationToken))
            {
                throw new ConflictException($"Ya existe un almacén con la clave {warehouseCode}.", "warehouse.duplicate_code");
            }

            var main = new Warehouse
            {
                Code = warehouseCode,
                Name = $"Almacén {branch.Name}",
                Type = WarehouseTypes.Warehouse,
                Address = branch.Address,
                City = branch.City,
                State = branch.State,
                PostalCode = branch.PostalCode,
                Latitude = branch.Latitude,
                Longitude = branch.Longitude,
                Description = $"Almacén principal de la sucursal {code}",
                IsActive = true,
            };
            db.Warehouses.Add(main);
            await db.SaveChangesAsync(cancellationToken);
            branch.MainWarehouseId = main.Id;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Sucursal {Code} (#{Id}) creada por {UserId} con serie {Serie}", code, branch.Id, currentUser.Id, serie);
        return await GetAsync(branch.Id, cancellationToken);
    }

    public async Task<BranchResponse> UpdateAsync(int id, SaveBranchRequest request, CancellationToken cancellationToken)
    {
        var branch = await db.Warehouses.FirstOrDefaultAsync(item => item.Id == id && item.Type == WarehouseTypes.Branch, cancellationToken)
                     ?? throw new NotFoundException($"No existe la sucursal #{id}.", "branch.not_found");
        var code = request.Code.Trim().ToUpperInvariant();
        var serie = request.InvoiceSerie.Trim().ToUpperInvariant();
        await EnsureUniqueAsync(id, code, serie, cancellationToken);

        if (!request.IsActive && branch.IsActive)
        {
            var users = await db.AuthUsers.CountAsync(item => item.WarehouseId == id && item.IsActive, cancellationToken);
            if (users > 0)
            {
                throw new BusinessRuleException($"Reasigna antes a los {users} usuario(s) activos de la sucursal.", "branch.has_users");
            }

            if (await db.CashRegisterCuts.AnyAsync(item => item.WarehouseId == id && item.Status == CashCutStatus.Open, cancellationToken))
            {
                throw new BusinessRuleException("La sucursal tiene un corte de caja abierto: ciérralo antes de desactivarla.", "branch.open_cash_cut");
            }

            if (await db.Loads.AnyAsync(load => load.ReturnWarehouseId == id && load.Status != LoadStatus.Returned && load.Status != LoadStatus.Cancelled, cancellationToken))
            {
                throw new BusinessRuleException("Hay unidades en ruta que deben regresar a esta sucursal.", "warehouse.has_pending_returns");
            }
        }

        Apply(branch, request, code, serie);
        branch.FolioPrefix = await db.ResolveFolioPrefixAsync(request.FolioPrefix, code, id, branch.FolioPrefix, cancellationToken);
        branch.MainWarehouseId = await ResolveMainWarehouseAsync(request.MainWarehouseId, id, cancellationToken) ?? branch.MainWarehouseId;
        if (request.MainWarehouseId is null && !request.CreateMainWarehouse) branch.MainWarehouseId = null;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Sucursales entre las que el usuario puede moverse. Solo los roles globales cambian de contexto.</summary>
    public async Task<BranchContextResponse> ContextAsync(CancellationToken cancellationToken)
    {
        var current = await scope.GetAsync(cancellationToken);
        var global = currentUser.IsInAnyRole([.. AppRoles.GlobalScope]);
        var query = db.Warehouses.AsNoTracking().Where(item => item.Type == WarehouseTypes.Branch && item.IsActive);
        if (!global) query = query.Where(item => item.Id == current.WarehouseId);
        var branches = await query.OrderBy(item => item.Name)
            .Select(item => new BranchContextOption(item.Id, item.Code, item.Name, item.MainWarehouseId ?? item.Id, item.IsActive))
            .ToListAsync(cancellationToken);
        return new BranchContextResponse(global, current.IsGlobal ? null : current.WarehouseId, branches);
    }

    private async Task<List<BranchResponse>> ProjectAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        var todayUtc = Accounting.CfdiService.BusinessDayStartUtc(clock.Today, clock);
        var rows = await db.Warehouses.AsNoTracking().Where(item => ids.Contains(item.Id) && item.Type == WarehouseTypes.Branch)
            .Select(item => new
            {
                Branch = item,
                MainName = db.Warehouses.Where(main => main.Id == item.MainWarehouseId).Select(main => main.Name).FirstOrDefault(),
                Users = db.AuthUsers.Count(user => user.WarehouseId == item.Id && user.IsActive),
                Stock = db.WarehouseStocks.Count(stock => stock.WarehouseId == item.Id && stock.QuantityOnHand > 0),
                Sales = db.DeliveryOrders.Where(order => order.SalesWarehouseId == item.Id && order.PaymentMethod != null &&
                                                         order.Status != OrderStatus.Cancelled && order.CreatedAt >= todayUtc)
                    .Sum(order => (decimal?)(order.Total - order.ReturnedAmount)) ?? 0m,
                OpenCuts = db.CashRegisterCuts.Count(cut => cut.WarehouseId == item.Id && cut.Status == CashCutStatus.Open),
            })
            .ToListAsync(cancellationToken);

        var order = ids.ToList();
        return rows.OrderBy(row => order.IndexOf(row.Branch.Id)).Select(row => new BranchResponse(
            row.Branch.Id, row.Branch.Code, row.Branch.Name, row.Branch.Address, row.Branch.City, row.Branch.State, row.Branch.PostalCode,
            row.Branch.Latitude, row.Branch.Longitude, row.Branch.InvoiceSerie, row.Branch.MainWarehouseId, row.MainName, row.Branch.IsActive,
            row.Users, row.Stock, row.Sales, row.OpenCuts, row.Branch.FolioPrefix)).ToList();
    }

    private async Task EnsureUniqueAsync(int? id, string code, string serie, CancellationToken cancellationToken)
    {
        if (await db.Warehouses.AnyAsync(item => item.Id != id && item.Code == code, cancellationToken))
        {
            throw new ConflictException("Ya existe un almacén o sucursal con esa clave.", "warehouse.duplicate_code");
        }

        if (await db.Warehouses.AnyAsync(item => item.Id != id && item.InvoiceSerie == serie, cancellationToken))
        {
            throw new ConflictException($"La serie fiscal {serie} ya la usa otra sucursal: cada sucursal factura con su propia serie.", "branch.duplicate_serie");
        }
    }

    private async Task<int?> ResolveMainWarehouseAsync(int? mainWarehouseId, int? branchId, CancellationToken cancellationToken)
    {
        if (mainWarehouseId is not { } id) return null;
        if (id == branchId) return null;
        return await db.Warehouses.AnyAsync(item => item.Id == id && item.IsActive, cancellationToken)
            ? id
            : throw new BadRequestException("El almacén principal no existe o está inactivo.", "branch.invalid_main_warehouse");
    }

    private static void Apply(Warehouse branch, SaveBranchRequest request, string code, string serie)
    {
        // Las coordenadas son la salida y el regreso de las unidades: (0,0), fuera de la península o el centro por defecto
        // del mapa producían rutas absurdas.
        if (GeoSanity.Problem(request.Latitude, request.Longitude) is { } problem)
        {
            throw new BadRequestException(
                $"Ubica la sucursal en el mapa (busca la dirección o arrastra el pin): {problem}.", "branch.invalid_coordinates");
        }

        branch.Code = code;
        branch.Name = request.Name.Trim();
        branch.Address = request.Address.Trim();
        branch.City = string.IsNullOrWhiteSpace(request.City) ? null : request.City.Trim();
        branch.State = string.IsNullOrWhiteSpace(request.State) ? null : request.State.Trim();
        branch.PostalCode = string.IsNullOrWhiteSpace(request.PostalCode) ? null : request.PostalCode.Trim();
        branch.Latitude = request.Latitude is { } latitude ? Math.Round(latitude, 8) : null;
        branch.Longitude = request.Longitude is { } longitude ? Math.Round(longitude, 8) : null;
        branch.InvoiceSerie = serie;
        branch.IsActive = request.IsActive;
    }
}
