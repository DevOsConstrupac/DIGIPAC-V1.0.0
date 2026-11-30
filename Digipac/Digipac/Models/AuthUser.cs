namespace Digipac.Models
{
    public class AuthUser
    {
        public string Id { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;

        public string? Email { get; set; }

        public int? WarehouseId { get; set; }

        /// <summary>Departamento o área (DEPARTAMENTOS) al que pertenece; acota los KPIs del reloj checador para su encargado.</summary>
        public int? DepartmentId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
