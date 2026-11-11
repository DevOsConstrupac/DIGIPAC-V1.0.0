namespace LOGAPI_CON.Models
{
    public class AuthUser
    {
        public string Id { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;

        /// <summary>Correo para recuperar la contraseña (opcional; único cuando existe).</summary>
        public string? Email { get; set; }

        /// <summary>Almacén o sucursal del usuario. Obligatorio para roles operativos (sin él no opera);
        /// Administración, Dirección e IT tienen vista global y pueden no tenerlo.</summary>
        public int? WarehouseId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
