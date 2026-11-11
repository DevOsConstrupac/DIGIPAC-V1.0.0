using System.Security.Claims;
using System.Text.Json;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LOGAPI_CON.Data;

/// <summary>
/// Auditoría transversal: intercepta cada SaveChanges y registra altas, cambios y bajas con el usuario
/// autenticado, la hora, la entidad, su llave y los campos modificados (antes → después).
/// Las llaves generadas por la base (identidad) se leen después de guardar, en un segundo SaveChanges.
/// </summary>
public sealed class AuditInterceptor(IHttpContextAccessor accessor) : SaveChangesInterceptor
{
    /// <summary>Tablas técnicas o de alto volumen que no son acciones de usuario.</summary>
    private static readonly HashSet<string> Ignored =
    [
        nameof(AuditEntry), nameof(ErrorLogEntry), nameof(WorkflowNotification), nameof(PasswordResetToken),
        nameof(VehiclePosition), nameof(VehicleHistory),
    ];

    /// <summary>Secretos: se registra que cambiaron, nunca su valor.</summary>
    private static readonly HashSet<string> Redacted = new(StringComparer.OrdinalIgnoreCase) { "PasswordHash", "TokenHash" };

    /// <summary>Campos técnicos sin significado para el usuario (control de concurrencia).</summary>
    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase) { "RowVersion" };

    private readonly List<(EntityEntry Entry, string Action, Dictionary<string, object?[]> Changes)> _pending = [];
    private bool _writing;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Capture(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context && Flush(context))
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (eventData.Context is { } context && Flush(context))
        {
            context.SaveChanges();
        }

        return base.SavedChanges(eventData, result);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _pending.Clear();
        _writing = false;
        base.SaveChangesFailed(eventData);
    }

    private void Capture(DbContext? context)
    {
        if (context is null || _writing)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted) ||
                Ignored.Contains(entry.Metadata.ClrType.Name) || entry.Metadata.IsOwned())
            {
                continue;
            }

            var changes = new Dictionary<string, object?[]>();
            foreach (var property in entry.Properties)
            {
                var name = property.Metadata.Name;
                if (Skipped.Contains(name))
                {
                    continue;
                }

                var redacted = Redacted.Contains(name);
                switch (entry.State)
                {
                    case EntityState.Added when property.CurrentValue is not null && !property.Metadata.IsPrimaryKey():
                        changes[name] = [null, redacted ? "***" : property.CurrentValue];
                        break;
                    case EntityState.Modified when property.IsModified && !Equals(property.OriginalValue, property.CurrentValue):
                        changes[name] = redacted ? ["***", "***"] : [property.OriginalValue, property.CurrentValue];
                        break;
                }
            }

            if (entry.State == EntityState.Modified && changes.Count == 0)
            {
                continue;
            }

            var action = entry.State switch { EntityState.Added => "Create", EntityState.Deleted => "Delete", _ => "Update" };
            _pending.Add((entry, action, changes));
        }
    }

    private bool Flush(DbContext context)
    {
        if (_writing || _pending.Count == 0)
        {
            _writing = false;
            return false;
        }

        var http = accessor.HttpContext;
        var user = http?.User;
        var now = DateTime.UtcNow;

        foreach (var (entry, action, changes) in _pending)
        {
            var key = string.Join(",", entry.Metadata.FindPrimaryKey()?.Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString()) ?? []);
            context.Set<AuditEntry>().Add(new AuditEntry
            {
                AtUtc = now,
                UserId = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue("sub"),
                Username = user?.FindFirstValue("unique_name") ?? user?.Identity?.Name,
                Role = user?.FindFirstValue(ClaimTypes.Role),
                Action = action,
                EntityType = entry.Metadata.ClrType.Name,
                EntityKey = key.Length <= 100 ? key : key[..100],
                Changes = changes.Count == 0 ? null : Truncate(JsonSerializer.Serialize(changes), 8000),
                Origin = http is null ? null : Truncate($"{http.Request.Method} {http.Request.Path}", 300),
                CorrelationId = http is null ? null : Truncate(RequestTrace.CorrelationIdFor(http), 64),
                IpAddress = Truncate(http?.Connection.RemoteIpAddress?.ToString(), 64),
            });
        }

        _pending.Clear();
        _writing = true; // el siguiente SaveChanges solo guarda la bitácora y no se vuelve a auditar
        return true;
    }

    private static string? Truncate(string? value, int max) =>
        value is null ? null : value.Length <= max ? value : value[..max];
}
