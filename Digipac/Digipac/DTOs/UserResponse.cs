namespace Digipac.DTOs
{
    public class UserResponse
    {
        public string Id { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Role {  get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string? Email { get; set; }
        public int? WarehouseId { get; set; }
        public int? DepartmentId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}
