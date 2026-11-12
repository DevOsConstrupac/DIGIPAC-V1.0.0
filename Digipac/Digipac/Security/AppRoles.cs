namespace Digipac.Security;

/// <summary>
/// Cuatro niveles: IT control total; Administración y Dirección solo lectura (ReadOnlyRoleFilter);
/// el resto, acceso operativo acotado. Ver Documentation/MatrizDeRoles.md.
/// </summary>
public static class AppRoles
{
    public const string Administrator = "Administrator";

    /// <summary>Antes «Owner»; la migración RenameOwnerRoleToDirection convierte las cuentas.</summary>
    public const string Direction = "Direction";

    public const string IT = "IT";
    public const string Logistics = "Logistics";
    public const string Supervisor = "Supervisor";
    public const string Sales = "Sales";
    public const string Inventory = "Inventory";
    public const string Purchasing = "Purchasing";
    public const string Warehouse = "Warehouse";
    public const string Driver = "Driver";

    public static readonly IReadOnlyList<string> FullControl = [IT];

    public static readonly IReadOnlyList<string> ExecutiveReadOnly = [Administrator, Direction];

    public static readonly IReadOnlyList<string> Oversight = [IT, Administrator, Direction];

    public const string OversightCsv = IT + "," + Administrator + "," + Direction;

    public static readonly IReadOnlyCollection<string> All =
    [
        Administrator,
        Direction,
        IT,
        Logistics,
        Supervisor,
        Sales,
        Inventory,
        Purchasing,
        Warehouse,
        Driver
    ];

    public static bool IsReadOnly(string? role) =>
        role is not null && ExecutiveReadOnly.Contains(role.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool SeesEverything(string? role) =>
        role is not null && Oversight.Contains(role.Trim(), StringComparer.OrdinalIgnoreCase);
}
