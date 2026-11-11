using LOGAPI_CON.Data;
using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

public sealed class SqlOrderRepository : IOrderRepository
{
    private readonly AppDbContext _dbContext;

    public SqlOrderRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<DeliveryOrder>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.DeliveryOrders
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<DeliveryOrder?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.DeliveryOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public async Task<DeliveryOrder?> CreateAsync(
        DeliveryOrder order,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.CreatedAt == default)
        {
            order.CreatedAt = DateTime.UtcNow;
        }

        _dbContext.DeliveryOrders.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return order;
    }

    public async Task<bool> UpdateAsync(
        DeliveryOrder order,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        var existingOrder = await _dbContext.DeliveryOrders
            .FirstOrDefaultAsync(
                current => current.Id == order.Id,
                cancellationToken);

        if (existingOrder is null)
        {
            return false;
        }

        // Concurrencia optimista: se compara contra la versión que tenía el cliente, no contra la recién
        // leída. Si el pedido cambió entretanto, SaveChanges lanza DbUpdateConcurrencyException (→ 409).
        if (order.RowVersion.Length > 0)
        {
            _dbContext.Entry(existingOrder).Property(item => item.RowVersion).OriginalValue = order.RowVersion;
        }

        // Solo datos de captura. El estatus, la prioridad y el responsable los cambia exclusivamente
        // el flujo (OrderTransitionService); escribirlos aquí revertía cambios hechos en paralelo.
        existingOrder.Customer = order.Customer;
        existingOrder.Weight = order.Weight;
        existingOrder.DeliveryAddress = order.DeliveryAddress;
        existingOrder.Sector = order.Sector;
        existingOrder.ScheduledDate = order.ScheduledDate;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }
}