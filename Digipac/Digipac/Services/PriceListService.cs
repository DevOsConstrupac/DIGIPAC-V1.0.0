using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public sealed class PriceListService(AppDbContext db, ICurrentUser currentUser, IBusinessClock clock)
{
    public async Task<IReadOnlyList<PriceListSummary>> ListAsync(
        string? search, int? warehouseId, int? customerId, bool includeInactive, CancellationToken cancellationToken)
    {
        var query = db.PriceLists.AsNoTracking();

        if (!includeInactive) query = query.Where(item => item.IsActive);
        if (warehouseId is { } warehouse) query = query.Where(item => item.WarehouseId == warehouse);
        if (customerId is { } customer) query = query.Where(item => item.CustomerId == customer);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Code.Contains(term) || item.Name.Contains(term) ||
                                        (item.SeasonName != null && item.SeasonName.Contains(term)));
        }

        return await ProjectSummaries(query.OrderByDescending(item => item.IsActive).ThenBy(item => item.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<PriceListDetail> GetAsync(int id, CancellationToken cancellationToken)
    {
        var summary = await ProjectSummaries(db.PriceLists.AsNoTracking().Where(item => item.Id == id))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("La lista de precios no existe.", "price_list.not_found");

        var header = await db.PriceLists.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new { item.Description, item.RowVersion, item.CreatedAtUtc, item.UpdatedAtUtc })
            .FirstAsync(cancellationToken);

        // Ordenar sobre columnas antes de proyectar: EF no traduce a SQL un OrderBy sobre un record posicional.
        var items = await db.PriceListItems.AsNoTracking()
            .Where(item => item.PriceListId == id)
            .Join(db.Materials, item => item.MaterialId, material => material.Id, (item, material) => new { item, material })
            .OrderBy(row => row.material.Description).ThenBy(row => row.item.MinQuantity).ThenBy(row => row.item.Id)
            .Select(row => new PriceListItemResponse(
                row.item.Id, row.item.MaterialId, row.material.SourceKey, row.material.Description, row.material.UnitOfMeasure,
                row.item.UnitPrice, row.item.MinQuantity, row.material.SuggestedPrice))
            .ToListAsync(cancellationToken);

        return new PriceListDetail(summary, header.Description, Convert.ToBase64String(header.RowVersion),
            header.CreatedAtUtc, header.UpdatedAtUtc, items);
    }

    public async Task<PriceListDetail> CreateAsync(SavePriceListRequest request, CancellationToken cancellationToken)
    {
        var list = new PriceList { CreatedByUserId = currentUser.RequireId(), CreatedAtUtc = clock.UtcNow };
        await ApplyAsync(list, request, isNew: true, cancellationToken);

        db.PriceLists.Add(list);
        await db.SaveChangesAsync(cancellationToken);

        db.ChangeTracker.Clear();
        return await GetAsync(list.Id, cancellationToken);
    }

    public async Task<PriceListDetail> UpdateAsync(int id, SavePriceListRequest request, CancellationToken cancellationToken)
    {
        var list = await db.PriceLists.Include(item => item.Items).FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new NotFoundException("La lista de precios no existe.", "price_list.not_found");

        if (!string.IsNullOrWhiteSpace(request.RowVersion))
        {
            try
            {
                db.Entry(list).Property(item => item.RowVersion).OriginalValue = Convert.FromBase64String(request.RowVersion);
            }
            catch (FormatException)
            {
                throw new BadRequestException("La versión de la lista no es válida. Recarga la página.", "price_list.invalid_row_version");
            }
        }

        await ApplyAsync(list, request, isNew: false, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    public async Task<PriceQuote> QuoteAsync(
        int materialId, decimal quantity, int? warehouseId, int? customerId, DateTime? date, CancellationToken cancellationToken)
    {
        if (quantity <= 0)
        {
            throw new BadRequestException("La cantidad a cotizar debe ser mayor a cero.", "price_list.invalid_quantity");
        }

        var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(item => item.Id == materialId, cancellationToken)
            ?? throw new NotFoundException("El material no existe.", "material.not_found");

        var day = date is { } requested ? clock.ToBusinessDate(requested) : clock.Today;
        var frequent = customerId is { } buyer && await IsFrequentCustomerAsync(buyer, cancellationToken);

        var candidates = await db.PriceLists.AsNoTracking()
            .Where(list => list.IsActive &&
                           (!list.FrequentCustomersOnly || frequent) &&
                           (list.ValidFrom == null || list.ValidFrom <= day) &&
                           (list.ValidTo == null || list.ValidTo >= day) &&
                           (list.WarehouseId == null || list.WarehouseId == warehouseId) &&
                           (list.CustomerId == null || list.CustomerId == customerId) &&
                           list.Items.Any(item => item.MaterialId == materialId))
            .Include(list => list.Items.Where(item => item.MaterialId == materialId))
            .ToListAsync(cancellationToken);

        var match = SelectBest(candidates, materialId, quantity, warehouseId, customerId, day);
        var basePrice = material.SuggestedPrice;

        if (match is not { } selected)
        {
            return new PriceQuote(material.Id, material.Description, quantity, basePrice, basePrice, 0m,
                Math.Round(basePrice * quantity, 2), material.Currency, "MaterialSuggestedPrice", null, null, null,
                "Sin lista de precios aplicable: se usa el precio sugerido del material.");
        }

        var (list, item) = selected;
        var discount = basePrice > 0 ? Math.Round((basePrice - item.UnitPrice) / basePrice * 100m, 2) : 0m;

        return new PriceQuote(material.Id, material.Description, quantity, item.UnitPrice, basePrice, discount,
            Math.Round(item.UnitPrice * quantity, 2), list.Currency, "PriceList", list.Id, list.Name, list.SeasonName,
            Explain(list, item));
    }

    public static (PriceList List, PriceListItem Item)? SelectBest(
        IEnumerable<PriceList> lists, int materialId, decimal quantity, int? warehouseId, int? customerId, DateTime day)
    {
        var ranked = lists
            .Where(list => list.IsActive &&
                           (list.ValidFrom == null || list.ValidFrom.Value.Date <= day.Date) &&
                           (list.ValidTo == null || list.ValidTo.Value.Date >= day.Date) &&
                           (list.WarehouseId == null || list.WarehouseId == warehouseId) &&
                           (list.CustomerId == null || list.CustomerId == customerId))
            .OrderByDescending(Specificity)
            .ThenByDescending(list => list.Priority)
            .ThenByDescending(list => list.UpdatedAtUtc)
            .ThenByDescending(list => list.Id);

        foreach (var list in ranked)
        {
            var tier = list.Items
                .Where(item => item.MaterialId == materialId && item.MinQuantity <= quantity)
                .OrderByDescending(item => item.MinQuantity)
                .FirstOrDefault();

            if (tier is not null)
            {
                return (list, tier);
            }
        }

        return null;
    }

    /// <summary>Cliente: 8 · Clientes frecuentes: 4 · Sucursal: 2 · Temporada: 1.</summary>
    private static int Specificity(PriceList list) =>
        (list.CustomerId is null ? 0 : 8) + (list.FrequentCustomersOnly ? 4 : 0) + (list.WarehouseId is null ? 0 : 2) +
        (list.ValidFrom is null && list.ValidTo is null ? 0 : 1);

    /// <summary>Misma regla que el catálogo de clientes: reclasificación manual o ≥ 3 compras en 180 días.</summary>
    private async Task<bool> IsFrequentCustomerAsync(int customerId, CancellationToken cancellationToken)
    {
        var manual = await db.Customers.AsNoTracking().Where(item => item.Id == customerId).Select(item => item.FrequencyOverride).FirstOrDefaultAsync(cancellationToken);
        if (manual is not null) return manual.Value;
        var since = clock.UtcNow.AddDays(-Commercial.CustomerDirectoryService.FrequencyWindowDays);
        var sales = await db.DeliveryOrders.CountAsync(item => item.CustomerId == customerId && item.PaymentMethod != null
                                                              && item.Status != OrderStatus.Cancelled && item.CreatedAt >= since, cancellationToken);
        return Commercial.CustomerDirectoryService.IsFrequent(null, sales);
    }

    private static string Explain(PriceList list, PriceListItem item)
    {
        var parts = new List<string> { $"Lista \"{list.Name}\" ({list.Code})" };
        if (!string.IsNullOrWhiteSpace(list.SeasonName)) parts.Add($"temporada {list.SeasonName}");
        if (list.CustomerId is not null) parts.Add("precio especial de cliente");
        if (list.FrequentCustomersOnly) parts.Add("oferta para clientes frecuentes");
        if (list.WarehouseId is not null) parts.Add("precio de sucursal");
        if (item.MinQuantity > 1) parts.Add($"escala desde {item.MinQuantity:0.###} unidades");
        return string.Join(" · ", parts);
    }

    private async Task ApplyAsync(PriceList list, SavePriceListRequest request, bool isNew, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (await db.PriceLists.AnyAsync(item => item.Code == code && item.Id != list.Id, cancellationToken))
        {
            throw new ConflictException("Ya existe una lista de precios con esa clave.", "price_list.duplicate_code");
        }

        var validFrom = request.ValidFrom is { } from ? clock.ToBusinessDate(from) : (DateTime?)null;
        var validTo = request.ValidTo is { } to ? clock.ToBusinessDate(to) : (DateTime?)null;
        var season = string.IsNullOrWhiteSpace(request.SeasonName) ? null : request.SeasonName.Trim();

        if (validFrom is not null && validTo is not null && validTo < validFrom)
        {
            throw new BadRequestException("La fecha final de vigencia no puede ser anterior a la inicial.", "price_list.invalid_dates");
        }

        if (season is not null && (validFrom is null || validTo is null))
        {
            throw new BadRequestException("Una temporada o evento requiere fecha de inicio y de fin.", "price_list.season_requires_dates");
        }

        if (request.WarehouseId is { } warehouseId &&
            !await db.Warehouses.AnyAsync(item => item.Id == warehouseId, cancellationToken))
        {
            throw new BadRequestException("La sucursal o almacén indicado no existe.", "warehouse.invalid");
        }

        if (request.CustomerId is { } customerId &&
            !await db.Customers.AnyAsync(item => item.Id == customerId, cancellationToken))
        {
            throw new BadRequestException("El cliente indicado no existe.", "customer.invalid");
        }

        if (request.Items.GroupBy(item => new { item.MaterialId, item.MinQuantity }).Any(group => group.Count() > 1))
        {
            throw new BadRequestException("Hay partidas repetidas (mismo material y cantidad mínima).", "price_list.duplicated_items");
        }

        var materialIds = request.Items.Select(item => item.MaterialId).Distinct().ToList();
        var existing = await db.Materials.Where(item => materialIds.Contains(item.Id)).Select(item => item.Id).ToListAsync(cancellationToken);
        var missing = materialIds.Except(existing).ToList();

        if (missing.Count > 0)
        {
            throw new BadRequestException($"Materiales inexistentes en la lista: {string.Join(", ", missing)}.", "price_list.unknown_materials");
        }

        list.Code = code;
        list.Name = request.Name.Trim();
        list.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        list.Currency = string.IsNullOrWhiteSpace(request.Currency) ? "MXN" : request.Currency.Trim().ToUpperInvariant();
        list.WarehouseId = request.WarehouseId;
        list.CustomerId = request.CustomerId;
        list.SeasonName = season;
        list.ValidFrom = validFrom;
        list.ValidTo = validTo;
        list.Priority = request.Priority;
        list.IsActive = request.IsActive;
        list.UpdatedAtUtc = clock.UtcNow;

        // Las partidas se reemplazan completas (la lista se edita como documento).
        if (!isNew)
        {
            db.PriceListItems.RemoveRange(list.Items);
            list.Items.Clear();
        }

        list.Items.AddRange(request.Items.Select(item => new PriceListItem
        {
            MaterialId = item.MaterialId,
            UnitPrice = Math.Round(item.UnitPrice, 4),
            MinQuantity = item.MinQuantity
        }));
    }

    private IQueryable<PriceListSummary> ProjectSummaries(IQueryable<PriceList> query)
    {
        var today = clock.Today;

        return query.Select(item => new PriceListSummary(
            item.Id, item.Code, item.Name, item.Currency,
            item.WarehouseId,
            db.Warehouses.Where(warehouse => warehouse.Id == item.WarehouseId).Select(warehouse => warehouse.Name).FirstOrDefault(),
            item.CustomerId,
            db.Customers.Where(customer => customer.Id == item.CustomerId).Select(customer => customer.LegalName).FirstOrDefault(),
            item.SeasonName, item.ValidFrom, item.ValidTo, item.Priority, item.IsActive,
            item.IsActive && (item.ValidFrom == null || item.ValidFrom <= today) && (item.ValidTo == null || item.ValidTo >= today),
            item.Items.Count));
    }
}
