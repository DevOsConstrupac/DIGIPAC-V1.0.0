namespace Digipac.Models;

/// <summary>Solo se guarda el hash SHA-256: quien lea la base no puede usar el token.</summary>
public sealed class PasswordResetToken
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }

    public string IssuedBy { get; set; } = "self";

    public string? RequestedFromIp { get; set; }
}
