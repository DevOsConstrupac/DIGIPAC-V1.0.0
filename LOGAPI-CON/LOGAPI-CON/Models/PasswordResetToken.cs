namespace LOGAPI_CON.Models;

/// <summary>
/// Token de un solo uso para restablecer la contraseña. Solo se guarda el hash SHA-256 del token:
/// quien lea la base de datos no puede usarlo. Caduca en minutos y se invalida al usarse o al pedir otro.
/// </summary>
public sealed class PasswordResetToken
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    /// <summary>SHA-256 del token en hexadecimal (64 caracteres).</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }

    /// <summary>Quién lo originó: "self" (pantalla de inicio de sesión) o el id del usuario de IT/Dirección.</summary>
    public string IssuedBy { get; set; } = "self";

    public string? RequestedFromIp { get; set; }
}
