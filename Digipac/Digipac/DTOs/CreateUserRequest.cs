using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;

public sealed class CreateUserRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string Password {  get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(200)]
    public string? Email { get; set; }

    public int? WarehouseId { get; set; }
}
