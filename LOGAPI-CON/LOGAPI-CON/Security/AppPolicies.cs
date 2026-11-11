using Microsoft.AspNetCore.Authorization;

namespace LOGAPI_CON.Security
{
    /// <summary>
    /// Políticas de autorización por módulo. Fuente única de verdad del backend; el frontend replica
    /// las mismas listas en <c>core/security/access.ts</c> (rutas, tarjetas y botones).
    /// Administración, Dirección (Owner) e IT tienen acceso completo a los módulos.
    /// </summary>
    public static class AppPolicies
    {
        public const string CanPlanRoutes = "CanPlanRoutes";

        /// <summary>Módulo de IT: atender la mesa de ayuda y ver el panel de diagnóstico (Administrador, Dueño, IT).</summary>
        public const string ItSupport = "ItSupport";

        /// <summary>Ver el listado de usuarios (Administrador, IT, Dueño).</summary>
        public const string CanManageUsers = "CanManageUsers";

        /// <summary>Dar de alta usuarios nuevos (Administrador, IT, Dueño).</summary>
        public const string CanCreateUsers = "CanCreateUsers";

        /// <summary>Cambiar el rol de un usuario (IT, Dueño). El Administrador ya no puede.</summary>
        public const string CanChangeUserRoles = "CanChangeUserRoles";

        /// <summary>Activar/desactivar usuarios: solo IT (próximamente también Recursos Humanos).</summary>
        public const string CanChangeUserStatus = "CanChangeUserStatus";

        /// <summary>Generar enlaces de restablecimiento de contraseña (con la jerarquía de <see cref="RoleHierarchy"/>).</summary>
        public const string CanResetPasswords = "CanResetPasswords";

        /// <summary>Módulo de Ventas: captura, cobro y analítica (exclusivo de Ventas + acceso completo).</summary>
        public const string SalesModule = "SalesModule";

        /// <summary>Historial de ventas finalizadas (Ventas + acceso completo).</summary>
        public const string SalesHistory = "SalesHistory";

        /// <summary>Consulta de inventario: tablero, existencias y kárdex.</summary>
        public const string InventoryRead = "InventoryRead";

        /// <summary>Alta, edición, baja, cargas masivas y ajustes de inventario: solo Administrador, Dueño e IT.</summary>
        public const string InventoryWrite = "InventoryWrite";

        /// <summary>Catálogo de materiales en modo lectura: inventario y el buscador de Ventas.</summary>
        public const string MaterialCatalogRead = "MaterialCatalogRead";

        /// <summary>Tablero logístico por estado (supervisión y operación logística).</summary>
        public const string LogisticsBoard = "LogisticsBoard";

        /// <summary>Acciones en masa del panel de órdenes (mover varias órdenes de etapa a la vez): Administrador, Dueño e IT.</summary>
        public const string WorkflowBulkActions = "WorkflowBulkActions";

        public static readonly IReadOnlyDictionary<string, string[]> Roles = new Dictionary<string, string[]>
        {
            [ItSupport] = [.. AppRoles.FullAccess],
            [CanPlanRoutes] = [.. AppRoles.FullAccess, AppRoles.Supervisor, AppRoles.Logistics],
            [CanManageUsers] = [.. AppRoles.FullAccess],
            [CanCreateUsers] = [.. AppRoles.FullAccess],
            [CanChangeUserRoles] = [AppRoles.IT, AppRoles.Owner],
            // Próximamente: agregar el rol de Recursos Humanos aquí.
            [CanChangeUserStatus] = [AppRoles.IT],
            [CanResetPasswords] = [.. AppRoles.FullAccess],
            [SalesModule] = [.. AppRoles.FullAccess, AppRoles.Sales],
            [SalesHistory] = [.. AppRoles.FullAccess, AppRoles.Sales],
            [InventoryRead] = [.. AppRoles.FullAccess, AppRoles.Inventory, AppRoles.Purchasing, AppRoles.Warehouse],
            [InventoryWrite] = [.. AppRoles.FullAccess],
            [MaterialCatalogRead] = [.. AppRoles.FullAccess, AppRoles.Inventory, AppRoles.Purchasing, AppRoles.Warehouse, AppRoles.Sales],
            [LogisticsBoard] = [.. AppRoles.FullAccess, AppRoles.Logistics, AppRoles.Supervisor, AppRoles.Inventory, AppRoles.Warehouse],
            [WorkflowBulkActions] = [.. AppRoles.FullAccess],
        };

        /// <summary>Registra todas las políticas (Program.cs y las pruebas usan la misma definición).</summary>
        public static void Configure(AuthorizationOptions options)
        {
            foreach (var (name, roles) in Roles)
            {
                options.AddPolicy(name, policy => policy.RequireRole(roles));
            }
        }

        // CanAuthorizeExceptions / CanCorrectOrderStatus se eliminaron: nunca se aplicaban, y las
        // correcciones directas de estatus ya no existen (todo pasa por WorkflowDefinitions).
    }
}
