using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

/// <summary>Solicitud desde "Olvidé mi contraseña": usuario o correo registrado.</summary>
public sealed class PasswordResetRequest
{
    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Identifier { get; set; } = string.Empty;
}

public sealed class PasswordResetValidateRequest
{
    [Required]
    [StringLength(200, MinimumLength = 20)]
    public string Token { get; set; } = string.Empty;
}

public sealed class PasswordResetConfirmRequest
{
    [Required]
    [StringLength(200, MinimumLength = 20)]
    public string Token { get; set; } = string.Empty;

    /// <summary>Misma longitud que exige el alta de usuarios (12–128).</summary>
    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string NewPassword { get; set; } = string.Empty;
}

/// <summary>Respuesta idéntica exista o no la cuenta (no permite enumerar usuarios).</summary>
public sealed record PasswordResetAcceptedResponse(string Message);

public sealed record PasswordResetTokenInfo(string Username, DateTime ExpiresAtUtc);

/// <summary>Enlace que IT/Dirección entrega en persona al usuario tras verificar su identidad.</summary>
public sealed record PasswordResetLinkResponse(string Username, string Link, DateTime ExpiresAtUtc);

public sealed class UpdateUserWarehouseRequest
{
    /// <summary>Null = sin sucursal (solo válido para Administración, Dirección e IT).</summary>
    public int? WarehouseId { get; set; }
}

/// <summary>Identidad y alcance del usuario autenticado (GET /api/Auth/me).</summary>
public sealed record CurrentUserResponse(string Username, string Role, int? WarehouseId, string? WarehouseName, bool IsGlobal, bool IsUnassigned);

public sealed class UpdateUserEmailRequest
{
    [EmailAddress]
    [StringLength(200)]
    public string? Email { get; set; }
}
