using Digipac.Data;
using Digipac.Models;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Workflow;

public sealed class TaskAssignmentService(AppDbContext db)
{
    /// <summary>Carga en memoria por usuario durante la petición (incluye asignaciones aún sin guardar).</summary>
    private readonly Dictionary<string, int> _load = new(StringComparer.Ordinal);

    private static readonly OrderStatus[] ActiveStatuses = WorkflowDefinitions.All.Select(stage => stage.Status).ToArray();

    public async Task<string?> AssignAsync(DeliveryOrder order, WorkflowStage stage, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var warehouseId = order.SalesWarehouseId;
        var candidates = await db.AuthUsers.AsNoTracking()
            .Where(user => user.IsActive && user.Role == stage.Department &&
                           (warehouseId == null ? user.WarehouseId != null : user.WarehouseId == warehouseId))
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            order.AssignedToUserId = null;
            order.AssignedAtUtc = null;
            return null;
        }

        var missing = candidates.Where(id => !_load.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            var counts = await db.DeliveryOrders.AsNoTracking()
                .Where(item => item.Id != order.Id && item.AssignedToUserId != null &&
                               missing.Contains(item.AssignedToUserId) && ActiveStatuses.Contains(item.Status))
                .GroupBy(item => item.AssignedToUserId!)
                .Select(group => new { UserId = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);

            foreach (var id in missing)
            {
                _load[id] = counts.FirstOrDefault(item => item.UserId == id)?.Count ?? 0;
            }
        }

        var lastAssigned = await db.DeliveryOrders.AsNoTracking()
            .Where(item => item.AssignedToUserId != null && candidates.Contains(item.AssignedToUserId) && item.AssignedAtUtc != null)
            .GroupBy(item => item.AssignedToUserId!)
            .Select(group => new { UserId = group.Key, Last = group.Max(item => item.AssignedAtUtc) })
            .ToListAsync(cancellationToken);

        var chosen = candidates
            .OrderBy(id => _load[id])
            .ThenBy(id => lastAssigned.FirstOrDefault(item => item.UserId == id)?.Last ?? DateTime.MinValue)
            .ThenBy(id => id, StringComparer.Ordinal)
            .First();

        _load[chosen]++;
        order.AssignedToUserId = chosen;
        order.AssignedAtUtc = nowUtc;
        return chosen;
    }
}
