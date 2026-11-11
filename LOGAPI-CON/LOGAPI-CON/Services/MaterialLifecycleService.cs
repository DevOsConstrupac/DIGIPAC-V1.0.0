using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>Filtro del catálogo por ciclo de vida.</summary>
public enum MaterialCatalogStatus
{
    /// <summary>Vigentes (no obsoletos). Es el valor por defecto: el catálogo de venta nunca ve obsoletos.</summary>
    Current,
    Obsolete,
    All,
}

/// <summary>
/// Baja lógica de materiales: "obsoleto" lo oculta de ventas y compras sin borrar existencias,
/// kardex, listas de precios ni pedidos históricos, y permite reincorporarlo después.
/// </summary>
public sealed class MaterialLifecycleService(AppDbContext db, ICurrentUser currentUser, IBusinessClock clock, ILogger<MaterialLifecycleService> logger)
{
    private static readonly PurchaseOrderStatus[] OpenPurchaseStatuses =
        [PurchaseOrderStatus.Draft, PurchaseOrderStatus.PendingApproval, PurchaseOrderStatus.Approved, PurchaseOrderStatus.PartiallyReceived];

    public static IQueryable<Material> Filter(IQueryable<Material> query, MaterialCatalogStatus status) => status switch
    {
        MaterialCatalogStatus.Obsolete => query.Where(material => material.IsObsolete),
        MaterialCatalogStatus.All => query,
        _ => query.Where(material => !material.IsObsolete),
    };

    public async Task<Material> MarkObsoleteAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var cleanReason = reason?.Trim() ?? string.Empty;
        if (cleanReason.Length < 5)
        {
            throw new BadRequestException("Indica el motivo de la baja (al menos 5 caracteres).", "material.obsolete_reason_required");
        }

        var material = await FindAsync(id, cancellationToken);
        if (material.IsObsolete)
        {
            throw new ConflictException($"El material {material.SourceKey} ya está marcado como obsoleto.", "material.already_obsolete");
        }

        // Una compra abierta traerá mercancía de un material que ya no se maneja: hay que resolverla primero.
        var openPurchases = await db.PurchaseOrderLines.AsNoTracking()
            .Where(line => line.MaterialId == id && line.Quantity > line.ReceivedQuantity && OpenPurchaseStatuses.Contains(line.PurchaseOrder.Status))
            .Select(line => line.PurchaseOrder.Folio)
            .Distinct()
            .Take(5)
            .ToListAsync(cancellationToken);

        if (openPurchases.Count > 0)
        {
            throw new BusinessRuleException(
                $"El material {material.SourceKey} tiene compras abiertas ({string.Join(", ", openPurchases)}). Recíbelas o cancélalas antes de darlo de baja.",
                "material.open_purchases");
        }

        var now = clock.UtcNow;
        material.IsObsolete = true;
        material.ObsoletedAtUtc = now;
        material.ObsoletedByUserId = userId;
        material.ObsoleteReason = cleanReason.Length > 300 ? cleanReason[..300] : cleanReason;
        material.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Material {SourceKey} marcado como obsoleto por {UserId}: {Reason}", material.SourceKey, userId, material.ObsoleteReason);
        return material;
    }

    public async Task<Material> ReactivateAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var material = await FindAsync(id, cancellationToken);
        if (!material.IsObsolete)
        {
            throw new ConflictException($"El material {material.SourceKey} no está obsoleto.", "material.not_obsolete");
        }

        material.IsObsolete = false;
        material.ObsoletedAtUtc = null;
        material.ObsoletedByUserId = null;
        material.ObsoleteReason = null;
        material.UpdatedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Material {SourceKey} reincorporado al catálogo por {UserId}", material.SourceKey, userId);
        return material;
    }

    private async Task<Material> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Materials.FirstOrDefaultAsync(material => material.Id == id, cancellationToken)
        ?? throw new NotFoundException("Material no encontrado.", "material.not_found");
}
