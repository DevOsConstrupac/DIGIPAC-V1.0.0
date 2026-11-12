using System.ComponentModel.DataAnnotations;

namespace Digipac.DTOs;
public class UpdateUserRoleRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}
