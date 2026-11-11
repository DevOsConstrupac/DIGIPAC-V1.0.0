namespace LOGAPI_CON.Models;

/// <summary>
/// Bitácora de auditoría: quién hizo qué, a qué hora y sobre qué entidad. Se escribe sola en cada
/// SaveChanges (ver <c>Data/AuditInterceptor</c>); nunca se edita ni se borra desde la aplicación.
/// </summary>
public sealed class AuditEntry
{
    public long Id { get; set; }
    public DateTime AtUtc { get; set; }
    public string? UserId { get; set; }
    public string? Username { get; set; }
    public string? Role { get; set; }

    /// <summary>Create, Update o Delete.</summary>
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityKey { get; set; } = string.Empty;

    /// <summary>JSON con los campos cambiados: { "Campo": ["antes", "después"] } (secretos ocultos).</summary>
    public string? Changes { get; set; }

    /// <summary>Petición que originó el cambio ("PUT /api/vehicles/3"); null en procesos internos.</summary>
    public string? Origin { get; set; }
    public string? CorrelationId { get; set; }
    public string? IpAddress { get; set; }
}
