using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public static class MaterialHoldActions
{
    public const string Place = "place";
    public const string Ready = "ready";
    public const string Verify = "verify";
    public const string Relocate = "relocate";
}

/// <summary>
/// Operación física del apartado en almacén: Por apartar → Apartado (ubicación + responsable) → Listo para revisión o
/// conteo de material → Verificado (conteo conforme). Un conteo con diferencia regresa el apartado a «Apartado» para
/// corregirlo. Las cantidades y los cierres (entregado, liberado, traspasado) los decide el kárdex, nunca esta pantalla.
/// </summary>
public sealed class MaterialHoldService(AppDbContext db, ICurrentUser currentUser)
{
    public static readonly IReadOnlyDictionary<MaterialHoldStatus, string> Labels = new Dictionary<MaterialHoldStatus, string>
    {
        [MaterialHoldStatus.Pending] = "Por apartar",
        [MaterialHoldStatus.Held] = "Apartado",
        [MaterialHoldStatus.ReadyForReview] = "Listo para revisión o conteo de material",
        [MaterialHoldStatus.Verified] = "Verificado",
        [MaterialHoldStatus.Delivered] = "Entregado",
        [MaterialHoldStatus.Released] = "Liberado",
        [MaterialHoldStatus.Transferred] = "Traspasado",
    };

    private static readonly MaterialHoldStatus[] OpenStatuses =
        [MaterialHoldStatus.Pending, MaterialHoldStatus.Held, MaterialHoldStatus.ReadyForReview, MaterialHoldStatus.Verified];

    /// <param name="warehouseIds">Almacenes visibles para el usuario; null = todos (alcance global).</param>
    public async Task<MaterialHoldListResponse> ListAsync(
        IReadOnlyCollection<int>? warehouseIds, int? warehouseId, MaterialHoldStatus? status, bool openOnly, int? orderId, string? search,
        CancellationToken cancellationToken)
    {
        var query = db.MaterialHolds.AsNoTracking().AsQueryable();
        if (warehouseIds is not null) query = query.Where(item => warehouseIds.Contains(item.WarehouseId));
        if (warehouseId is { } wh) query = query.Where(item => item.WarehouseId == wh);
        if (orderId is { } order) query = query.Where(item => item.DeliveryOrderId == order);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(item => (item.DocumentFolio != null && item.DocumentFolio.Contains(term)) ||
                                        (item.Location != null && item.Location.Contains(term)));
        }

        var summary = await query.Where(item => OpenStatuses.Contains(item.Status))
            .GroupBy(item => item.Status)
            .Select(group => new { Status = group.Key, Count = group.Count(), Quantity = group.Sum(item => item.Quantity) })
            .ToListAsync(cancellationToken);

        if (status is { } value) query = query.Where(item => item.Status == value);
        else if (openOnly) query = query.Where(item => OpenStatuses.Contains(item.Status));

        var holds = await query.OrderBy(item => item.Status).ThenBy(item => item.CreatedAtUtc).ThenBy(item => item.Id)
            .Take(500).ToListAsync(cancellationToken);

        return new MaterialHoldListResponse(
            OpenStatuses.Select(item =>
            {
                var row = summary.FirstOrDefault(entry => entry.Status == item);
                return new MaterialHoldSummary(item.ToString(), Labels[item], row?.Count ?? 0, row?.Quantity ?? 0m);
            }).ToList(),
            await ToResponsesAsync(holds, includeEvents: false, cancellationToken));
    }

    public async Task<MaterialHoldResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var hold = await db.MaterialHolds.AsNoTracking().Include(item => item.Events)
                       .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                   ?? throw new NotFoundException("El apartado no existe.", "hold.not_found");
        return (await ToResponsesAsync([hold], includeEvents: true, cancellationToken))[0];
    }

    public async Task<int> WarehouseOfAsync(int id, CancellationToken cancellationToken) =>
        await db.MaterialHolds.AsNoTracking().Where(item => item.Id == id).Select(item => (int?)item.WarehouseId)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("El apartado no existe.", "hold.not_found");

    /// <summary>Separa físicamente el material: registra ubicación/zona y responsable.</summary>
    public Task<MaterialHoldResponse> PlaceAsync(int id, PlaceMaterialHoldRequest request, CancellationToken cancellationToken) =>
        ChangeAsync(id, [MaterialHoldStatus.Pending], cancellationToken, (hold, userId, now) =>
        {
            var location = Clean(request.Location) ?? throw new BadRequestException("Indica la ubicación o zona del apartado.", "hold.location_required");
            Record(hold, MaterialHoldStatus.Held, userId, now, Clean(request.Notes) ?? "Material separado en almacén", location);
            hold.Location = location;
            hold.ResponsibleUserId = Clean(request.ResponsibleUserId) ?? hold.ResponsibleUserId ?? userId;
            hold.Status = MaterialHoldStatus.Held;
            hold.HeldAtUtc ??= now;
        });

    /// <summary>Marca el apartado como «Listo para revisión o conteo de material».</summary>
    public Task<MaterialHoldResponse> ReadyAsync(int id, MaterialHoldNotesRequest request, CancellationToken cancellationToken) =>
        ChangeAsync(id, [MaterialHoldStatus.Held], cancellationToken, (hold, userId, now) =>
        {
            Record(hold, MaterialHoldStatus.ReadyForReview, userId, now, Clean(request.Notes) ?? "Listo para revisión o conteo de material");
            hold.Status = MaterialHoldStatus.ReadyForReview;
            hold.ReadyAtUtc = now;
        });

    /// <summary>Conteo: si coincide queda «Verificado»; si no, regresa a «Apartado» con la diferencia registrada.</summary>
    public Task<MaterialHoldResponse> VerifyAsync(int id, VerifyMaterialHoldRequest request, CancellationToken cancellationToken) =>
        ChangeAsync(id, [MaterialHoldStatus.ReadyForReview], cancellationToken, (hold, userId, now) =>
        {
            hold.CountedQuantity = request.CountedQuantity;
            var notes = Clean(request.Notes);

            if (request.CountedQuantity == hold.Quantity)
            {
                Record(hold, MaterialHoldStatus.Verified, userId, now, notes ?? $"Conteo conforme: {request.CountedQuantity:0.###}");
                hold.Status = MaterialHoldStatus.Verified;
                hold.VerifiedAtUtc = now;
                return;
            }

            var difference = request.CountedQuantity - hold.Quantity;
            Record(hold, MaterialHoldStatus.Held, userId, now,
                $"Conteo con diferencia: contado {request.CountedQuantity:0.###} de {hold.Quantity:0.###} ({difference:+0.###;-0.###}). " +
                (notes ?? "Corregir el apartado y volver a revisar."));
            hold.Status = MaterialHoldStatus.Held;
            hold.ReadyAtUtc = null;
        });

    /// <summary>Cambia ubicación/responsable sin cambiar el estatus (reacomodo en almacén).</summary>
    public Task<MaterialHoldResponse> RelocateAsync(int id, PlaceMaterialHoldRequest request, CancellationToken cancellationToken) =>
        ChangeAsync(id, [MaterialHoldStatus.Held, MaterialHoldStatus.ReadyForReview, MaterialHoldStatus.Verified], cancellationToken, (hold, userId, now) =>
        {
            var location = Clean(request.Location) ?? throw new BadRequestException("Indica la ubicación o zona del apartado.", "hold.location_required");
            Record(hold, hold.Status, userId, now, Clean(request.Notes) ?? $"Reubicado: {hold.Location ?? "—"} → {location}", location);
            hold.Location = location;
            hold.ResponsibleUserId = Clean(request.ResponsibleUserId) ?? hold.ResponsibleUserId;
        });

    private async Task<MaterialHoldResponse> ChangeAsync(
        int id, MaterialHoldStatus[] allowed, CancellationToken cancellationToken, Action<MaterialHold, string, DateTime> apply)
    {
        var userId = currentUser.RequireId();
        var hold = await db.MaterialHolds.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                   ?? throw new NotFoundException("El apartado no existe.", "hold.not_found");

        if (!allowed.Contains(hold.Status))
        {
            throw new ConflictException(
                $"El apartado {hold.Folio} está «{Labels[hold.Status]}»; esta acción no aplica.", "hold.invalid_status");
        }

        var now = DateTime.UtcNow;
        apply(hold, userId, now);
        hold.UpdatedAtUtc = now;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Otro usuario modificó el apartado al mismo tiempo. Recarga e intenta de nuevo.", "hold.concurrency");
        }

        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    private void Record(MaterialHold hold, MaterialHoldStatus to, string userId, DateTime now, string notes, string? location = null) =>
        db.MaterialHoldEvents.Add(new MaterialHoldEvent
        {
            MaterialHoldId = hold.Id, FromStatus = hold.Status, ToStatus = to, Quantity = hold.Quantity,
            Location = location ?? hold.Location, UserId = userId, Notes = Truncate(notes, 500), CreatedAtUtc = now,
        });

    public static IReadOnlyList<string> ActionsFor(MaterialHoldStatus status) => status switch
    {
        MaterialHoldStatus.Pending => [MaterialHoldActions.Place],
        MaterialHoldStatus.Held => [MaterialHoldActions.Ready, MaterialHoldActions.Relocate],
        MaterialHoldStatus.ReadyForReview => [MaterialHoldActions.Verify, MaterialHoldActions.Relocate],
        MaterialHoldStatus.Verified => [MaterialHoldActions.Relocate],
        _ => [],
    };

    private async Task<IReadOnlyList<MaterialHoldResponse>> ToResponsesAsync(
        IReadOnlyList<MaterialHold> holds, bool includeEvents, CancellationToken cancellationToken)
    {
        var warehouseIds = holds.Select(item => item.WarehouseId).Distinct().ToList();
        var materialIds = holds.Select(item => item.MaterialId).Distinct().ToList();
        var transferIds = holds.Where(item => item.WarehouseTransferId != null).Select(item => item.WarehouseTransferId!.Value).Distinct().ToList();

        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var materials = await db.Materials.AsNoTracking().Where(item => materialIds.Contains(item.Id))
            .Select(item => new { item.Id, item.SourceKey, item.Description, item.UnitOfMeasure })
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var transfers = await db.WarehouseTransfers.AsNoTracking().Where(item => transferIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Folio, cancellationToken);

        return holds.Select(hold =>
        {
            var material = materials.GetValueOrDefault(hold.MaterialId);
            return new MaterialHoldResponse(
                hold.Id, hold.Folio, hold.WarehouseId, warehouses.GetValueOrDefault(hold.WarehouseId),
                hold.MaterialId, material?.SourceKey, material?.Description, material?.UnitOfMeasure,
                hold.DeliveryOrderId, hold.DocumentFolio, hold.Source, hold.WarehouseTransferId,
                hold.WarehouseTransferId is { } transferId ? transfers.GetValueOrDefault(transferId) : null,
                hold.Quantity, hold.CountedQuantity, hold.Status.ToString(), Labels[hold.Status], hold.IsOpen,
                hold.Location, hold.ResponsibleUserId, hold.Notes, hold.CreatedAtUtc, hold.HeldAtUtc, hold.ReadyAtUtc,
                hold.VerifiedAtUtc, hold.ClosedAtUtc, ActionsFor(hold.Status),
                includeEvents
                    ? hold.Events.OrderBy(item => item.CreatedAtUtc).ThenBy(item => item.Id)
                        .Select(item => new MaterialHoldEventResponse(item.Id, item.FromStatus?.ToString(), item.ToStatus.ToString(),
                            Labels[item.ToStatus], item.Quantity, item.Location, item.UserId, item.Notes, item.CreatedAtUtc))
                        .ToList()
                    : null);
        }).ToList();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
