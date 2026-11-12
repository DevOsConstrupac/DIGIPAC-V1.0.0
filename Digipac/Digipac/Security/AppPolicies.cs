using Microsoft.AspNetCore.Authorization;

namespace Digipac.Security
{
    /// <summary>Fuente única del backend; el frontend replica las listas en core/security/access.ts.</summary>
    public static class AppPolicies
    {
        public const string CanPlanRoutes = "CanPlanRoutes";

        public const string ItSupport = "ItSupport";

        public const string ItSupportManage = "ItSupportManage";

        public const string CanManageUsers = "CanManageUsers";

        public const string CanCreateUsers = "CanCreateUsers";

        public const string CanChangeUserRoles = "CanChangeUserRoles";

        public const string CanChangeUserStatus = "CanChangeUserStatus";

        public const string CanResetPasswords = "CanResetPasswords";

        public const string SalesModule = "SalesModule";

        public const string SalesHistory = "SalesHistory";

        public const string InventoryRead = "InventoryRead";

        public const string InventoryWrite = "InventoryWrite";

        public const string MaterialCatalogRead = "MaterialCatalogRead";

        public const string LogisticsBoard = "LogisticsBoard";

        public const string WorkflowBulkActions = "WorkflowBulkActions";

        public const string PurchasingModule = "PurchasingModule";

        public const string PriceListRead = "PriceListRead";

        public const string PriceListWrite = "PriceListWrite";

        public static readonly IReadOnlyDictionary<string, string[]> Roles = new Dictionary<string, string[]>
        {
            [ItSupport] = [AppRoles.IT, AppRoles.Administrator],
            [ItSupportManage] = [.. AppRoles.FullControl],
            [CanPlanRoutes] = [.. AppRoles.FullControl, AppRoles.Supervisor, AppRoles.Logistics],
            [CanManageUsers] = [AppRoles.IT, AppRoles.Administrator],
            [CanCreateUsers] = [.. AppRoles.FullControl],
            [CanChangeUserRoles] = [.. AppRoles.FullControl],
            [CanChangeUserStatus] = [.. AppRoles.FullControl],
            [CanResetPasswords] = [.. AppRoles.FullControl],
            [SalesModule] = [.. AppRoles.Oversight, AppRoles.Sales],
            [SalesHistory] = [.. AppRoles.Oversight, AppRoles.Sales],
            [InventoryRead] = [.. AppRoles.Oversight, AppRoles.Inventory, AppRoles.Purchasing, AppRoles.Warehouse, AppRoles.Sales],
            [InventoryWrite] = [.. AppRoles.FullControl],
            [MaterialCatalogRead] = [.. AppRoles.Oversight, AppRoles.Inventory, AppRoles.Purchasing, AppRoles.Warehouse, AppRoles.Sales],
            [LogisticsBoard] = [.. AppRoles.Oversight, AppRoles.Logistics, AppRoles.Supervisor, AppRoles.Inventory, AppRoles.Warehouse],
            [WorkflowBulkActions] = [.. AppRoles.FullControl],
            [PurchasingModule] = [.. AppRoles.Oversight, AppRoles.Purchasing, AppRoles.Inventory, AppRoles.Warehouse],
            [PriceListRead] = [.. AppRoles.Oversight, AppRoles.Sales],
            [PriceListWrite] = [.. AppRoles.FullControl],
        };

        public static void Configure(AuthorizationOptions options)
        {
            foreach (var (name, roles) in Roles)
            {
                options.AddPolicy(name, policy => policy.RequireRole(roles));
            }
        }
    }
}
