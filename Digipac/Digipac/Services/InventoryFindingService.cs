using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Services.Reports;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public sealed record InventoryFindingFilter(
    int? WarehouseId = null, string? Scope = null, string? Status = null, string? Source = null, string? Severity = null,
    DateTime? From = null, DateTime? To = null, string? Search = null);

/// <summary>
/// Hallazgos de inventario (Etapa 5): los levantan los traspasos con diferencia, las auditorías al cerrar y la captura manual.
/// Seguimiento Abierto → En revisión → Resuelto/Descartado (con notas de resolución) y reporte por sucursal y por inventario
/// (mercancía o insumos), exportable a Excel.
/// </summary>
public sealed class InventoryFindingService(AppDbContext db, ICurrentUser currentUser, IBusinessClock clock, INotificationService notifications)
{
    public const string NotificationEntity = "InventoryFinding";

    public static readonly IReadOnlyDictionary<string, string> StatusLabels = new Dictionary<string, string>
    {
        [InventoryFindingStatuses.Open] = "Abierto",
        [InventoryFindingStatuses.InReview] = "En revisión",
        [InventoryFindingStatuses.Resolved] = "Resuelto",
        [InventoryFindingStatuses.Dismissed] = "Descartado",
    };

    public async Task<InventoryFindingReport> ReportAsync(IReadOnlyCollection<int>? warehouseIds, InventoryFindingFilter filter, CancellationToken cancellationToken)
    {
        var to = filter.To?.Date ?? clock.Today;
        var from = filter.From?.Date ?? to.AddDays(-90);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(from, DateTimeKind.Unspecified), clock.TimeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(to.AddDays(1), DateTimeKind.Unspecified), clock.TimeZone);

        var query = db.InventoryFindings.AsNoTracking().Where(item => item.CreatedAtUtc >= startUtc && item.CreatedAtUtc < endUtc);
        if (warehouseIds is not null) query = query.Where(item => warehouseIds.Contains(item.WarehouseId));
        if (filter.WarehouseId is { } warehouseId) query = query.Where(item => item.WarehouseId == warehouseId);
        if (!string.IsNullOrWhiteSpace(filter.Scope)) query = query.Where(item => item.Scope == filter.Scope);
        if (!string.IsNullOrWhiteSpace(filter.Status)) query = query.Where(item => item.Status == filter.Status);
        if (!string.IsNullOrWhiteSpace(filter.Source)) query = query.Where(item => item.Source == filter.Source);
        if (!string.IsNullOrWhiteSpace(filter.Severity)) query = query.Where(item => item.Severity == filter.Severity);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(item => item.Title.Contains(term) || item.Description.Contains(term) || (item.SourceFolio != null && item.SourceFolio.Contains(term)));
        }

        var findings = await query.OrderByDescending(item => item.CreatedAtUtc).Take(2000).ToListAsync(cancellationToken);
        var items = await ToResponsesAsync(findings, cancellationToken);
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => findings.Select(f => f.WarehouseId).Contains(item.Id))
            .Select(item => new { item.Id, item.Name, item.FolioPrefix }).ToDictionaryAsync(item => item.Id, cancellationToken);

        var rows = findings.GroupBy(item => new { item.WarehouseId, item.Scope })
            .Select(group => new InventoryFindingReportRow(
                group.Key.WarehouseId, warehouses.GetValueOrDefault(group.Key.WarehouseId)?.Name, warehouses.GetValueOrDefault(group.Key.WarehouseId)?.FolioPrefix,
                group.Key.Scope, group.Count(),
                group.Count(item => item.Status == InventoryFindingStatuses.Open),
                group.Count(item => item.Status == InventoryFindingStatuses.InReview),
                group.Count(item => item.Status == InventoryFindingStatuses.Resolved),
                group.Count(item => item.Status == InventoryFindingStatuses.Dismissed),
                group.Count(item => item.Severity == InventoryFindingSeverities.High),
                group.Where(item => item.Difference < 0).Sum(item => -item.Difference!.Value),
                group.Where(item => item.Difference > 0).Sum(item => item.Difference!.Value)))
            .OrderBy(row => row.WarehouseName).ThenBy(row => row.Scope)
            .ToList();

        return new InventoryFindingReport(from, to, findings.Count, findings.Count(item => item.Status is InventoryFindingStatuses.Open or InventoryFindingStatuses.InReview),
            rows, items);
    }

    public async Task<InventoryFindingResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var finding = await db.InventoryFindings.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException("El hallazgo no existe.", "finding.not_found");
        return (await ToResponsesAsync([finding], cancellationToken))[0];
    }

    public async Task<int> WarehouseOfAsync(int id, CancellationToken cancellationToken) =>
        await db.InventoryFindings.AsNoTracking().Where(item => item.Id == id).Select(item => (int?)item.WarehouseId).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("El hallazgo no existe.", "finding.not_found");

    public async Task<InventoryFindingResponse> CreateAsync(CreateInventoryFindingRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!await db.Warehouses.AnyAsync(item => item.Id == request.WarehouseId, cancellationToken))
        {
            throw new BadRequestException("El almacén no existe.", "finding.invalid_warehouse");
        }

        if (request.Scope == InventoryFindingScopes.Inventory && request.OfficeSupplyId is not null ||
            request.Scope == InventoryFindingScopes.OfficeSupply && request.MaterialId is not null)
        {
            throw new BadRequestException("El artículo no corresponde al inventario indicado.", "finding.scope_mismatch");
        }

        var assigned = await ValidAssigneeAsync(request.AssignedUserId, cancellationToken);
        var finding = new InventoryFinding
        {
            WarehouseId = request.WarehouseId, Scope = request.Scope, Source = InventoryFindingSources.Manual, MaterialId = request.MaterialId,
            OfficeSupplyId = request.OfficeSupplyId, Severity = request.Severity, Title = request.Title.Trim(), Description = request.Description.Trim(),
            Status = InventoryFindingStatuses.Open, AssignedUserId = assigned, CreatedByUserId = userId, CreatedAtUtc = clock.UtcNow,
        };
        db.InventoryFindings.Add(finding);
        await db.SaveChangesAsync(cancellationToken);
        await NotifyAssigneeAsync(finding, assigned, userId, cancellationToken);
        return await GetAsync(finding.Id, cancellationToken);
    }

    public async Task<InventoryFindingResponse> UpdateAsync(int id, UpdateInventoryFindingRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var finding = await db.InventoryFindings.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                      ?? throw new NotFoundException("El hallazgo no existe.", "finding.not_found");
        var now = clock.UtcNow;

        if (request.Severity is { } severity) finding.Severity = severity;

        if (request.AssignedUserId is not null)
        {
            var assigned = request.AssignedUserId.Trim().Length == 0 ? null : await ValidAssigneeAsync(request.AssignedUserId, cancellationToken);
            if (assigned != finding.AssignedUserId) await NotifyAssigneeAsync(finding, assigned, userId, cancellationToken);
            finding.AssignedUserId = assigned;
        }

        if (!string.IsNullOrWhiteSpace(request.FollowUpNote))
        {
            var note = $"\n[{clock.Now:dd/MM/yyyy HH:mm} · {userId}] {request.FollowUpNote.Trim()}";
            finding.Description = (finding.Description + note).Length <= 2000 ? finding.Description + note : (finding.Description + note)[^2000..];
        }

        if (request.Status is { } status && status != finding.Status)
        {
            if (status is InventoryFindingStatuses.Resolved or InventoryFindingStatuses.Dismissed)
            {
                if (string.IsNullOrWhiteSpace(request.ResolutionNotes) || request.ResolutionNotes.Trim().Length < 5)
                {
                    throw new BadRequestException("Describe la resolución o el motivo del descarte (mínimo 5 caracteres).", "finding.resolution_required");
                }

                finding.ResolvedByUserId = userId;
                finding.ResolvedAtUtc = now;
            }
            else
            {
                finding.ResolvedByUserId = null;
                finding.ResolvedAtUtc = null;
            }

            finding.Status = status;
        }

        if (!string.IsNullOrWhiteSpace(request.ResolutionNotes)) finding.ResolutionNotes = request.ResolutionNotes.Trim();

        if (finding.Status is InventoryFindingStatuses.Resolved or InventoryFindingStatuses.Dismissed)
        {
            await notifications.CompleteOpenForEntityAsync(NotificationEntity, finding.Id, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public static byte[] ToXlsx(InventoryFindingReport report)
    {
        var summary = new XlsxSheet("Por sucursal", 30, 10, 16, 10, 10, 12, 12, 12, 10, 14, 14) { FreezeAfterRow = 3 };
        summary.Row(XlsxCell.Text("Hallazgos por sucursal e inventario", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Periodo {report.From:dd/MM/yyyy} – {report.To:dd/MM/yyyy} · {report.Total} hallazgos · {report.Open} abiertos", XlsxStyle.Muted))
            .Row(new[] { "Sucursal / almacén", "Prefijo", "Inventario", "Total", "Abiertos", "En revisión", "Resueltos", "Descartados", "Severidad alta", "Faltante", "Sobrante" }
                .Select(label => XlsxCell.Text(label, XlsxStyle.Header)).ToArray());
        foreach (var row in report.Rows)
        {
            summary.Row(XlsxCell.Text(row.WarehouseName), XlsxCell.Text(row.WarehousePrefix), XlsxCell.Text(ScopeLabel(row.Scope)), XlsxCell.Int(row.Total),
                XlsxCell.Int(row.Open), XlsxCell.Int(row.InReview), XlsxCell.Int(row.Resolved), XlsxCell.Int(row.Dismissed), XlsxCell.Int(row.High),
                new XlsxCell(row.Shortage), new XlsxCell(row.Overage));
        }

        var detail = new XlsxSheet("Detalle", 16, 24, 14, 12, 16, 16, 40, 12, 12, 12, 10, 12, 50, 50, 18) { FreezeAfterRow = 1 };
        detail.Row(new[] { "Folio", "Sucursal / almacén", "Inventario", "Origen", "Documento", "Artículo", "Título", "Esperado", "Real", "Diferencia",
                           "Severidad", "Estatus", "Descripción", "Resolución", "Fecha" }
            .Select(label => XlsxCell.Text(label, XlsxStyle.Header)).ToArray());
        foreach (var item in report.Items)
        {
            detail.Row(XlsxCell.Text(item.Folio), XlsxCell.Text(item.WarehouseName), XlsxCell.Text(ScopeLabel(item.Scope)), XlsxCell.Text(item.Source),
                XlsxCell.Text(item.SourceFolio), XlsxCell.Text(item.ItemKey is null ? null : $"{item.ItemKey} · {item.ItemName}"), XlsxCell.Text(item.Title),
                item.ExpectedQuantity is { } expected ? new XlsxCell(expected) : XlsxCell.Text(""),
                item.ActualQuantity is { } actual ? new XlsxCell(actual) : XlsxCell.Text(""),
                item.Difference is { } difference ? new XlsxCell(difference) : XlsxCell.Text(""),
                XlsxCell.Text(item.Severity), XlsxCell.Text(item.StatusLabel), XlsxCell.Text(item.Description), XlsxCell.Text(item.ResolutionNotes),
                XlsxCell.Text(item.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm")));
        }

        return XlsxWorkbookWriter.Build("Hallazgos de inventario", [summary, detail]);
    }

    private static string ScopeLabel(string scope) => scope == InventoryFindingScopes.OfficeSupply ? "Insumos" : "Mercancía";

    private async Task<string?> ValidAssigneeAsync(string? userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId)) return null;
        var id = userId.Trim();
        return await db.AuthUsers.AnyAsync(user => user.Id == id && user.IsActive, cancellationToken)
            ? id
            : throw new BadRequestException("El responsable debe ser un usuario activo.", "finding.invalid_assignee");
    }

    private async Task NotifyAssigneeAsync(InventoryFinding finding, string? assigned, string actorUserId, CancellationToken cancellationToken)
    {
        if (assigned is null || assigned == actorUserId) return;
        await notifications.QueueUserNotificationAsync(assigned, "Inventory", NotificationEntity, finding.Id,
            $"Hallazgo asignado: {finding.Folio}", finding.Title, $"/inventory?tab=audit&finding={finding.Id}", null, cancellationToken);
    }

    private async Task<IReadOnlyList<InventoryFindingResponse>> ToResponsesAsync(IReadOnlyList<InventoryFinding> findings, CancellationToken cancellationToken)
    {
        if (findings.Count == 0) return [];
        var warehouseIds = findings.Select(item => item.WarehouseId).Distinct().ToList();
        var materialIds = findings.Where(item => item.MaterialId != null).Select(item => item.MaterialId!.Value).Distinct().ToList();
        var supplyIds = findings.Where(item => item.OfficeSupplyId != null).Select(item => item.OfficeSupplyId!.Value).Distinct().ToList();

        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var materials = await db.Materials.AsNoTracking().Where(item => materialIds.Contains(item.Id))
            .Select(item => new { item.Id, item.SourceKey, item.Description }).ToDictionaryAsync(item => item.Id, cancellationToken);
        var supplies = await db.OfficeSupplies.AsNoTracking().Where(item => supplyIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Code, item.Name }).ToDictionaryAsync(item => item.Id, cancellationToken);

        return findings.Select(item =>
        {
            var (key, name) = item.MaterialId is { } materialId && materials.TryGetValue(materialId, out var material)
                ? (material.SourceKey, material.Description)
                : item.OfficeSupplyId is { } supplyId && supplies.TryGetValue(supplyId, out var supply) ? (supply.Code, supply.Name) : ((string?)null, (string?)null);
            return new InventoryFindingResponse(
                item.Id, item.Folio, item.WarehouseId, warehouses.GetValueOrDefault(item.WarehouseId), item.Scope, item.Source, item.SourceId, item.SourceFolio,
                item.MaterialId, item.OfficeSupplyId, key, name, item.ExpectedQuantity, item.ActualQuantity, item.Difference, item.Severity, item.Title,
                item.Description, item.Status, StatusLabels.GetValueOrDefault(item.Status, item.Status), item.AssignedUserId, item.CreatedByUserId,
                item.CreatedAtUtc, item.ResolvedByUserId, item.ResolvedAtUtc, item.ResolutionNotes);
        }).ToList();
    }
}
