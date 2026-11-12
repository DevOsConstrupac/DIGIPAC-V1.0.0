namespace Digipac.Models;

public sealed class AuditEntry
{
    public long Id { get; set; }
    public DateTime AtUtc { get; set; }
    public string? UserId { get; set; }
    public string? Username { get; set; }
    public string? Role { get; set; }

    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityKey { get; set; } = string.Empty;

    /// <summary>{ "Campo": ["antes", "después"] }, con los secretos ocultos.</summary>
    public string? Changes { get; set; }

    public string? Origin { get; set; }
    public string? CorrelationId { get; set; }
    public string? IpAddress { get; set; }
}
