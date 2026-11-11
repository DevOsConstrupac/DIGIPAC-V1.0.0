using System.ComponentModel.DataAnnotations;

namespace LOGAPI_CON.DTOs;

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

    /// <summary>Correo opcional para recuperar la contraseña por sí mismo.</summary>
    [EmailAddress]
    [StringLength(200)]
    public string? Email { get; set; }

    /// <summary>Almacén o sucursal (obligatorio para roles operativos).</summary>
    public int? WarehouseId { get; set; }
}
