using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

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

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed record PasswordResetAcceptedResponse(string Message);

public sealed record PasswordResetTokenInfo(string Username, DateTime ExpiresAtUtc);

public sealed record PasswordResetLinkResponse(string Username, string Link, DateTime ExpiresAtUtc);

public sealed class UpdateUserWarehouseRequest
{
    public int? WarehouseId { get; set; }
}

/// <summary>Departamento o área del usuario (NULL = sin departamento).</summary>
public sealed class UpdateUserDepartmentRequest
{
    public int? DepartmentId { get; set; }
}

public sealed record UserDepartmentOption(int Id, string Code, string Name, int WarehouseId, bool IsActive);

public sealed record CurrentUserResponse(string Username, string Role, int? WarehouseId, string? WarehouseName, bool IsGlobal, bool IsUnassigned);

public sealed class UpdateUserEmailRequest
{
    [EmailAddress]
    [StringLength(200)]
    public string? Email { get; set; }
}
